param([string]$Exe='target/release/ARS.exe',[string]$Report='idle.json')
$ErrorActionPreference='Stop'
if (Get-Process -Name 'ARS','DynamicCyae','ARS Launcher','ARS Files','directlook' -ErrorAction SilentlyContinue) { throw 'Close existing ARS processes first' }
$env:ARS_CONFIG_DIR=Join-Path ([IO.Path]::GetTempPath()) ('ARS-idle-'+[guid]::NewGuid())
New-Item -Type Directory -Path $env:ARS_CONFIG_DIR | Out-Null
function Sample-ARS {
  $apps=@(Get-Process -Name 'ARS','DynamicCyae','ARS Launcher','ARS Files','directlook','rustyfiles-shellguard','rustyfiles-elevated' -ErrorAction SilentlyContinue)
  if ($main.Id -notin $apps.Id -or 'DynamicCyae' -notin $apps.ProcessName) { throw 'Shell or Island missing' }
  $apps | ForEach-Object {
    [pscustomobject]@{id=$_.Id;name=$_.ProcessName;cpu=$_.TotalProcessorTime.TotalSeconds;ws=$_.WorkingSet64;private=$_.PrivateMemorySize64}
  }
}
$main=Start-Process $Exe -ArgumentList '--exit-after','110' -PassThru
try {
  Start-Sleep 30
  $previous=@(Sample-ARS)
  $clock=[Diagnostics.Stopwatch]::StartNew()
  $last=0
  $cores=[Environment]::ProcessorCount
  $samples=foreach ($i in 1..30) {
    Start-Sleep 2
    $apps=@(Sample-ARS)
    $now=$clock.Elapsed.TotalSeconds
    if (Compare-Object $apps.id $previous.id) { throw 'Process set changed during test' }
    $delta=($apps | Measure-Object cpu -Sum).Sum - ($previous | Measure-Object cpu -Sum).Sum
    [pscustomobject]@{seconds=$now;cpuPct=100*$delta/($now-$last)/$cores;ramMB=($apps|Measure-Object ws -Sum).Sum/1e6;privateMB=($apps|Measure-Object private -Sum).Sum/1e6;processes=$apps}
    $last=$now
    $previous=$apps
  }
  $result=[ordered]@{os=(Get-CimInstance Win32_OperatingSystem).Caption;cores=$cores;warmup=30;duration=$last;build=(Get-FileHash $Exe).Hash}
  foreach ($metric in 'cpuPct','ramMB','privateMB') {
    $stats=$samples|Measure-Object $metric -Average -Maximum
    $result[$metric]=@{mean=$stats.Average;peak=$stats.Maximum}
  }
  $result|ConvertTo-Json
  $apps|Format-Table
  $result.samples=$samples
  $result|ConvertTo-Json -Depth 6|Set-Content $Report -Encoding utf8
} finally {
  if (!$main.WaitForExit(30000)) {throw 'Shell failed to exit'}
  Get-Content "$env:ARS_CONFIG_DIR/ARS.log" -Tail 35 -ErrorAction SilentlyContinue
  if ($main.ExitCode) {throw "Shell exited with $($main.ExitCode)"}
}
