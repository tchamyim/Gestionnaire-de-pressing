[Setup]
AppName=Fresh & Care — Gestion de Pressing
AppVersion=1.0.0
AppPublisher=Fresh & Care (KEYCE B2)
DefaultDirName={autopf}\FreshCare
DefaultGroupName=Fresh & Care
OutputDir=..\dist
OutputBaseFilename=Install_FreshCare_Setup
SetupIconFile=..\src\FreshCare.App\Assets\FreshCare.ico
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis :"

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Fresh & Care"; Filename: "{app}\FreshCare.App.exe"
Name: "{autodesktop}\Fresh & Care"; Filename: "{app}\FreshCare.App.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\FreshCare.App.exe"; Description: "Lancer Fresh & Care maintenant"; Flags: nowait postinstall skipifsilent