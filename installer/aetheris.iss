; Inno Setup script cho Aetheris — tạo Setup.exe có shortcut + uninstall.
; Chạy: winget install JRSoftware.InnoSetup (1 lần), sau đó:
;   powershell -ExecutionPolicy Bypass -File scripts/package.ps1
;   "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer\aetheris.iss
#define MyAppName "Aetheris"
#define MyAppVersion GetEnv("AETHERIS_VERSION")
#define MyAppPublisher "Aetheris"
#define MyAppExeName "PersonalWorkspace.Desktop.exe"

[Setup]
AppId={{D3A7C1E4-5B2F-4E8A-9C1D-77F2B4A0E901}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Aetheris
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\release
OutputBaseFilename=Aetheris-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile=..\ui-refine\src\assets\Aetheris.ico
LicenseFile=..\LICENSE.txt

[Languages]
Name: "vietnamese"; MessagesFile: "Vietnamese.isl"

[Tasks]
Name: "desktopicon"; Description: "Tạo biểu tượng ngoài Desktop"; GroupDescription: "Tùy chọn:"; Flags: checkedonce

[Files]
; Yêu cầu đã chạy scripts/package.ps1 trước để có thư mục này
Source: "..\release\Aetheris-{#MyAppVersion}-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Chạy {#MyAppName}"; Flags: nowait postinstall skipifsilent
