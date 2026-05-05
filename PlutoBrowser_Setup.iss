; ============================================================
;  Pluto Browser - Inno Setup Installer Script
;  Version: 0.1 Beta
; ============================================================

#define AppName "Pluto Browser"
#define AppVersion "0.1 Beta"
#define AppVersionNum "0.1.0.0"
#define AppPublisher "Pluto Browser"
#define AppExeName "PlutoBrowser.exe"
#define AppDescription "A fast, clean browser with built-in ad blocking"

[Setup]
AppId={{A3F8B2C1-4D5E-4F6A-8B9C-0D1E2F3A4B5C}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppCopyright=Copyright 2026 Pluto Browser

DefaultDirName={autopf}\Pluto Browser
DefaultGroupName=Pluto Browser
DisableProgramGroupPage=yes

OutputDir=installer_output
OutputBaseFilename=PlutoBrowser_Setup_0.1_Beta
SetupIconFile=pluto.ico
UninstallDisplayIcon={app}\PlutoBrowser.exe
UninstallDisplayName=Pluto Browser

WizardStyle=modern
WizardSizePercent=120

Compression=lzma2/ultra64
SolidCompression=yes

PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog

AllowNoIcons=yes
ShowLanguageDialog=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

VersionInfoVersion={#AppVersionNum}
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppDescription}
VersionInfoProductName={#AppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"
Name: "startmenuicon"; Description: "Create a &Start Menu shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "publish\PlutoBrowser.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "pluto.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Pluto Browser"; Filename: "{app}\PlutoBrowser.exe"; IconFilename: "{app}\pluto.ico"; Comment: "Open Pluto Browser"
Name: "{group}\Uninstall Pluto Browser"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Pluto Browser"; Filename: "{app}\PlutoBrowser.exe"; IconFilename: "{app}\pluto.ico"; Comment: "Open Pluto Browser"; Tasks: desktopicon

[Run]
Filename: "{app}\PlutoBrowser.exe"; Description: "Launch Pluto Browser"; Flags: nowait postinstall skipifsilent

[Registry]
Root: HKLM; Subkey: "Software\Clients\StartMenuInternet\PlutoBrowser"; ValueType: string; ValueName: ""; ValueData: "Pluto Browser"; Flags: uninsdeletekey
Root: HKLM; Subkey: "Software\Clients\StartMenuInternet\PlutoBrowser\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Pluto Browser"
Root: HKLM; Subkey: "Software\Clients\StartMenuInternet\PlutoBrowser\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "A fast, clean browser with built-in ad blocking"
Root: HKLM; Subkey: "Software\Clients\StartMenuInternet\PlutoBrowser\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\PlutoBrowser.exe"""

[Code]
procedure InitializeWizard();
begin
  WizardForm.WelcomeLabel2.Caption :=
    'This will install Pluto Browser 0.1 Beta on your computer.' + #13#10 + #13#10 +
    'Features:' + #13#10 +
    '  - Built-in ad blocking (uBlock Origin)' + #13#10 +
    '  - Material 3 dark/light design' + #13#10 +
    '  - Chrome extension support' + #13#10 +
    '  - No telemetry or data collection' + #13#10 + #13#10 +
    'Click Next to continue.';
end;
