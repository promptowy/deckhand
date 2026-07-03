; DECKHAND - installer (Inno Setup 6)
#define AppVer "1.0.0"

[Setup]
AppId={{4E7D2C90-1A55-4B7E-9C03-8F2D6A114ED2}
AppName=DECKHAND
AppVersion={#AppVer}
AppVerName=DECKHAND {#AppVer}
AppPublisher=DECKHAND
AppPublisherURL=https://promptowy.com/deckhand/
AppSupportURL=https://promptowy.com/deckhand/
DefaultDirName={autopf}\DECKHAND
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=dist
OutputBaseFilename=DECKHAND-Setup
SetupIconFile=deckhand.ico
UninstallDisplayIcon={app}\DECKHAND.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=no

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "bin\Release\net48\DECKHAND.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\DECKHAND"; Filename: "{app}\DECKHAND.exe"
Name: "{autodesktop}\DECKHAND"; Filename: "{app}\DECKHAND.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DECKHAND.exe"; Description: "Launch DECKHAND"; Flags: nowait postinstall skipifsilent shellexec
