; SigxorClipboard NSIS 安装脚本（由 scripts/build-installer.ps1 调用）
; 每用户安装，无需管理员权限；卸载时保留 文档\FNSoftware\SigxorClipboard 中的用户数据。
;
; 编译宏（均由脚本通过 /D 传入）：
;   APP_VERSION   版本号，如 0.1.0
;   SRCDIR        发布目录（含 SigxorClipboard.exe 与 NOTICE）
;   OUTFILE       输出安装包路径
;   ICONFILE      安装包图标（.ico）
;   LICENSEFILE   许可协议文本

Unicode true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"

!ifndef APP_ID
  !define APP_ID "SigxorClipboard"
!endif
!ifndef APP_VERSION
  !define APP_VERSION "0.0.0"
!endif
!ifndef OUTFILE
  !define OUTFILE "SigxorClipboard-${APP_VERSION}-win-x64-setup.exe"
!endif
!ifndef ICONFILE
  !define ICONFILE "..\SigxorClipboard\Resources\icon.ico"
!endif
!ifndef LICENSEFILE
  !define LICENSEFILE "..\LICENSE"
!endif
!ifndef SRCDIR
  !error "SRCDIR must be defined (directory containing ${APP_ID}.exe and NOTICE)"
!endif

!define PRODUCT_NAME "燧岚剪贴板"
!define PRODUCT_SEARCH_ALIAS "Sigxor Clipboard"
!define PRODUCT_LEGACY_NAME "熔岩剪贴板"
!define PRODUCT_LEGACY_SEARCH_ALIAS "SigXor Clipboard"
!define PRODUCT_PUBLISHER "燧岚"
!define PRODUCT_URL "https://github.com/pengcunfu/sigxor-clipboard"
!define APP_LEGACY_ID "SigXorClipboard"
!define APP_LEGACY_EXE "SigXorClipboard.exe"
!define APP_KEY "Software\${APP_ID}"
!define LEGACY_APP_KEY "Software\${APP_LEGACY_ID}"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}"
!define LEGACY_UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_LEGACY_ID}"
!define RUN_KEY "Software\Microsoft\Windows\CurrentVersion\Run"
!define LEGACY_INSTALL_DIR "$LOCALAPPDATA\Programs\${APP_LEGACY_ID}"

Name "${PRODUCT_NAME}"
OutFile "${OUTFILE}"
InstallDir "$LOCALAPPDATA\Programs\${APP_ID}"
InstallDirRegKey HKCU "${APP_KEY}" "InstallDir"
RequestExecutionLevel user
ShowInstDetails show
ShowUninstDetails show
BrandingText "${PRODUCT_NAME} ${APP_VERSION}"

VIProductVersion "${APP_VERSION}.0"
VIFileVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "${PRODUCT_NAME}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "FileDescription" "${PRODUCT_NAME} 安装程序"
VIAddVersionKey "CompanyName" "${PRODUCT_PUBLISHER}"
VIAddVersionKey "LegalCopyright" "© 2026 pengcunfu"
VIAddVersionKey "OriginalFilename" "${APP_ID}-${APP_VERSION}-win-x64-setup.exe"

!define MUI_ICON "${ICONFILE}"
!define MUI_UNICON "${ICONFILE}"
!define MUI_ABORTWARNING

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${LICENSEFILE}"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_ID}.exe"
!define MUI_FINISHPAGE_RUN_TEXT "运行 ${PRODUCT_NAME}"
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "English"

LangString DESC_MAIN ${LANG_SIMPCHINESE} "安装 ${PRODUCT_NAME} 主程序与卸载程序。"
LangString DESC_MAIN ${LANG_ENGLISH} "Install ${PRODUCT_NAME} and its uninstaller."
LangString DESC_DESKTOP ${LANG_SIMPCHINESE} "在桌面创建快捷方式。"
LangString DESC_DESKTOP ${LANG_ENGLISH} "Create a desktop shortcut."
LangString MSG_NO_DOTNET ${LANG_SIMPCHINESE} "未检测到 .NET 10 Desktop Runtime（x64）。$\r$\n程序需要该运行时才能启动，可从 https://dotnet.microsoft.com/download/dotnet/10.0 下载安装。$\r$\n$\r$\n是否仍要继续安装？"
LangString MSG_NO_DOTNET ${LANG_ENGLISH} ".NET 10 Desktop Runtime (x64) was not detected.$\r$\nThe application requires it to run. Download it from https://dotnet.microsoft.com/download/dotnet/10.0$\r$\n$\r$\nContinue installation anyway?"
LangString MSG_NOT_X64 ${LANG_SIMPCHINESE} "本程序仅支持 64 位 Windows。"
LangString MSG_NOT_X64 ${LANG_ENGLISH} "This application requires 64-bit Windows."

