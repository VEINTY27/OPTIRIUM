; ==============================================================================
; OPTIRIUM - Script de Instalación Oficial Inno Setup
; Optimización Modular, Segura y Reversible para Windows 11
; Versión: 2.1.1 (Fase 2)
; ==============================================================================

#define MyAppName "OPTIRIUM"
#define MyAppVersion "2.1.1"
#define MyAppPublisher "OPTIRIUM Team"
#define MyAppExeName "OPTIRIUM.exe"
#define MyAppAssocName MyAppName + " File"
#define MyAppAssocExt ".opt"
#define MyAppAssocKey StringChange(MyAppAssocName, " ", "") + MyAppAssocExt

[Setup]
; Identificador GUID único de la aplicación
AppId={{D3F9B7A2-823E-45E9-9CF8-16B45927D3A1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Requiere privilegios de Administrador para instalar en Program Files y crear accesos directos
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#SourcePath}\..\Instalador
OutputBaseFilename=OPTIRIUM_Setup_v2.1.1
SetupIconFile={#SourcePath}\app_icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
MinVersion=10.0.22000

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourcePath}\publish_final\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\app_icon.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\app_icon.ico"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\app_icon.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall runascurrentuser

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
// Al desinstalar, ofrecer revertir de manera limpia todos los cambios del sistema usando la línea base de OPTIRIUM
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    if (not UninstallSilent()) and (MsgBox('¿Deseas restablecer la configuración predeterminada de Windows (servicios, directivas y línea base de OPTIRIUM) antes de desinstalar?', mbConfirmation, MB_YESNO) = IDYES) then
    begin
      if not Exec(ExpandConstant('{app}\{#MyAppExeName}'), '--revert-silent', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      begin
        ShellExec('runas', ExpandConstant('{app}\{#MyAppExeName}'), '--revert-silent', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
      end;
    end;
  end;
end;
