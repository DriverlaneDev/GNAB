; GNAB installer script (Inno Setup 6).
; Per-user install — no administrator rights or UAC prompt required.
; The app version is passed in from build-installer.ps1 via /DAppVersion=x.y.z so the csproj
; stays the single source of truth; this falls back to 0.0.0 if compiled directly.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
; AppId must stay constant across versions so upgrades and uninstall track the same product.
AppId={{7C9E6A14-3B52-4F8D-9A1E-D6B4C8F02E5A}}
AppName=GNAB
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=DriverlaneDev
AppPublisherURL=https://github.com/DriverlaneDev/GNAB
AppSupportURL=https://github.com/DriverlaneDev/GNAB/issues
DefaultDirName={autopf}\GNAB
DisableProgramGroupPage=yes
; Per-user: installs under %LocalAppData%\Programs\GNAB, no elevation.
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=GNAB-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\Gnab\gnab.ico
UninstallDisplayIcon={app}\Gnab.exe
; Show "GNAB" in Add/Remove Programs (the version has its own column) rather than "GNAB version x.y.z".
UninstallDisplayName=GNAB
; GNAB is a single-instance app; let the installer/uninstaller detect and close a running copy.
AppMutex=Gnab.SingleInstance
CloseApplications=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; Flags: unchecked

[Files]
Source: "..\Gnab\bin\InstallerStage\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\GNAB"; Filename: "{app}\Gnab.exe"
Name: "{autodesktop}\GNAB"; Filename: "{app}\Gnab.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Gnab.exe"; Description: "Launch GNAB now"; Flags: nowait postinstall skipifsilent
