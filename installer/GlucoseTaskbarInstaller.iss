; Glucose Taskbar installer (Inno Setup 6).
; Build with installer\build.ps1, which publishes the app and passes the version from GlucoseTaskbar.csproj.

#define MyAppName "Glucose Taskbar"
#define MyAppPublisher "GlucoseTaskbar"
#define MyAppURL "https://github.com/RafaelBomfim128/GlucoseTaskbar"
#define MyAppExeName "GlucoseTaskbar.exe"
#define InstallerResourcesDir "..\Resources"

#ifndef SourceDir
  #define SourceDir "..\bin\publish"
#endif

; Compiling from the Inno Setup IDE: take the version from the published exe
#ifndef MyAppVersion
  #define VerMajor
  #define VerMinor
  #define VerRev
  #define VerBuild
  #expr GetVersionComponents(SourceDir + "\" + MyAppExeName, VerMajor, VerMinor, VerRev, VerBuild)
  #define MyAppVersion Str(VerMajor) + "." + Str(VerMinor) + "." + Str(VerRev)
#endif

[Setup]
; NOTE: The value of AppId uniquely identifies this application. Do not use the same AppId value in installers for other applications.
AppId={{7C40F2DC-8810-4458-B50F-B2B346F4F232}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=GlucoseTaskbarInstaller-{#MyAppVersion}
SetupIconFile={#InstallerResourcesDir}\GlucoseTaskbarIcon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; The app is published self-contained for x64 (runs on ARM64 through emulation)
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Closes a running Glucose Taskbar before updating its files
CloseApplications=yes
RestartApplications=yes
; Startup registration is per user on purpose
UsedUserAreasWarning=no
; Optional local signing: iscc /DSignToolName=mysigntool ... (releases are signed by SignPath in CI instead)
#ifdef SignToolName
SignTool={#SignToolName}
SignedUninstaller=yes
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
english.StoreVersionFound=Glucose Taskbar is also installed from the Microsoft Store. To avoid having two copies open, that version will be uninstalled. Your settings are kept.%n%nUninstall the Microsoft Store version?
brazilianportuguese.StoreVersionFound=O Glucose Taskbar também está instalado pela Microsoft Store. Para não ficarem dois programas abertos, aquela versão será desinstalada. Suas configurações são mantidas.%n%nDesinstalar a versão da Microsoft Store?

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startup"; Description: "{cm:AutoStartProgram,{#MyAppName}}"; GroupDescription: "{cm:AutoStartProgramGroupDescription}"

[Files]
Source: "{#InstallerResourcesDir}\GlucoseTaskbarIcon.ico"; DestDir: "{app}"
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; NOTE: Don't use "Flags: ignoreversion" on any shared system files

[InstallDelete]
; Chart libraries shipped up to 1.1.0 and no longer used
Type: files; Name: "{app}\ScottPlot*.dll"
Type: files; Name: "{app}\SkiaSharp*.dll"
Type: files; Name: "{app}\HarfBuzzSharp*.dll"
Type: files; Name: "{app}\OpenTK*.dll"
Type: filesandordirs; Name: "{app}\runtimes"

[Registry]
; Same value the "Start with Windows" setting uses
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"""; Tasks: startup; Flags: uninsdeletevalue

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\GlucoseTaskbarIcon.ico"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\GlucoseTaskbarIcon.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C ""taskkill /im glucosetaskbar.exe /f /t"""; Flags: runhidden; RunOnceId: "StopGlucoseTaskbar"

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7C40F2DC-8810-4458-B50F-B2B346F4F232}_is1';
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunValue = 'Glucose Taskbar';

var
  OldAppDir: String;

{ Up to 1.1.0 the installer ran in 32-bit mode: Program Files (x86) and the 32-bit uninstall key.
  Setup in 64-bit mode doesn't see that install, so it is uninstalled first instead of staying side by side. }
procedure RemoveOld32BitInstall();
var
  Uninstaller: String;
  ResultCode, Waited: Integer;
begin
  if not IsWin64 then
    Exit;
  if not RegQueryStringValue(HKLM32, UninstallKey, 'UninstallString', Uninstaller) then
    Exit;
  RegQueryStringValue(HKLM32, UninstallKey, 'InstallLocation', OldAppDir);
  Uninstaller := RemoveQuotes(Uninstaller);
  if not FileExists(Uninstaller) then
    Exit;
  Log('Removing the previous 32-bit install: ' + Uninstaller);
  if not Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('Could not start the previous uninstaller: ' + SysErrorMessage(ResultCode));
  { The uninstaller may hand over to a copy of itself, so wait until its entry is gone }
  Waited := 0;
  while RegKeyExists(HKLM32, UninstallKey) and (Waited < 20000) do
  begin
    Sleep(250);
    Waited := Waited + 250;
  end;
end;

#ifdef MsixIdentityName
function RunPowerShellAsUser(const Command: String): Integer;
var
  ResultCode: Integer;
begin
  if not ExecAsOriginalUser(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "' + Command + '"',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    ResultCode := -1;
  Result := ResultCode;
end;

{ The Microsoft Store version is installed per user, so it is looked up and removed as the signed-in user,
  not as the administrator running setup. Removing the package deletes its private data folder, so any
  settings Windows kept there are copied to the regular folder first, where the app imports them. }
procedure RemoveStoreVersion();
begin
  if RunPowerShellAsUser('if (Get-AppxPackage -Name ''{#MsixIdentityName}'') { exit 1 } else { exit 0 }') <> 1 then
    Exit;
  if SuppressibleMsgBox(CustomMessage('StoreVersionFound'), mbConfirmation, MB_YESNO, IDYES) <> IDYES then
    Exit;
  Log('Removing the Microsoft Store version');
  RunPowerShellAsUser(
    '$p = Get-AppxPackage -Name ''{#MsixIdentityName}''; ' +
    '$src = Join-Path $env:LOCALAPPDATA (''Packages\'' + $p.PackageFamilyName + ''\LocalCache\Local\GlucoseTaskbar''); ' +
    'if (Test-Path $src) { $dst = Join-Path $env:LOCALAPPDATA ''GlucoseTaskbar''; ' +
    'New-Item -ItemType Directory $dst -Force | Out-Null; Copy-Item (Join-Path $src ''*'') $dst -Recurse -Force }; ' +
    'Remove-AppxPackage -Package $p.PackageFullName');
end;
#endif

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  RemoveOld32BitInstall();
#ifdef MsixIdentityName
  RemoveStoreVersion();
#endif
  Result := '';
end;

{ The old uninstaller leaves the "start with Windows" value pointing at the removed exe.
  When the startup task is selected the [Registry] entry replaces it; otherwise it is removed. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  Value: String;
begin
  if (CurStep <> ssPostInstall) or (OldAppDir = '') or WizardIsTaskSelected('startup') then
    Exit;
  if RegQueryStringValue(HKCU, RunKey, RunValue, Value)
    and (Pos(Lowercase(RemoveBackslash(OldAppDir)), Lowercase(Value)) > 0) then
    RegDeleteValue(HKCU, RunKey, RunValue);
end;
