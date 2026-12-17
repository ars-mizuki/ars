# Isolated Windows CI only. Test the same ARS entry point as the Dock.
param([Parameter(Mandatory=$true)][string]$Shell)
$ErrorActionPreference='Stop'
if (Get-Process -Name 'ARS Files' -ErrorAction SilentlyContinue) {throw 'Existing browser on test desktop'}
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class WindowsOf {
    delegate bool Visitor(IntPtr handle, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visitor,IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out int id);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle, out Rect rect);
    struct Rect { public int l,t,r,b; }
    public static IntPtr[] Browser(int pid) {
        var result=new List<IntPtr>();
        EnumWindows((h,p)=>{
            int id; Rect rect;
            GetWindowThreadProcessId(h, out id);
            if(id==pid && IsWindowVisible(h) && GetWindowRect(h,out rect) && rect.r-rect.l>360 && rect.b-rect.t>200) result.Add(h);
            return true;
        },IntPtr.Zero);
        return result.ToArray();
    }
}
'@
function BrowserWindows {
  foreach ($app in Get-Process -Name 'ARS Files' -ErrorAction SilentlyContinue) { [WindowsOf]::Browser($app.Id) }
}
try {
  $launch=Start-Process $Shell -ArgumentList '--files' -PassThru
  if (!$launch.WaitForExit(12000) -or $launch.ExitCode) {throw 'Launcher failed'}
  for ($i=0; $i -lt 40 -and !(BrowserWindows); $i++) { Start-Sleep -Milliseconds 500 }
  Start-Sleep 2
  $before=@(BrowserWindows)
  if ($before.Count -ne 1) { throw "Expected one browser after launch, got $($before.Count)" }
  foreach ($request in @('--files','--files C:\Windows','--files C:\Windows')) {
    $launch=Start-Process $Shell -ArgumentList $request -PassThru
    if (!$launch.WaitForExit(12000) -or $launch.ExitCode) {throw 'Repeat launch failed'}
    Start-Sleep 2
    $after=@(BrowserWindows)
    if ($after.Count -ne 1 -or $after[0] -ne $before[0]) { throw "Browser changed after $request" }
    Write-Host "Single window retained $after for $request"
  }
} finally {
  Get-Process -Name 'ARS Files' -ErrorAction SilentlyContinue | ForEach-Object { [void]$_.CloseMainWindow() }
}
