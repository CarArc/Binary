; Binary installer (NSIS, classic Modern UI wizard)
Unicode true
SetCompressor /SOLID lzma

!define APPNAME "Binary"
!define APPVER "2.9.0"
!define PUBLISHER "MaxHwoy"
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Binary"
!define PROGID "Binary.Endscript"

Name "${APPNAME} ${APPVER}"
OutFile "BinarySetup-${APPVER}.exe"
InstallDir "$PROGRAMFILES32\Binary"
InstallDirRegKey HKLM "${UNINSTKEY}" "InstallLocation"
RequestExecutionLevel admin
BrandingText "${APPNAME} ${APPVER} Setup"

VIProductVersion "${APPVER}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "FileDescription" "${APPNAME} Setup"
VIAddVersionKey "FileVersion" "${APPVER}"
VIAddVersionKey "ProductVersion" "${APPVER}"
VIAddVersionKey "CompanyName" "${PUBLISHER}"
VIAddVersionKey "LegalCopyright" "${PUBLISHER}"

!include "MUI2.nsh"
!include "LogicLib.nsh"

!define MUI_ICON "setup.ico"
!define MUI_UNICON "setup.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "wizard.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "wizard.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "header.bmp"
!define MUI_HEADERIMAGE_UNBITMAP "header.bmp"
!define MUI_ABORTWARNING
!define MUI_COMPONENTSPAGE_NODESC

Var StartMenuFolder

!define MUI_WELCOMEPAGE_TEXT "This wizard will install ${APPNAME} ${APPVER}, the Need for Speed texture and binary file editor.$\r$\n$\r$\nIt is recommended that you close any running copy of Binary before continuing.$\r$\n$\r$\nClick Next to continue."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "LICENSE.txt"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!define MUI_STARTMENUPAGE_DEFAULTFOLDER "${APPNAME}"
!define MUI_STARTMENUPAGE_REGISTRY_ROOT HKLM
!define MUI_STARTMENUPAGE_REGISTRY_KEY "${UNINSTKEY}"
!define MUI_STARTMENUPAGE_REGISTRY_VALUENAME "StartMenuFolder"
!insertmacro MUI_PAGE_STARTMENU App $StartMenuFolder
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\Binary.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Run ${APPNAME}"
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_WELCOME
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH

!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ; Binary needs the .NET Core 3.1 Desktop Runtime (x86).
  FindFirst $0 $1 "$PROGRAMFILES32\dotnet\shared\Microsoft.WindowsDesktop.App\3.1.*"
  FindClose $0
  ${If} $1 == ""
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "Binary needs the .NET Core 3.1 Desktop Runtime (x86), which was not found on this PC.$\r$\n$\r$\nOpen the download page now? (Choose the Desktop Runtime, x86.) You can continue the install either way." IDNO +2
      ExecShell "open" "https://dotnet.microsoft.com/en-us/download/dotnet/3.1"
  ${EndIf}
FunctionEnd

Section "Binary (required)" SecMain
  SectionIn RO
  SetShellVarContext all
  SetOutPath "$INSTDIR"
  File "app\*.dll"
  File "app\Binary.exe"
  File "app\Binary.deps.json"
  File "app\Binary.runtimeconfig.json"
  File "binary.ico"
  SetOutPath "$INSTDIR\mainkeys"
  File "app\mainkeys\*.*"
  CreateDirectory "$INSTDIR\userkeys"
  SetOutPath "$INSTDIR"

  ; Binary writes logs and user hash lists next to itself, so let normal users write here.
  nsExec::Exec 'icacls "$INSTDIR" /grant *S-1-5-32-545:(OI)(CI)M /T /Q'
  Pop $0

  WriteUninstaller "$INSTDIR\Uninstall.exe"

  !insertmacro MUI_STARTMENU_WRITE_BEGIN App
    CreateDirectory "$SMPROGRAMS\$StartMenuFolder"
    CreateShortcut "$SMPROGRAMS\$StartMenuFolder\${APPNAME}.lnk" "$INSTDIR\Binary.exe" "" "$INSTDIR\Binary.exe" 0
    CreateShortcut "$SMPROGRAMS\$StartMenuFolder\Uninstall ${APPNAME}.lnk" "$INSTDIR\Uninstall.exe"
  !insertmacro MUI_STARTMENU_WRITE_END

  WriteRegStr HKLM "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayVersion" "${APPVER}"
  WriteRegStr HKLM "${UNINSTKEY}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKLM "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\Binary.exe"
  WriteRegStr HKLM "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "NoRepair" 1
  WriteRegDWORD HKLM "${UNINSTKEY}" "EstimatedSize" 4096
SectionEnd

Section "Open .end files with Binary" SecAssoc
  WriteRegStr HKLM "Software\Classes\.end" "" "${PROGID}"
  WriteRegStr HKLM "Software\Classes\${PROGID}" "" "Endscript File"
  WriteRegStr HKLM "Software\Classes\${PROGID}\DefaultIcon" "" "$INSTDIR\Binary.exe,0"
  WriteRegStr HKLM "Software\Classes\${PROGID}\shell\open\command" "" '"$INSTDIR\Binary.exe" "%1"'
  WriteRegStr HKLM "Software\Classes\Applications\Binary.exe\shell\open\command" "" '"$INSTDIR\Binary.exe" "%1"'
  ; Clear an earlier "Open with" choice so .end opens with this install.
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.end\UserChoice"
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
SectionEnd

Section /o "Desktop shortcut" SecDesktop
  SetShellVarContext all
  CreateShortcut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\Binary.exe" "" "$INSTDIR\Binary.exe" 0
SectionEnd

Section "Uninstall"
  SetShellVarContext all
  !insertmacro MUI_STARTMENU_GETFOLDER App $StartMenuFolder
  Delete "$SMPROGRAMS\$StartMenuFolder\${APPNAME}.lnk"
  Delete "$SMPROGRAMS\$StartMenuFolder\Uninstall ${APPNAME}.lnk"
  RMDir "$SMPROGRAMS\$StartMenuFolder"
  Delete "$DESKTOP\${APPNAME}.lnk"

  Delete "$INSTDIR\*.dll"
  Delete "$INSTDIR\Binary.exe"
  Delete "$INSTDIR\Binary.deps.json"
  Delete "$INSTDIR\Binary.runtimeconfig.json"
  Delete "$INSTDIR\binary.ico"
  Delete "$INSTDIR\MainLog.txt"
  Delete "$INSTDIR\EndError.log"
  RMDir /r "$INSTDIR\mainkeys"
  Delete "$INSTDIR\Uninstall.exe"
  ; userkeys holds your own hash lists, so it is kept unless empty.
  RMDir "$INSTDIR\userkeys"
  RMDir "$INSTDIR"

  ReadRegStr $0 HKLM "Software\Classes\.end" ""
  ${If} $0 == "${PROGID}"
    DeleteRegKey HKLM "Software\Classes\.end"
  ${EndIf}
  DeleteRegKey HKLM "Software\Classes\${PROGID}"
  DeleteRegKey HKLM "Software\Classes\Applications\Binary.exe"
  DeleteRegKey HKLM "${UNINSTKEY}"
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
SectionEnd
