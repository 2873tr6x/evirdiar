#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

[Setup]
AppId=evirdiar
AppName=evirdiar
AppVersion={#AppVersion}
DefaultDirName={autopf}\evirdiar
DefaultGroupName=evirdiar
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
PrivilegesRequired=admin
OutputDir=..\artifacts\installer
OutputBaseFilename=evirdiar-{#AppVersion}-windows-x64
Compression=lzma2
CloseApplications=yes

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artifacts\winfsp.msi"; Flags: dontcopy

[Icons]
Name: "{group}\evirdiar"; Filename: "{app}\evirdiar.exe"

[Run]
Filename: "{app}\evirdiar.exe"; Description: "Launch evirdiar"; Flags: postinstall nowait skipifsilent runasoriginaluser

[Code]
var
  DriverRestart: Boolean;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  DriverPath: String;
  ExitCode: Integer;
begin
  Result := '';
  if (RegQueryStringValue(HKLM32, 'SOFTWARE\WinFsp', 'InstallDir', DriverPath) or
      RegQueryStringValue(HKLM64, 'SOFTWARE\WinFsp', 'InstallDir', DriverPath)) and
      FileExists(AddBackslash(DriverPath) + 'bin\winfsp-x64.dll') then
    exit;

  ExtractTemporaryFile('winfsp.msi');
  if not Exec(ExpandConstant('{sys}\msiexec.exe'),
    '/i "' + ExpandConstant('{tmp}\winfsp.msi') + '" /qn /norestart',
    '', SW_HIDE, ewWaitUntilTerminated, ExitCode) then
    Result := 'Could not launch the WinFsp installer.'
  else if ExitCode = 3010 then
    DriverRestart := True
  else if ExitCode <> 0 then
    Result := 'WinFsp installation failed (exit code ' + IntToStr(ExitCode) + ').';
end;

function NeedRestart(): Boolean;
begin
  Result := DriverRestart;
end;
