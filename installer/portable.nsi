Target amd64-unicode
Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "LogicLib.nsh"
!define MUI_ICON "..\assets\ARS.ico"
!define MUI_UNICON "..\assets\ARS.ico"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ARS"
Name "ARS"
Caption "ARS — Adaptive Responsive Shell"
OutFile "..\dist\ARS-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\ARS"
SetCompressor /SOLID lzma
VIProductVersion "0.7.1.0"
VIAddVersionKey "ProductName" "ARS"
VIAddVersionKey "FileVersion" "0.7.1"
VIAddVersionKey "FileDescription" "ARS Setup"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\ARS.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Indonesian"
!macro CheckRunning
  FindWindow $0 "ARS.Files"
  ${If} $0 == 0
    FindWindow $0 "NacreMain" "ARS"
  ${EndIf}
  ${If} $0 != 0
    MessageBox MB_OK|MB_ICONEXCLAMATION "Close ARS Files and exit ARS from the tray before continuing." /SD IDOK
    Abort
  ${EndIf}
!macroend
Function .onInit
  !insertmacro CheckRunning
FunctionEnd
Function un.onInit
  !insertmacro CheckRunning
FunctionEnd
Section
  SetOutPath "$INSTDIR"
  SetOutPath "$INSTDIR\Files"
  File "..\target\release\Files\ARS Files.exe"
  File "..\target\release\Files\directlook.exe"
  File "..\target\release\Files\rustyfiles-shellguard.exe"
  File "..\target\release\Files\rustyfiles-elevated.exe"
  File "..\target\release\Files\rustyfiles_dialog.dll"
  SetOutPath "$INSTDIR"
  File /oname=ARS.pending.exe "..\target\x86_64-pc-windows-gnu\release\ARS.exe"
  replace:
    System::Call 'kernel32::MoveFileExW(w "$INSTDIR\ARS.pending.exe", w "$INSTDIR\ARS.exe", i 9) i.r1'
    StrCmp $1 0 0 ready
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Could not replace ARS.exe. Close ARS, ARS Files and Launcher, then retry. Check write access if the problem persists." /SD IDCANCEL IDRETRY replace
    Delete "$INSTDIR\ARS.pending.exe"
    Abort
  ready:
  File "..\LICENSE.md"
  File "..\NOTICE.md"
  File "..\assets\fonts\Inter-LICENSE.txt"
  File "..\README.md"
  File "..\CHANGELOG.md"
  File "..\BENCHMARK.md"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\ARS Files.lnk" "$INSTDIR\ARS.exe" "--files"
  CreateShortcut "$SMPROGRAMS\ARS.lnk" "$INSTDIR\ARS.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "ARS"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\ARS.exe"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.7.1"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
SectionEnd
Section "Uninstall"
  Delete "$SMPROGRAMS\ARS Files.lnk"
  Delete "$SMPROGRAMS\ARS.lnk"
  DeleteRegKey HKCU "${KEY}"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "ARS"
  nsExec::Exec '"$SYSDIR\schtasks.exe" /Delete /TN "ARS Autostart" /F'
  Pop $0
  Delete "$INSTDIR\Files\ARS Files.exe"
  Delete "$INSTDIR\Files\directlook.exe"
  Delete "$INSTDIR\Files\rustyfiles-shellguard.exe"
  Delete "$INSTDIR\Files\rustyfiles-elevated.exe"
  Delete "$INSTDIR\Files\rustyfiles_dialog.dll"
  RMDir "$INSTDIR\Files"
  Delete "$INSTDIR\ARS.exe"
  Delete "$INSTDIR\LICENSE.md"
  Delete "$INSTDIR\NOTICE.md"
  Delete "$INSTDIR\Inter-LICENSE.txt"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\CHANGELOG.md"
  Delete "$INSTDIR\BENCHMARK.md"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
