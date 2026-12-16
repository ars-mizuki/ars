param(
  [ValidateSet("ABRA","ARS")][string]$Product="ARS",
  [ValidateRange(5,3600)][int]$Seconds=120,
  [string]$Scenario="idle",
  [string]$Csv="benchmark.csv"
)
$ErrorActionPreference="Stop"
$names = if ($Product -eq "ARS") { @("ARS","ARS-guard","DynamicCyae","ARS Launcher") } else { @("abra","abra-guard") }
function Get-ShellSample {
  $items = @(Get-Process -Name $names -ErrorAction SilentlyContinue)
  if (!($items | Where-Object ProcessName -eq $Product)) { throw "Start $Product first." }
  [pscustomobject]@{
    IDs=(($items.Id | Sort-Object) -join ",")
    CPU=($items | Measure-Object CPU -Sum).Sum
    MiB=($items | Measure-Object WorkingSet64 -Sum).Sum / 1MB
    PrivateMiB=($items | Measure-Object PrivateMemorySize64 -Sum).Sum / 1MB
    Handles=($items | Measure-Object HandleCount -Sum).Sum
  }
}
$clock=[Diagnostics.Stopwatch]::StartNew()
$previous=Get-ShellSample
$t=$clock.Elapsed.TotalSeconds
$rows = for ($i=0; $i -lt $Seconds; $i++) {
  Start-Sleep -Seconds 1
  $current=Get-ShellSample
  $now=$clock.Elapsed.TotalSeconds
  if ($current.IDs -ne $previous.IDs) { throw "Process set changed. Repeat after startup." }
  [pscustomobject]@{
    Timestamp=(Get-Date).ToString("o")
    Product=$Product
    Scenario=$Scenario
    PIDs=$current.IDs
    CpuPercent=100*($current.CPU-$previous.CPU)/($now-$t)/[Environment]::ProcessorCount
    WorkingSetMiB=$current.MiB
    PrivateMiB=$current.PrivateMiB
    Handles=$current.Handles
  }
  $previous=$current
  $t=$now
}
$rows | Export-Csv -NoTypeInformation -Append -Path $Csv
foreach ($field in "CpuPercent","WorkingSetMiB","PrivateMiB","Handles") {
  $rows | Measure-Object -Property $field -Minimum -Maximum -Average
}
