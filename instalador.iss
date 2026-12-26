; Instalador de la aplicación. Lo compila publicar.ps1, que indica la versión y la carpeta con los archivos.
; También es el que descarga y ejecuta la propia aplicación para actualizarse: ver Model\Actualizador.cs.

#ifndef Version
  #error Use publicar.ps1
#endif

[Setup]
; No cambiar nunca: es lo que relaciona una versión con la que ya está instalada.
AppId={{8C0C1E0B-6E5B-4C39-9F0B-2C6C0B7D51A4}
AppName=Contador de horas
AppVersion={#Version}
AppVerName=Contador de horas {#Version}
VersionInfoVersion={#Version}
UninstallDisplayName=Contador de horas
UninstallDisplayIcon={app}\ContadorAsesoria.exe
SetupIconFile=ContadorAsesoria\Images\icon4.ico
WizardStyle=modern
OutputDir=publicado
OutputBaseFilename=ContadorAsesoria-Instalador
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

; Para cada usuario y sin permisos de administrador: la configuración y los datos se guardan junto al programa.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ContadorAsesoria
DisableProgramGroupPage=yes

; Quien ya usaba el programa elige su carpeta de siempre: se instala encima, sin añadir una subcarpeta ni preguntar.
AppendDefaultDirName=no
DirExistsWarning=no

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
SelectDirLabel3=Si ya usaba el programa, elija la carpeta donde lo tiene: se conservan su configuración y sus gestiones. Si es la primera vez, deje la que aparece.

[Tasks]
Name: "escritorio"; Description: "{cm:CreateDesktopIcon}"

[Files]
; La configuración y los datos del usuario no se instalan nunca, así que tampoco se sustituyen ni se desinstalan.
Source: "{#Carpeta}\*"; DestDir: "{app}"; Excludes: "appsettings.json,\datos"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Contador de horas"; Filename: "{app}\ContadorAsesoria.exe"
Name: "{autodesktop}\Contador de horas"; Filename: "{app}\ContadorAsesoria.exe"; Tasks: escritorio

[Run]
; Al instalar se pregunta; al actualizar (en silencio) se vuelve a abrir siempre.
Filename: "{app}\ContadorAsesoria.exe"; Description: "{cm:LaunchProgram,Contador de horas}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\ContadorAsesoria.exe"; Flags: nowait; Check: WizardSilent
