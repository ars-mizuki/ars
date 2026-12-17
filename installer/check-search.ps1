# Test the Win-tap handler at the WM_HOTKEY boundary on an isolated CI desktop.
param([string]$Exe='target/release/ARS.exe')
$ErrorActionPreference='Stop'
if (Get-Process -Name ARS -ErrorAction SilentlyContinue) {throw 'Existing shell on test desktop'}
$env:ARS_CONFIG_DIR=Join-Path $env:RUNNER_TEMP 'ARS Search test'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class SearchProbe {
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
    public static bool Visible(string cls) {
        return IsWindowVisible(FindWindowEx(IntPtr.Zero,IntPtr.Zero,cls,null));
    }
    public static void Toggle() {
        IntPtr ctl=FindWindowEx(new IntPtr(-3),IntPtr.Zero,"AbraSpotCtl",null);
        if(ctl==IntPtr.Zero || !PostMessage(ctl,0x312,IntPtr.Zero,IntPtr.Zero)) throw new Exception("No hotkey controller");
    }
}
'@
$main=Start-Process $Exe -ArgumentList '--dock-mode','peek','--exit-after','18' -PassThru
function Expect-Desktop([bool]$Visible) {
  for ($i=0; $i -lt 20; $i++) {
    Start-Sleep -Milliseconds 100
    $dock=[SearchProbe]::Visible('NacreDock')
    $search=[SearchProbe]::Visible('AbraSpotlight')
    if ($dock -eq $Visible -and $search -eq $Visible) {
      Write-Host "Dock=$dock Search=$search"
      return
    }
  }
  throw "Expected $Visible. Dock=$dock Search=$search"
}
try {
  Start-Sleep 5
  Expect-Desktop $false
  [SearchProbe]::Toggle()
  Expect-Desktop $true
  Start-Sleep 1
  Expect-Desktop $true
  [SearchProbe]::Toggle()
  Expect-Desktop $false
} finally {
  [void]$main.WaitForExit(22000)
  Get-Content "$env:ARS_CONFIG_DIR/ARS.log" -Tail 15 -ErrorAction SilentlyContinue
}
