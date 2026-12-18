#define MyAppName "Music Cat"
#define MyAppVersion "1.7.2"
#define MyAppPublisher "极帧社 FrameLab FY"
#define MyAppExeName "MusicCat.exe"

[Setup]
AppId={{7C1E9A64-3B2D-4E8F-9A51-6D2C8B4F1E30}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\FrameLab\Music Cat
DefaultGroupName=Music Cat
DisableProgramGroupPage=yes
OutputDir=..\release
OutputBaseFilename=MusicCat-Setup-{#MyAppVersion}
SetupIconFile=..\src\MusicCat\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务："; Flags: checkedonce

[Files]
Source: "..\dist\MusicCat.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\Assets\*"; DestDir: "{app}\Assets"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Music Cat"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸载 Music Cat"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Music Cat"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "启动 Music Cat"; Flags: nowait postinstall skipifsilent
