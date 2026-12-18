; Instalador del Sistema de Venta (Inno Setup 6).
;
; Compilar (después de compilar el programa en Release):
;   ISCC.exe installer\SistemaDeVenta.iss
; Otra carpeta de origen o de salida:
;   ISCC.exe /DSourceDir="C:\ruta\al\Release" /O"C:\salida" installer\SistemaDeVenta.iss
;
; La versión sale sola del .exe (AssemblyVersion). El instalador queda como
; SistemaDeVenta-Setup-x.y.z.exe, que es el nombre que busca la actualización automática.
;
; Lo que NO toca: la base de datos (está en MySQL/MariaDB) ni config.ini (en %APPDATA%\SistemaVentaPcPlanet).
; Desinstalar el programa no borra ventas ni ajustes.

#define AppName "Sistema de Venta"
#define AppCopyright "Copyright (c) 2026 Augusto Melara. Licencia MIT."
#define AppExe "Proyecto Sistema de Venta.exe"

#ifndef SourceDir
  #define SourceDir "..\Proyecto Sistema de Venta\bin\Release"
#endif

#ifndef AppVersion
  #define VerMajor
  #define VerMinor
  #define VerRev
  #define VerBuild
  #expr GetVersionComponents(AddBackslash(SourceDir) + AppExe, VerMajor, VerMinor, VerRev, VerBuild)
  #define AppVersion Str(VerMajor) + "." + Str(VerMinor) + "." + Str(VerRev)
#endif

[Setup]
; No cambiar AppId: con él Windows reconoce que es el mismo programa al actualizar.
AppId={{90FE00F3-1232-49DE-93F5-4B6501A3837F}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=PcPlanet
AppPublisherURL=https://github.com/AugustoMelara-Dev/sistema-venta-pos
AppSupportURL=https://github.com/AugustoMelara-Dev/sistema-venta-pos/issues
AppUpdatesURL=https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases
AppCopyright={#AppCopyright}
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoProductVersion={#AppVersion}
VersionInfoDescription=Instalador de {#AppName}
VersionInfoCopyright={#AppCopyright}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
AllowNoIcons=yes
; Se puede instalar sin ser administrador (en la carpeta del usuario) o para todos (Archivos de programa).
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE
; Política de privacidad (qué se conecta a internet), antes de instalar.
InfoBeforeFile=..\docs\privacidad.txt
SetupIconFile=..\Proyecto Sistema de Venta\icono.ico
; El mismo logo del programa y del sitio (se dibuja con imagenes\generar.py), en cada escala de Windows.
WizardImageFile=imagenes\asistente-100.bmp,imagenes\asistente-125.bmp,imagenes\asistente-150.bmp,imagenes\asistente-175.bmp,imagenes\asistente-200.bmp,imagenes\asistente-225.bmp,imagenes\asistente-250.bmp
WizardSmallImageFile=imagenes\asistente-chico-100.bmp,imagenes\asistente-chico-125.bmp,imagenes\asistente-chico-150.bmp,imagenes\asistente-chico-175.bmp,imagenes\asistente-chico-200.bmp,imagenes\asistente-chico-225.bmp,imagenes\asistente-chico-250.bmp
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
OutputDir=Output
OutputBaseFilename=SistemaDeVenta-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Si el programa está abierto, se cierra antes de reemplazar los archivos (y se vuelve a abrir al final).
CloseApplications=yes
RestartApplications=no
; Firma de código: release.yml compila con /DFirmar y define la herramienta "firma" (signtool)
; cuando el repositorio tiene el certificado; así se firman el instalador y el desinstalador.
; Sin /DFirmar el instalador sale sin firmar.
#ifdef Firmar
SignTool=firma
#endif

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"
; Ver docs/privacidad.txt: al abrir, el programa pregunta a GitHub cuál es la última versión.
Name: "actualizaciones"; Description: "Buscar versiones nuevas al abrir el programa (pregunta a GitHub cuál es la última versión; no manda datos de la tienda)"; GroupDescription: "Actualizaciones:"

[INI]
Filename: "{app}\instalacion.ini"; Section: "Actualizaciones"; Key: "buscar"; String: "1"; Tasks: actualizaciones; Flags: uninsdeletesection
Filename: "{app}\instalacion.ini"; Section: "Actualizaciones"; Key: "buscar"; String: "0"; Tasks: not actualizaciones; Flags: uninsdeletesection

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\{#AppExe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[InstallDelete]
; Conexión anterior a MySQL (hasta la 1.3.0); desde la 1.4.0 se usa MySqlConnector.
Type: files; Name: "{app}\MySql.Data.dll"

[UninstallDelete]
; Lo que escribe [INI] (borrar la sección deja el archivo vacío).
Type: files; Name: "{app}\instalacion.ini"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Desinstalar {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: escritorio

[Run]
; Sin skipifsilent: después de una actualización silenciosa el programa vuelve a abrirse solo.
; /ABRIR=0 lo deja cerrado (para instalar desde un guion o para probar el instalador).
Filename: "{app}\{#AppExe}"; Description: "Abrir {#AppName}"; Flags: nowait postinstall; Check: DebeAbrir

[Code]
// El programa necesita .NET Framework 4.8.1 (viene con Windows 11 y con las
// actualizaciones de Windows 10). Release >= 533320 es la 4.8.1.
function TieneNet481(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= 533320);
end;

function DebeAbrir(): Boolean;
begin
  Result := ExpandConstant('{param:ABRIR|1}') <> '0';
end;

function InitializeSetup(): Boolean;
begin
  Result := TieneNet481();
  if not Result then
    SuppressibleMsgBox('Este programa necesita Microsoft .NET Framework 4.8.1.' + #13#10 + #13#10 +
                       'Instálelo desde Windows Update o desde la página de Microsoft y vuelva a correr este instalador.',
                       mbCriticalError, MB_OK, IDOK);
end;
