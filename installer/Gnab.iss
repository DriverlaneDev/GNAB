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
; A running GNAB is closed explicitly in [Code] (PrepareToInstall / InitializeUninstall) rather than
; via AppMutex + CloseApplications. GNAB is a tray app with no ordinary window, so the Restart Manager
; can't close it gracefully; and a set AppMutex makes a silent install/uninstall abort outright when
; the app is running. Terminating it directly is the only reliable way to let both proceed.
CloseApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Tasks]
Name: "startupicon"; Description: "Start GNAB automatically when I sign in to Windows"
Name: "desktopicon"; Description: "Create a &desktop shortcut"; Flags: unchecked

[Files]
Source: "..\Gnab\bin\InstallerStage\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\GNAB"; Filename: "{app}\Gnab.exe"
Name: "{autodesktop}\GNAB"; Filename: "{app}\Gnab.exe"; Tasks: desktopicon

[Registry]
; Always clear any pre-existing startup pointer first — this removes a stale entry left behind by an
; old portable copy (GNAB uses one Run value named "Gnab" for both portable and installed).
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Gnab"; Flags: deletevalue
; Then, if the user kept the startup option, point it at this install. Written in the same quoted form
; the app's own "Start with Windows" setting uses, so the two stay consistent.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Gnab"; ValueData: """{app}\Gnab.exe"""; Tasks: startupicon

[Run]
Filename: "{app}\Gnab.exe"; Description: "Launch GNAB now"; Flags: nowait postinstall skipifsilent

[Code]
procedure CloseRunningGnab;
var
  ResultCode: Integer;
begin
  { Force-close any running GNAB so files can be replaced (install/upgrade) or removed (uninstall).
    taskkill returns nonzero when no instance is running, which is fine to ignore. A short pause lets
    Windows release the file handles before the install/uninstall touches them. }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM Gnab.exe /F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Sleep(500);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseRunningGnab;
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  CloseRunningGnab;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  { Remove the startup pointer on uninstall no matter how it was set (installer task or the app's own
    setting), so uninstalling never leaves an entry pointing at a deleted exe. }
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Gnab');
end;