!macro CheckDesktopRuntimeKey KEY
  StrCpy $0 0
  ${Do}
    ClearErrors
    EnumRegValue $1 HKLM "${KEY}" $0
    ${If} ${Errors}
      ${ExitDo}
    ${EndIf}
    ${If} $1 == ""
      ${ExitDo}
    ${EndIf}
    StrCpy $2 $1 3
    ${If} $2 == "10."
      StrCpy $R0 1
      ${ExitDo}
    ${EndIf}
    IntOp $0 $0 + 1
  ${Loop}
!macroend

Function CheckRuntime
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "$(MSG_NOT_X64)"
    Abort
  ${EndIf}

  ; .NET 官方 x64 运行时把共享框架版本写在 WOW6432Node 下的 sharedfx 键里，
  ; 32 位视图与 64 位视图都查一遍，兼容不同的安装方式。
  StrCpy $R0 0
  SetRegView 32
  !insertmacro CheckDesktopRuntimeKey "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App"
  SetRegView 64
  !insertmacro CheckDesktopRuntimeKey "SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App"
  SetRegView 32

  ${If} $R0 != 1
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "$(MSG_NO_DOTNET)" /SD IDYES IDYES +2
    Abort
  ${EndIf}
FunctionEnd

Function KillApp
  nsExec::Exec 'taskkill /F /IM ${APP_ID}.exe'
  Pop $0
  nsExec::Exec 'taskkill /F /IM ${APP_LEGACY_EXE}'
  Pop $0
FunctionEnd

Function un.KillApp
  nsExec::Exec 'taskkill /F /IM ${APP_ID}.exe'
  Pop $0
  nsExec::Exec 'taskkill /F /IM ${APP_LEGACY_EXE}'
  Pop $0
FunctionEnd

Function .onInit
  Call CheckRuntime
FunctionEnd

Section "主程序 (Required)" SecMain
  SectionIn RO
  Call KillApp
  Sleep 300

  SetShellVarContext current
  SetOutPath $INSTDIR
  File "${SRCDIR}\${APP_ID}.exe"
  File "${SRCDIR}\NOTICE"
  WriteUninstaller "$INSTDIR\uninstall.exe"

  WriteRegStr HKCU "${APP_KEY}" "InstallDir" "$INSTDIR"

  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${PRODUCT_PUBLISHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_ID}.exe,0"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\uninstall.exe" /S'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "URLInfoAbout" "${PRODUCT_URL}"
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1

  ; 清理旧版本快捷方式（旧中文目录与快捷方式、旧卸载快捷方式、历史桌面快捷方式）
  Delete "$SMPROGRAMS\${PRODUCT_NAME}\${PRODUCT_NAME}.lnk"
  Delete "$SMPROGRAMS\${PRODUCT_NAME}\卸载 ${PRODUCT_NAME}.lnk"
  RMDir "$SMPROGRAMS\${PRODUCT_NAME}"
  Delete "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}\卸载 ${PRODUCT_LEGACY_NAME}.lnk"
  RMDir "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}"
  Delete "$SMPROGRAMS\${APP_ID}\${APP_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_SEARCH_ALIAS}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_LEGACY_SEARCH_ALIAS}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${APP_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${PRODUCT_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${PRODUCT_LEGACY_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_ID}"
  Delete "$DESKTOP\${PRODUCT_NAME}.lnk"
  Delete "$DESKTOP\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$DESKTOP\${APP_ID}.lnk"
  Delete "$DESKTOP\${PRODUCT_SEARCH_ALIAS}.lnk"

  ; 清理旧标识（SigXorClipboard）遗留：旧实例、安装目录、开始菜单目录与快捷方式、
  ; 桌面快捷方式、自启值、应用键与卸载项（BRAND-08）
  Delete "$DESKTOP\${PRODUCT_LEGACY_SEARCH_ALIAS}.lnk"
  Delete "$DESKTOP\${APP_LEGACY_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_LEGACY_ID}\*.lnk"
  RMDir "$SMPROGRAMS\${APP_LEGACY_ID}"
  DeleteRegValue HKCU "${RUN_KEY}" "${APP_LEGACY_ID}"
  DeleteRegKey HKCU "${LEGACY_UNINSTALL_KEY}"
  DeleteRegKey HKCU "${LEGACY_APP_KEY}"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}.bak"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}.rollback"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}"
  Delete "${LEGACY_INSTALL_DIR}\NOTICE"
  Delete "${LEGACY_INSTALL_DIR}\uninstall.exe"
  RMDir "${LEGACY_INSTALL_DIR}"

  ; 开始菜单目录统一为 SigxorClipboard（无空格），目录内只放「燧岚剪贴板」一个
  ; 启动快捷方式（BRAND-05），不再创建英文搜索别名「Sigxor Clipboard」快捷方式。
  ; 不创建卸载快捷方式，卸载走 Windows「设置 > 应用」中的卸载项。
  CreateDirectory "$SMPROGRAMS\${APP_ID}"
  CreateShortcut "$SMPROGRAMS\${APP_ID}\${PRODUCT_NAME}.lnk" "$INSTDIR\${APP_ID}.exe"
