; Vitrina - Copyright (C) 2026 pablolaya_
; SPDX-License-Identifier: GPL-3.0-only
; Instalador de Vitrina. Se genera con instalador\crear.ps1
; Con /DPrueba se crea una variante aislada (otro nombre, identificador y carpeta de datos) para probarlo sin tocar una Vitrina real.
#ifndef Exe
  #error Usa instalador\crear.ps1
#endif
#define Version GetVersionNumbersString(Exe)
#define Version Copy(Version, 1, RPos(".", Version) - 1)
#ifdef Prueba
  #define Nombre "Vitrina Prueba"
  #define Id "{{0B6B1E52-7D0F-4C36-9B51-7A3C52E1D0AA}"
#else
  #define Nombre "Vitrina"
  #define Id "{{6D0E6C1B-3F0E-4B7D-9C55-2B1F5A8E4C10}"
#endif

[Setup]
; El identificador no debe cambiar nunca: es lo que permite actualizar sobre la versión anterior.
AppId={#Id}
AppName={#Nombre}
AppVersion={#Version}
AppVerName={#Nombre} {#Version}
AppPublisher=pablolaya_
AppCopyright=Copyright (C) 2026 pablolaya_
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#Nombre}
DisableProgramGroupPage=yes
DisableDirPage=auto
; Solo para el usuario actual: no pide permisos de administrador.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#Salida}
OutputBaseFilename={#StringChange(Nombre, " ", "-")}-Setup-{#Version}
SetupIconFile=..\assets\vitrina.ico
WizardSmallImageFile=..\ui\logo.png
UninstallDisplayIcon={app}\Vitrina.exe
UninstallDisplayName={#Nombre}
ShowLanguageDialog=auto
WizardStyle=modern dynamic
; Vitrina.exe ya va comprimido
Compression=lzma2/fast
CloseApplications=yes
RestartApplications=no

[Languages]
; El primero es el que se usa si Windows está en otro idioma
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
en.InstalandoWebView=Installing Microsoft Edge WebView2...
es.InstalandoWebView=Instalando Microsoft Edge WebView2...
en.ParaQueWebView=Vitrina needs it to show its interface. It may take a few minutes.
es.ParaQueWebView=Vitrina lo necesita para mostrar su interfaz. Puede tardar unos minutos.
en.FalloWebView=Microsoft Edge WebView2 could not be installed, and Vitrina will not open without it.%n%nCheck your internet connection and run this installer again.
es.FalloWebView=No se pudo instalar Microsoft Edge WebView2, y Vitrina no se abrirá sin él.%n%nComprueba tu conexión a internet y vuelve a ejecutar este instalador.
en.BorrarDatos=Do you also want to delete your library, your notes and your play time?%n%nIf you choose No, they will still be there when you install Vitrina again. Your games are not touched in any case.
es.BorrarDatos=¿Quieres borrar también tu biblioteca, tus notas y el tiempo jugado?%n%nSi eliges No, los encontrarás igual cuando vuelvas a instalar Vitrina. Tus juegos no se tocan en ningún caso.

[Tasks]
Name: "escritorio"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#Exe}"; DestDir: "{app}"; DestName: "Vitrina.exe"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\legal\PRIVACY.md"; DestDir: "{app}"; DestName: "PRIVACY.txt"; Flags: ignoreversion
Source: "..\legal\PRIVACIDAD.md"; DestDir: "{app}"; DestName: "PRIVACIDAD.txt"; Flags: ignoreversion
Source: "..\legal\AVISOS-DE-TERCEROS.txt"; DestDir: "{app}"; DestName: "THIRD-PARTY-NOTICES.txt"; Flags: ignoreversion
Source: "descargas\webview2\MicrosoftEdgeWebview2Setup.exe"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\{#Nombre}"; Filename: "{app}\Vitrina.exe"
Name: "{autodesktop}\{#Nombre}"; Filename: "{app}\Vitrina.exe"; Tasks: escritorio

[Run]
Filename: "{app}\Vitrina.exe"; Description: "{cm:LaunchProgram,{#Nombre}}"; Flags: nowait postinstall skipifsilent
; Al actualizarse desde la propia Vitrina
Filename: "{app}\Vitrina.exe"; Flags: nowait; Check: Reabrir

[Code]
const
  ClaveInicio = 'Software\Microsoft\Windows\CurrentVersion\Run';
  ClaveWebView = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

var
  Programa: String;
  Terminado: Boolean;

function Reabrir: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:REABRIR|0}') = '1');
end;

function CarpetaDatos: String;
begin
  Result := ExpandConstant('{userappdata}\{#Nombre}');
end;

function VersionValida(Raiz: Integer; Clave: String): Boolean;
var
  V: String;
begin
  Result := RegQueryStringValue(Raiz, Clave, 'pv', V) and (V <> '') and (V <> '0.0.0.0');
end;

function HayWebView2: Boolean;
begin
  Result := VersionValida(HKLM32, 'SOFTWARE\' + ClaveWebView) or VersionValida(HKCU, 'Software\' + ClaveWebView);
end;

{ Pide a la Vitrina instalada que guarde y se cierre. Solo responde si es la de esta carpeta. }
procedure CerrarVitrina;
var
  Codigo: Integer;
begin
  if not FileExists(ExpandConstant('{app}\Vitrina.exe')) then Exit;
  Exec(ExpandConstant('{app}\Vitrina.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
  { Margen para que Windows libere el archivo }
  Sleep(700);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Programa := ExpandConstant('{app}\Vitrina.exe');
  CerrarVitrina;
  Result := '';
#ifdef Prueba
  if ExpandConstant('{param:FALLAR|0}') = '1' then Result := 'Fallo de prueba';
#endif
end;

{ Si la actualización pedida desde Vitrina no termina, se vuelve a abrir la que había: ella avisa de que no se ha instalado. }
procedure DeinitializeSetup;
var
  Codigo: Integer;
begin
  if Terminado or not Reabrir or (Programa = '') or not FileExists(Programa) then Exit;
  Log('No ha terminado: se vuelve a abrir la versión anterior');
  Exec(Programa, '', '', SW_SHOWNORMAL, ewNoWait, Codigo);
end;

procedure InstalarWebView2;
var
  Codigo: Integer;
begin
  WizardForm.StatusLabel.Caption := CustomMessage('InstalandoWebView');
  WizardForm.FilenameLabel.Caption := CustomMessage('ParaQueWebView');
  ExtractTemporaryFile('MicrosoftEdgeWebview2Setup.exe');
  Exec(ExpandConstant('{tmp}\MicrosoftEdgeWebview2Setup.exe'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
  Log('WebView2: código ' + IntToStr(Codigo));
  if not HayWebView2 then
    SuppressibleMsgBox(CustomMessage('FalloWebView'), mbError, MB_OK, IDOK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Falta: Boolean;
begin
  if CurStep = ssDone then Terminado := True;
  if CurStep <> ssPostInstall then Exit;
  Falta := not HayWebView2;
#ifdef Prueba
  Falta := Falta or (ExpandConstant('{param:SINWEBVIEW|0}') = '1');
#endif
  Log('WebView2 ' + Format('falta=%d', [Ord(Falta)]));
  if Falta then InstalarWebView2;
end;

{ ---------- desinstalar ---------- }

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Inicio, Datos: String;
  Borrar: Boolean;
begin
  if CurUninstallStep = usUninstall then begin
    CerrarVitrina;
    { El inicio con Windows lo activa la propia Vitrina; se quita solo si apunta a esta instalación. }
    if RegQueryStringValue(HKCU, ClaveInicio, 'Vitrina', Inicio) and
       (Pos(Lowercase(ExpandConstant('"{app}\Vitrina.exe"')), Lowercase(Inicio)) = 1) then
      RegDeleteValue(HKCU, ClaveInicio, 'Vitrina');
  end;
  if CurUninstallStep = usPostUninstall then begin
    Datos := CarpetaDatos;
    if not DirExists(Datos) then Exit;
    { En una desinstalación silenciosa los datos se conservan, salvo que se pida con /BORRARDATOS=1. }
    if UninstallSilent then
      Borrar := ExpandConstant('{param:BORRARDATOS|0}') = '1'
    else
      Borrar := MsgBox(CustomMessage('BorrarDatos'),
        mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
    if Borrar then DelTree(Datos, True, True, True);
  end;
end;
