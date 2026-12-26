; Per-user installer: no administrator rights. Build with build-installer.ps1.
Unicode true
!define VERSION "1.0.0"
!define UNINSTALL "Software\Microsoft\Windows\CurrentVersion\Uninstall\KeyGlide"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"

Name "KeyGlide"
OutFile "..\dist\KeyGlide-${VERSION}-setup.exe"
InstallDir "$LOCALAPPDATA\Programs\KeyGlide"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestSupportedOS all
ManifestDPIAware true
BrandingText " "

; Modern UI ships with NSIS.
!include "MUI2.nsh"
!define MUI_ICON "..\assets\keyglide.ico"
!define MUI_UNICON "..\assets\keyglide.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "sidebar.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "sidebar.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "header.bmp"
!define MUI_HEADERIMAGE_UNBITMAP "header.bmp"

!define MUI_WELCOMEPAGE_TITLE "Set up KeyGlide"
!define MUI_WELCOMEPAGE_TEXT "Hold one key and your touchpad becomes a control pad.$\r$\n$\r$\nKeyGlide installs for your account only, so it needs no administrator rights. If it is already running, it will be closed first."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "KeyGlide is ready"
!define MUI_FINISHPAGE_TEXT "Hold your key to open the pad. It is Left Alt unless you have picked another."
!define MUI_FINISHPAGE_RUN "$INSTDIR\KeyGlide.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Open KeyGlide"
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

!macro CloseApp
  nsExec::Exec 'taskkill /F /IM KeyGlide.exe'
  Pop $0
  Sleep 1000
!macroend

; The app was called PadKey. Take that copy away so that two do not run. Its settings stay in
; %APPDATA%, and its startup entry stays for KeyGlide to take over.
!macro RemoveOldName
  IfFileExists "$LOCALAPPDATA\Programs\PadKey\PadKey.exe" 0 old_done
  nsExec::Exec 'taskkill /F /IM PadKey.exe'
  Pop $0
  Sleep 1000
  Delete "$SMPROGRAMS\PadKey.lnk"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\PadKey"
  RMDir /r "$LOCALAPPDATA\Programs\PadKey"
  old_done:
!macroend

Section
  !insertmacro CloseApp
  !insertmacro RemoveOldName
  SetOutPath "$INSTDIR"
  File /r "..\publish\*"
  File "..\LICENSE"
  File "..\LICENSE-EXCEPTION.txt"
  File "..\THIRD-PARTY-NOTICES.txt"
  WriteUninstaller "$INSTDIR\uninstall.exe"
  CreateShortcut "$SMPROGRAMS\KeyGlide.lnk" "$INSTDIR\KeyGlide.exe"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayName" "KeyGlide"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL}" "DisplayIcon" "$INSTDIR\KeyGlide.exe"
  WriteRegStr HKCU "${UNINSTALL}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL}" "NoRepair" 1
SectionEnd

; Settings in %APPDATA%\KeyGlide are kept.
Section "Uninstall"
  !insertmacro CloseApp
  DeleteRegValue HKCU "${RUN}" "KeyGlide"
  DeleteRegKey HKCU "${UNINSTALL}"
  Delete "$SMPROGRAMS\KeyGlide.lnk"
  RMDir /r "$INSTDIR"
SectionEnd
