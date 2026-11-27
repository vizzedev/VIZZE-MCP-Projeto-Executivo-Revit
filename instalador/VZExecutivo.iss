; Instalador do suplemento VZ Executivo (Revit 2025) para os computadores dos usuários.
; Instala só para o usuário do Windows (sem pedir administrador). Não instala Claude, skills nem MCP.
;   Revit:  %APPDATA%\Autodesk\Revit\Addins\2025\VZExecutivo.addin + VZExecutivo\VZExecutivo.Lancador.dll
;   Local:  %LOCALAPPDATA%\VZExecutivo\versoes\<versão>\  (suplemento)   e   \rotinas\ (menu e scripts)
; Depois de instalado, o suplemento se atualiza sozinho pelo GitHub (rotinas na hora; suplemento na próxima abertura do Revit).
; Compilado pelo GitHub Actions:  iscc /DVersao=0.2.0 /DOrigem=..\saida instalador\VZExecutivo.iss

#ifndef Versao
  #define Versao "0.0.0"
#endif
#ifndef Origem
  #define Origem "..\saida"
#endif

[Setup]
AppId={{6E1B6C2A-7C3D-4B7E-9C51-2A8F0D4E9B17}
AppName=VZ Executivo (Revit)
AppVersion={#Versao}
AppVerName=VZ Executivo {#Versao}
AppPublisher=Vizze Arquitetura
DefaultDirName={localappdata}\VZExecutivo
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir={#Origem}
OutputBaseFilename=VZExecutivo-Instalador-{#Versao}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=VZ Executivo (suplemento do Revit)
CloseApplications=no

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Files]
Source: "{#Origem}\lancador\VZExecutivo.Lancador.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025\VZExecutivo"; Flags: ignoreversion
Source: "{#Origem}\lancador\VZExecutivo.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025"; Flags: ignoreversion
Source: "{#Origem}\nucleo\*"; DestDir: "{localappdata}\VZExecutivo\versoes\{#Versao}"; Flags: ignoreversion recursesubdirs
Source: "{#Origem}\rotinas\*"; DestDir: "{localappdata}\VZExecutivo\rotinas"; Flags: ignoreversion recursesubdirs

[InstallDelete]
; instalação antiga (suplemento direto, sem lançador) e estado de atualização
Type: files; Name: "{userappdata}\Autodesk\Revit\Addins\2025\VZExecutivo\VZExecutivo.dll"
Type: files; Name: "{userappdata}\Autodesk\Revit\Addins\2025\VZExecutivo\Microsoft.CodeAnalysis*.dll"
Type: files; Name: "{localappdata}\VZExecutivo\estado.json"

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\Autodesk\Revit\Addins\2025\VZExecutivo"
Type: files; Name: "{userappdata}\Autodesk\Revit\Addins\2025\VZExecutivo.addin"
Type: filesandordirs; Name: "{localappdata}\VZExecutivo"

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
  if not DirExists(ExpandConstant('{userappdata}\Autodesk\Revit\Addins\2025')) and
     not DirExists(ExpandConstant('{pf}\Autodesk\Revit 2025')) then
    Result := MsgBox('O Revit 2025 não foi encontrado neste computador. Instalar mesmo assim?', mbConfirmation, MB_YESNO) = IDYES;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  rc: Integer;
begin
  Result := '';
  { O Revit trava os arquivos do suplemento enquanto está aberto }
  if Exec(ExpandConstant('{sys}\cmd.exe'), '/c tasklist /FI "IMAGENAME eq Revit.exe" | find /I "Revit.exe" >nul', '', SW_HIDE, ewWaitUntilTerminated, rc) and (rc = 0) then
    Result := 'Feche o Revit antes de instalar o VZ Executivo e clique em Avançar de novo.';
end;
