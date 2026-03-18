; LuxAI Record Inno Setup script

#define MyAppName      "LuxAI Record"
#define MyAppVersion   "1.0.1"
#define MyAppPublisher "LuxAI Record"
#define MyAppExeName   "LuxAI.Record.exe"
#define PublishDir     "publish"
#define PythonDistDir  "python-dist\LuxAIRecordVoiceService"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=output
OutputBaseFilename=LuxAI-Record-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
WizardImageFile=compiler:WizModernImage.bmp
WizardSmallImageFile=compiler:WizModernSmallImage.bmp
DisableProgramGroupPage=no
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PythonDistDir}\*"; DestDir: "{app}\Python"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: quicklaunchicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "LuxAI Record"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "LuxAI"; Flags: uninsdeletevalue

[Code]
function EscapeJsonPath(const S: string): string;
var
  I: Integer;
  C: Char;
begin
  Result := '';
  for I := 1 to Length(S) do
  begin
    C := S[I];
    if C = '\' then
      Result := Result + '\\'
    else
      Result := Result + C;
  end;
end;

procedure WriteDefaultUserSettings();
var
  SettingsDir, SettingsPath, PythonDir, JSON: string;
begin
  SettingsDir := ExpandConstant('{localappdata}\LuxAI Record');
  SettingsPath := SettingsDir + '\user_settings.json';

  if FileExists(SettingsPath) then
    Exit;

  if not ForceDirectories(SettingsDir) then
    Exit;

  PythonDir := EscapeJsonPath(ExpandConstant('{app}\Python'));

  JSON := '{' + #13#10 +
          '  "AutoStartPython": true,' + #13#10 +
          '  "PythonWorkingDir": "' + PythonDir + '",' + #13#10 +
          '  "RecordingsDir": "",' + #13#10 +
          '  "PythonServiceUrl": "http://127.0.0.1:8765",' + #13#10 +
          '  "SelectedMicrophoneDeviceId": -1,' + #13#10 +
          '  "RunAtWindowsStartup": false,' + #13#10 +
          '  "MinimizeToTrayOnStartup": false' + #13#10 +
          '}';

  SaveStringToFile(SettingsPath, JSON, False);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    WriteDefaultUserSettings();
end;

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Python"
Type: dirifempty; Name: "{app}"

