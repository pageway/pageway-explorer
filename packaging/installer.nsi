Unicode true
SetCompressor /SOLID lzma
ManifestDPIAware true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "nsDialogs.nsh"
!include "WinVer.nsh"
!include "x64.nsh"

!ifndef VERSION
  !error "VERSION is required"
!endif
!ifndef ARCH
  !error "ARCH is required"
!endif
!ifndef OUTPUT_FILE
  !error "OUTPUT_FILE is required"
!endif
!ifndef PUBLISH_DIR
  !error "PUBLISH_DIR is required"
!endif
!ifndef WEB_DIR
  !error "WEB_DIR is required"
!endif
!ifndef ROOT_DIR
  !error "ROOT_DIR is required"
!endif
!ifndef BUILD_ASSETS
  !error "BUILD_ASSETS is required"
!endif

!define PRODUCT_NAME "Pageway Explorer"
!define PRODUCT_PUBLISHER "Pageway"
!define SERVICE_NAME "Pageway Explorer"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${PRODUCT_NAME}"
!define SETTINGS_KEY "Software\${PRODUCT_NAME}"

Name "${PRODUCT_NAME}"
OutFile "${OUTPUT_FILE}"
Icon "${ROOT_DIR}\assets\pageway-app.ico"
UninstallIcon "${ROOT_DIR}\assets\pageway-app.ico"
InstallDir "$PROGRAMFILES64\${PRODUCT_NAME}"
RequestExecutionLevel admin
BrandingText "${PRODUCT_NAME} ${VERSION}"
VIProductVersion "${VERSION}.0"
VIFileVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${PRODUCT_NAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "${PRODUCT_NAME} installer"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "MIT"
VIAddVersionKey "CompanyName" "${PRODUCT_PUBLISHER}"

!define MUI_ICON "${ROOT_DIR}\assets\pageway-app.ico"
!define MUI_UNICON "${ROOT_DIR}\assets\pageway-app.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEFINISHPAGE_BITMAP "${BUILD_ASSETS}\welcome.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_BITMAP "${BUILD_ASSETS}\header.bmp"
!define MUI_HEADERIMAGE_RIGHT
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!define MUI_DIRECTORYPAGE_TEXT_TOP "$(DirectoryText)"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
Page custom ConfigCreate ConfigLeave
!insertmacro MUI_PAGE_INSTFILES
!define MUI_PAGE_CUSTOMFUNCTION_SHOW FinishShow
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_RESERVEFILE_LANGDLL

LangString WelcomeText ${LANG_ENGLISH} "Setup will install Pageway Explorer on this computer.$\r$\n$\r$\nPageway Explorer opens this PC's files and network shares in a browser, using your Windows account permissions.$\r$\n$\r$\nClick Next to continue."
LangString WelcomeText ${LANG_SIMPCHINESE} "将在计算机上安装 Pageway Explorer。$\r$\n$\r$\nPageway Explorer 在浏览器中打开这台电脑的文件和网络共享，使用你的 Windows 账户权限。$\r$\n$\r$\n单击“下一步”继续。"
LangString DirectoryText ${LANG_ENGLISH} "Choose where to install Pageway Explorer, then click Next."
LangString DirectoryText ${LANG_SIMPCHINESE} "选择 Pageway Explorer 的安装文件夹，然后单击“下一步”。"
LangString ConfigTitle ${LANG_ENGLISH} "Connection settings"
LangString ConfigTitle ${LANG_SIMPCHINESE} "连接设置"
LangString ConfigSubtitle ${LANG_ENGLISH} "Only the web port needs to be configured."
LangString ConfigSubtitle ${LANG_SIMPCHINESE} "只需设置网页端口。"
LangString PortLabel ${LANG_ENGLISH} "Web port (default: 7174)"
LangString PortLabel ${LANG_SIMPCHINESE} "网页端口（默认：7174）"
LangString PreparationHint ${LANG_ENGLISH} "Setup allows Pageway Explorer through Windows Firewall and installs a Windows service that runs under the Local Service account without user sign-in."
LangString PreparationHint ${LANG_SIMPCHINESE} "安装将允许 Pageway Explorer 通过防火墙，并安装以本地服务账户运行、无需用户登录的 Windows 服务。"
LangString InvalidPort ${LANG_ENGLISH} "Enter a port from 1 to 65535."
LangString InvalidPort ${LANG_SIMPCHINESE} "请输入 1 到 65535 之间的端口。"
LangString UnsupportedWindows ${LANG_ENGLISH} "Pageway Explorer requires Windows 10 or later, or Windows Server 2016 or later."
LangString UnsupportedWindows ${LANG_SIMPCHINESE} "Pageway Explorer 需要 Windows 10 或更高版本，或 Windows Server 2016 或更高版本。"
LangString FirewallFailed ${LANG_ENGLISH} "Pageway Explorer could not add its Windows Firewall rule. Check the installation log and run the installer again."
LangString FirewallFailed ${LANG_SIMPCHINESE} "无法添加 Pageway Explorer 的防火墙规则。请检查安装日志后重新运行安装程序。"
LangString ServiceFailed ${LANG_ENGLISH} "The Pageway Explorer Windows service could not be stopped, configured, started, or removed. Check the installation log and run the installer again."
LangString ServiceFailed ${LANG_SIMPCHINESE} "Pageway Explorer Windows 服务无法停止、配置、启动或删除。请检查安装日志后重新运行安装程序。"
LangString DataDirFailed ${LANG_ENGLISH} "The machine-wide Pageway Explorer data directory could not be secured. Check the installation log and run the installer again."
LangString DataDirFailed ${LANG_SIMPCHINESE} "无法创建或保护 Pageway Explorer 的机器级数据目录。请检查安装日志后重新运行安装程序。"
LangString FinishText ${LANG_ENGLISH} "Pageway Explorer is installed as an automatic Windows service and runs without user sign-in.$\r$\n$\r$\nOn another device on the same network, open one of these addresses in a browser:"
LangString FinishText ${LANG_SIMPCHINESE} "Pageway Explorer 已安装为自动启动的 Windows 服务，无需用户登录即可运行。$\r$\n$\r$\n在同一网络的另一台设备上，用浏览器打开以下任一地址："
LangString FinishHint ${LANG_ENGLISH} "The first visit guides you through trusting this PC's certificate (recommended) or connecting over HTTP. If this PC's IP address changes, use the new address with port $Port."
LangString FinishHint ${LANG_SIMPCHINESE} "首次打开会引导你信任这台电脑的证书（推荐）或改用 HTTP 连接。这台电脑的 IP 地址变化后，请改用新地址加端口 $Port。"
LangString NoAddress ${LANG_ENGLISH} "No network address was found. Use this PC's IP address with port $Port."
LangString NoAddress ${LANG_SIMPCHINESE} "未检测到网络地址。请使用这台电脑的 IP 地址加端口 $Port。"
LangString RemoveData ${LANG_ENGLISH} "Also delete Pageway Explorer configuration, certificates and logs?"
LangString RemoveData ${LANG_SIMPCHINESE} "是否同时删除 Pageway Explorer 的配置、证书和日志？"

Var Dialog
Var PortInput
Var Port
Var ConfigDir
Var RemoveData
Var Addresses

!macro STR_CONTAINS_FUNCTION PREFIX
Function ${PREFIX}StrContains
  Exch $R1
  Exch
  Exch $R2
  Push $R3
  Push $R4
  Push $R5
  StrLen $R3 $R1
  StrCpy $R4 0
  ${Do}
    StrCpy $R5 $R2 $R3 $R4
    ${If} $R5 == $R1
      ${ExitDo}
    ${EndIf}
    ${If} $R5 == ""
      StrCpy $R1 ""
      ${ExitDo}
    ${EndIf}
    IntOp $R4 $R4 + 1
  ${Loop}
  Pop $R5
  Pop $R4
  Pop $R3
  Pop $R2
  Exch $R1
FunctionEnd
!macroend

!macro STOP_GATEWAY_FUNCTION PREFIX
Function ${PREFIX}StopGateway
  nsExec::ExecToLog 'sc.exe stop "${SERVICE_NAME}"'
  StrCpy $0 1
  StrCpy $R6 0
  ${Do}
    nsExec::ExecToStack 'sc.exe query "${SERVICE_NAME}"'
    Pop $R7
    Pop $R8
    ${If} $R7 != 0
      StrCpy $0 0
      ${ExitDo}
    ${EndIf}
    Push $R8
    Push "STOPPED"
    Call ${PREFIX}StrContains
    Pop $R9
    ${If} $R9 != ""
      StrCpy $0 0
      ${ExitDo}
    ${EndIf}
    Sleep 250
    IntOp $R6 $R6 + 1
    ${If} $R6 >= 120
      ${ExitDo}
    ${EndIf}
  ${Loop}
FunctionEnd
!macroend

!insertmacro STR_CONTAINS_FUNCTION ""
!insertmacro STR_CONTAINS_FUNCTION "un."
!insertmacro STOP_GATEWAY_FUNCTION ""
!insertmacro STOP_GATEWAY_FUNCTION "un."

Function .onInit
  ${IfNot} ${Silent}
    !insertmacro MUI_LANGDLL_DISPLAY
  ${EndIf}
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP|MB_OK "$(UnsupportedWindows)" /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  SetShellVarContext all
  StrCpy $ConfigDir "$APPDATA\${PRODUCT_NAME}"
  StrCpy $Port "7174"
  ReadRegStr $0 HKLM "${SETTINGS_KEY}" "InstallLocation"
  ${If} $0 != ""
    StrCpy $INSTDIR $0
  ${EndIf}
  ReadRegStr $0 HKLM "${SETTINGS_KEY}" "Port"
  ${If} $0 != ""
    StrCpy $Port $0
  ${EndIf}
FunctionEnd

Function ConfigCreate
  !insertmacro MUI_HEADER_TEXT "$(ConfigTitle)" "$(ConfigSubtitle)"
  nsDialogs::Create 1018
  Pop $Dialog
  ${If} $Dialog == error
    Abort
  ${EndIf}

  ${NSD_CreateLabel} 0 0 100% 14u "$(PortLabel)"
  Pop $0
  ${NSD_CreateText} 0 18u 100% 14u $Port
  Pop $PortInput
  ${NSD_SetTextLimit} $PortInput 5

  ${NSD_CreateLabel} 0 46u 100% 42u "$(PreparationHint)"
  Pop $0

  nsDialogs::Show
FunctionEnd

Function ConfigLeave
  ${NSD_GetText} $PortInput $Port
  ${If} $Port < 1
  ${OrIf} $Port > 65535
    MessageBox MB_ICONEXCLAMATION|MB_OK "$(InvalidPort)"
    Abort
  ${EndIf}
FunctionEnd

Function FinishShow
  ShowWindow $mui.FinishPage.Text ${SW_HIDE}
  ${NSD_CreateLabel} 120u 16u 195u 30u "$(FinishText)"
  Pop $0
  SetCtlColors $0 "" "${MUI_BGCOLOR}"
  ${If} $Addresses == ""
    StrCpy $Addresses "$(NoAddress)"
  ${EndIf}
  nsDialogs::CreateControl EDIT ${DEFAULT_STYLES}|${WS_TABSTOP}|${ES_MULTILINE}|${ES_AUTOVSCROLL}|${ES_READONLY} ${WS_EX_CLIENTEDGE} 120u 49u 195u 44u $Addresses
  Pop $0
  SetCtlColors $0 "" "FFFFFF"
  ${NSD_CreateLabel} 120u 97u 195u 26u "$(FinishHint)"
  Pop $0
  SetCtlColors $0 "" "${MUI_BGCOLOR}"
FunctionEnd

Section "Install"
  SetRegView 64
  SetShellVarContext all
  Call StopGateway
  ${If} $0 != 0
    MessageBox MB_ICONSTOP|MB_OK "$(ServiceFailed)" /SD IDOK
    Abort
  ${EndIf}
  SetOutPath $INSTDIR
  File /r "${PUBLISH_DIR}\*.*"
  SetOutPath "$INSTDIR\web"
  File /r "${WEB_DIR}\*.*"

  SetDetailsPrint both
  CreateDirectory $ConfigDir
  nsExec::ExecToStack 'icacls.exe "$ConfigDir" /inheritance:r /grant:r "*S-1-5-18:(OI)(CI)F" "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-19:(OI)(CI)F"'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
    MessageBox MB_ICONSTOP|MB_OK "$(DataDirFailed)" /SD IDOK
    Abort
  ${EndIf}

  nsExec::ExecToLog 'netsh.exe advfirewall firewall delete rule name="${PRODUCT_NAME}"'
  nsExec::ExecToLog 'netsh.exe advfirewall firewall add rule name="${PRODUCT_NAME}" dir=in action=allow program="$INSTDIR\pageway-explorer.exe" protocol=TCP profile=any enable=yes'
  Pop $0
  ${If} $0 != 0
    MessageBox MB_ICONEXCLAMATION|MB_OK "$(FirewallFailed)" /SD IDOK
  ${EndIf}

  WriteRegStr HKLM "${SETTINGS_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${SETTINGS_KEY}" "Port" "$Port"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "Publisher" "${PRODUCT_PUBLISHER}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\pageway-explorer.exe"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr HKLM "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\uninstall.exe" /S'
  WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoRepair" 1

  nsExec::ExecToLog 'sc.exe create "${SERVICE_NAME}" start= auto binPath= "\"$INSTDIR\pageway-explorer.exe\" --listen 0.0.0.0:$Port --data-dir \"$ConfigDir\" --web-root \"$INSTDIR\web\" --log \"$ConfigDir\gateway.log\"" DisplayName= "${PRODUCT_NAME}" obj= "NT AUTHORITY\LocalService"'
  nsExec::ExecToStack 'sc.exe config "${SERVICE_NAME}" start= auto binPath= "\"$INSTDIR\pageway-explorer.exe\" --listen 0.0.0.0:$Port --data-dir \"$ConfigDir\" --web-root \"$INSTDIR\web\" --log \"$ConfigDir\gateway.log\"" DisplayName= "${PRODUCT_NAME}"'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
    Goto service_failed
  ${EndIf}
  nsExec::ExecToLog 'sc.exe description "${SERVICE_NAME}" "Browser access to this PC''s files and network shares."'
  nsExec::ExecToStack 'sc.exe failure "${SERVICE_NAME}" reset= 86400 actions= restart/5000/restart/5000/restart/5000'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
    Goto service_failed
  ${EndIf}
  nsExec::ExecToStack 'sc.exe failureflag "${SERVICE_NAME}" 1'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
    Goto service_failed
  ${EndIf}
  nsExec::ExecToStack 'sc.exe start "${SERVICE_NAME}"'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
  ${AndIf} $0 != 1056
    Goto service_failed
  ${EndIf}
  Sleep 500
  nsExec::ExecToStack 'sc.exe query "${SERVICE_NAME}"'
  Pop $0
  Pop $1
  Push $1
  Push "RUNNING"
  Call StrContains
  Pop $2
  ${If} $0 != 0
  ${OrIf} $2 == ""
    Goto service_failed
  ${EndIf}
  Goto service_ready
  service_failed:
    MessageBox MB_ICONSTOP|MB_OK "$(ServiceFailed)" /SD IDOK
    Abort
  service_ready:

  nsExec::ExecToStack '"$INSTDIR\pageway-explorer.exe" --print-urls $Port'
  Pop $0
  Pop $Addresses
  ${If} $0 != 0
    StrCpy $Addresses ""
  ${EndIf}
  WriteUninstaller "$INSTDIR\uninstall.exe"
SectionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
  SetRegView 64
  SetShellVarContext all
  StrCpy $ConfigDir "$APPDATA\${PRODUCT_NAME}"
FunctionEnd

Section "Uninstall"
  SetRegView 64
  SetShellVarContext all
  StrCpy $RemoveData 1
  ${IfNot} ${Silent}
    MessageBox MB_YESNO|MB_ICONQUESTION "$(RemoveData)" IDYES +2
    StrCpy $RemoveData 0
  ${EndIf}

  Call un.StopGateway
  ${If} $0 != 0
    MessageBox MB_ICONSTOP|MB_OK "$(ServiceFailed)" /SD IDOK
    Abort
  ${EndIf}
  nsExec::ExecToStack 'sc.exe delete "${SERVICE_NAME}"'
  Pop $0
  Pop $1
  DetailPrint $1
  ${If} $0 != 0
  ${AndIf} $0 != 1060
    MessageBox MB_ICONSTOP|MB_OK "$(ServiceFailed)" /SD IDOK
    Abort
  ${EndIf}
  nsExec::ExecToLog 'netsh.exe advfirewall firewall delete rule name="${PRODUCT_NAME}"'

  DeleteRegKey HKLM "${UNINSTALL_KEY}"
  DeleteRegKey HKLM "${SETTINGS_KEY}"
  ${If} $RemoveData == 1
    RMDir /r $ConfigDir
  ${EndIf}
  SetOutPath $TEMP
  RMDir /r $INSTDIR
SectionEnd
