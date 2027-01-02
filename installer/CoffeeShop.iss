; Inno Setup script for the Windows installer: Coffee-Shop-Setup.exe
; Build the player first (Unity: Coffee Shop > Build Windows Player), then compile this with Inno Setup:
;   "ISCC.exe" installer\CoffeeShop.iss
; The installer is written to Builds\Installer.

#define AppName "Coffee Shop Business Simulator"
#define AppVersion "0.2.0"
#define AppExe "CoffeeShop.exe"

[Setup]
AppId={{B4D17E9A-3C52-4F86-9E0B-71A6C8D2F534}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Web Art Work
AppPublisherURL=https://coffee-shop.webart.work
DefaultDirName={autopf}\Coffee Shop Business Simulator
DefaultGroupName=Coffee Shop Business Simulator
DisableProgramGroupPage=yes
OutputDir=..\Builds\Installer
OutputBaseFilename=Coffee-Shop-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern

[Files]
Source: "..\Builds\Windows\CoffeeShop\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Run]
; No skipifsilent: when the game updates itself the installer runs silently and must start the game again.
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName}"; Flags: nowait postinstall
