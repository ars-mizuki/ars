param(
  [string]$Version = "10.0.1",
  [switch]$NoBuild
)
$ErrorActionPreference = "Stop"

$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$Source = Join-Path $root "target\release"
$dist = Join-Path $root "dist"

$iscc = (Get-Command iscc.exe -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
  foreach ($p in @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe")) {
    if (Test-Path $p) { $iscc = $p; break }
  }
}
if (-not $iscc) { throw "Inno Setup 6 not found. Install it from https://jrsoftware.org/isinfo.php (or: winget install JRSoftware.InnoSetup)." }

if (-not $NoBuild) {
  $sep = [char]0x1f
  $env:CARGO_ENCODED_RUSTFLAGS = "--remap-path-prefix=$env:USERPROFILE=~$sep--remap-path-prefix=$root=ars"
  Push-Location $root
  try {
    cargo build --release --locked
    if ($LASTEXITCODE -ne 0) { throw "cargo build failed ($LASTEXITCODE)" }
  } finally {
    Pop-Location
    Remove-Item Env:\CARGO_ENCODED_RUSTFLAGS -ErrorAction SilentlyContinue
  }
}

Push-Location (Join-Path $root "vendor/files-ui")
try {
  if (!$env:ARS_VERIFIED_FILES) {
  cargo build --release --locked -p rf-app -p rf-dialog -p rf-shellguard -p rf-elevate
  if ($LASTEXITCODE) { throw "ARS Files build failed" }
  $dest = Join-Path $Source "Files"
  New-Item -ItemType Directory -Force $dest | Out-Null
  Copy-Item "target/release/rustyfiles.exe" "$dest/ARS Files.exe" -Force
  foreach ($helper in "directlook.exe","rustyfiles-shellguard.exe","rustyfiles-elevated.exe","rustyfiles_dialog.dll") {
    Copy-Item "target/release/$helper" $dest -Force
  }
  } else {
    $dest = Join-Path $Source "Files"
    New-Item -ItemType Directory -Force $dest | Out-Null
    foreach ($file in "ARS Files.exe","directlook.exe","rustyfiles-shellguard.exe","rustyfiles-elevated.exe","rustyfiles_dialog.dll") {
      Copy-Item (Join-Path $env:ARS_VERIFIED_FILES $file) $dest -Force
    }
  }
  $info = (Get-Item "$dest/ARS Files.exe").VersionInfo
  if ($info.ProductName -ne "ARS Files" -or $info.CompanyName) { throw "Unexpected ARS Files metadata" }
} finally { Pop-Location }

$files = @("ARS.exe")
foreach ($f in $files) {
  if (-not (Test-Path (Join-Path $Source $f))) { throw "Missing $f in $Source." }
}

$needles = @($env:USERPROFILE, $root) | Where-Object { $_ -and $_.Length -ge 3 } | Select-Object -Unique
foreach ($f in $files) {
  $bytes = [IO.File]::ReadAllBytes((Join-Path $Source $f))
  $ascii = [Text.Encoding]::ASCII.GetString($bytes)
  $wide = [Text.Encoding]::Unicode.GetString($bytes)
  foreach ($n in $needles) {
    if ($ascii.IndexOf($n, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $wide.IndexOf($n, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
      throw "Privacy check failed: $f still contains a local path or user name. Rebuild without -NoBuild."
    }
  }
}
Write-Host "Privacy check passed: no local paths or user name inside the binaries."

New-Item -ItemType Directory -Force $dist | Out-Null
& $iscc "/DAppVersion=$Version" "/DSourceDir=$Source" (Join-Path $PSScriptRoot "ARS.iss")
if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)" }

$stage = Join-Path $dist "ARS-$Version"
Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force (Join-Path $stage "fonts") | Out-Null
foreach ($f in $files) { Copy-Item (Join-Path $Source $f) $stage }
Copy-Item (Join-Path $Source "Files") $stage -Recurse -Force
foreach ($file in "LICENSE.md","NOTICE.md","README.md","CHANGELOG.md","BENCHMARK.md") { Copy-Item (Join-Path $root $file) $stage }
Copy-Item (Join-Path $root "assets\fonts\*") (Join-Path $stage "fonts")
$zip = Join-Path $dist "ARS-$Version-win-x64.zip"
Remove-Item -Force $zip -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Remove-Item -Recurse -Force $stage

Write-Host "Done: dist\ARS-Setup.exe and dist\ARS-$Version-win-x64.zip"
