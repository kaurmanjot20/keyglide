; Per-user installer: no administrator rights. Build with build-installer.ps1.
Unicode true
!define VERSION "1.0.0"
!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\PadKey"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"

Name "PadKey"
OutFile "..\dist\PadKey-${VERSION}-setup.exe"
InstallDir "$LOCALAPPDATA\Programs\PadKey"
RequestExecutionLevel user
SetCompressor /SOLID lzma
Icon "..\assets\padkey.ico"
UninstallIcon "..\assets\padkey.ico"
ManifestSupportedOS all

Page instfiles
UninstPage uninstConfirm
UninstPage instfiles

!macro CloseApp
  nsExec::Exec 'taskkill /F /IM PadKey.exe'
  Pop $0
  Sleep 1000
!macroend

Section
  !insertmacro CloseApp
  SetOutPath "$INSTDIR"
  File /r "..\publish\*"
  WriteUninstaller "$INSTDIR\uninstall.exe"
  CreateShortcut "$SMPROGRAMS\PadKey.lnk" "$INSTDIR\PadKey.exe"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayName" "PadKey"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayIcon" "$INSTDIR\PadKey.exe"
  WriteRegStr HKCU "${UNINSTALL}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL}" "NoRepair" 1
  IfSilent +2
    Exec '"$INSTDIR\PadKey.exe"'
SectionEnd

; Settings in %APPDATA%\PadKey are kept.
Section "Uninstall"
  !insertmacro CloseApp
  DeleteRegValue HKCU "${RUN}" "PadKey"
  DeleteRegKey HKCU "${UNINSTALL}"
  Delete "$SMPROGRAMS\PadKey.lnk"
  RMDir /r "$INSTDIR"
SectionEnd