SectionEnd

; /o：桌面快捷方式为可选组件，默认不勾选，安装器不得默认在桌面创建快捷方式
Section /o "桌面快捷方式" SecDesktop
  SetShellVarContext current
  CreateShortcut "$DESKTOP\${PRODUCT_NAME}.lnk" "$INSTDIR\${APP_ID}.exe"
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMain} $(DESC_MAIN)
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesktop} $(DESC_DESKTOP)
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  Call un.KillApp
  Sleep 300

  SetShellVarContext current
  Delete "$DESKTOP\${PRODUCT_NAME}.lnk"
  Delete "$DESKTOP\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$DESKTOP\${APP_ID}.lnk"
  Delete "$DESKTOP\${PRODUCT_SEARCH_ALIAS}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_SEARCH_ALIAS}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_LEGACY_SEARCH_ALIAS}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\${APP_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${PRODUCT_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${APP_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_ID}\卸载 ${PRODUCT_LEGACY_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_ID}"
  Delete "$SMPROGRAMS\${PRODUCT_NAME}\${PRODUCT_NAME}.lnk"
  Delete "$SMPROGRAMS\${PRODUCT_NAME}\卸载 ${PRODUCT_NAME}.lnk"
  RMDir "$SMPROGRAMS\${PRODUCT_NAME}"
  Delete "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}\${PRODUCT_LEGACY_NAME}.lnk"
  Delete "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}\卸载 ${PRODUCT_LEGACY_NAME}.lnk"
  RMDir "$SMPROGRAMS\${PRODUCT_LEGACY_NAME}"

  ; 清理旧标识（SigXorClipboard）遗留入口（BRAND-08）
  Delete "$DESKTOP\${PRODUCT_LEGACY_SEARCH_ALIAS}.lnk"
  Delete "$DESKTOP\${APP_LEGACY_ID}.lnk"
  Delete "$SMPROGRAMS\${APP_LEGACY_ID}\*.lnk"
  RMDir "$SMPROGRAMS\${APP_LEGACY_ID}"
  DeleteRegValue HKCU "${RUN_KEY}" "${APP_LEGACY_ID}"
  DeleteRegKey HKCU "${LEGACY_UNINSTALL_KEY}"
  DeleteRegKey HKCU "${LEGACY_APP_KEY}"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}.bak"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}.rollback"
  Delete "${LEGACY_INSTALL_DIR}\${APP_LEGACY_EXE}"
  Delete "${LEGACY_INSTALL_DIR}\NOTICE"
  Delete "${LEGACY_INSTALL_DIR}\uninstall.exe"
  RMDir "${LEGACY_INSTALL_DIR}"

  ; 取消开机自启（HKCU Run），用户数据目录保留不删
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP_ID}"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  DeleteRegKey HKCU "${APP_KEY}"

  Delete "$INSTDIR\${APP_ID}.exe"
  Delete "$INSTDIR\NOTICE"
  Delete "$INSTDIR\uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
