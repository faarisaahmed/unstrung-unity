; The Windows setup program. Built on a Mac by release.sh with makensis. Installs for one person, so Windows never asks for an administrator.
Unicode true
ManifestDPIAware true
!include "MUI2.nsh"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\UNSTRUNG"
Name "UNSTRUNG"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\UNSTRUNG"
InstallDirRegKey HKCU "${KEY}" "InstallLocation"
RequestExecutionLevel user
; the game data is packed already: lzma takes ten minutes to save a few percent
SetCompressor zlib
BrandingText "UNSTRUNG ${VERSION}"
VIProductVersion "${VERSION}.0.0"
VIAddVersionKey "ProductName" "UNSTRUNG"
VIAddVersionKey "FileDescription" "UNSTRUNG setup"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Unstrung"

!define MUI_ICON "${ICON}"
!define MUI_UNICON "${ICON}"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${SIDE}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\UNSTRUNG.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Play now"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Section
  ; an update must not leave old files behind
  RMDir /r "$INSTDIR\UNSTRUNG_Data"
  SetOutPath "$INSTDIR"
  File /r /x "*_BurstDebugInformation_DoNotShip" /x "*.pdb" "${SRC}/*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\UNSTRUNG.lnk" "$INSTDIR\UNSTRUNG.exe"
  CreateShortcut "$DESKTOP\UNSTRUNG.lnk" "$INSTDIR\UNSTRUNG.exe"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "DisplayName" "UNSTRUNG"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\UNSTRUNG.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  SectionGetSize 0 $0
  WriteRegDWORD HKCU "${KEY}" "EstimatedSize" $0
SectionEnd

; Saves live in the registry under Software\Unstrung\UNSTRUNG. Never write to or delete Software\UNSTRUNG here: the registry ignores case.
Section "Uninstall"
  RMDir /r "$INSTDIR\UNSTRUNG_Data"
  RMDir /r "$INSTDIR\MonoBleedingEdge"
  RMDir /r "$INSTDIR\D3D12"
  Delete "$INSTDIR\*.dll"
  Delete "$INSTDIR\*.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\UNSTRUNG.lnk"
  Delete "$DESKTOP\UNSTRUNG.lnk"
  DeleteRegKey HKCU "${KEY}"
SectionEnd
