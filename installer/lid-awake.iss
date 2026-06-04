; Inno Setup script for lid-awake.
; Compiled in CI by ISCC with /D defines (see .github/workflows/release.yml).
; Local manual build (from repo root, after `dotnet publish ... -o publish`):
;   "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\lid-awake.iss

#define MyAppName "lid-awake"
#define MyAppPublisher "Stanislas Laurent"
#define MyAppURL "https://github.com/stanlrt/lid-awake"
#define MyAppExeName "lid-awake.exe"

; These are normally passed by CI via /D. Defaults let a bare local compile work.
#ifndef MyAppVersion
#define MyAppVersion "0.0.0-dev"
#endif
#ifndef SourceExe
#define SourceExe "..\publish\lid-awake.exe"
#endif
#ifndef OutputDir
#define OutputDir "..\publish"
#endif
#ifndef OutputBaseName
#define OutputBaseName "lid-awake-setup"
#endif

[Setup]
; Stable AppId — never change it, or upgrades/uninstall break.
AppId={{A7F3C2E9-5B41-4D8A-9E26-1C3F7A9B2D5E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
; Per-user install, no admin prompt (matches the app's asInvoker manifest).
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=yes
OutputDir={#OutputDir}
OutputBaseFilename={#OutputBaseName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Ask Setup/Uninstall to close a running instance first (same mutex Program.cs uses).
AppMutex=Local\lid-awake-singleton
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Tasks]
Name: "startupicon"; Description: "Start {#MyAppName} automatically when I log in"; GroupDescription: "Startup:"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Start Menu shortcut — makes it findable in Windows Search.
Name: "{userprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Registry]
; Run-at-login. Same HKCU Run value name ("lid-awake") the app toggles itself,
; so the tray menu's "Run at login" check stays consistent with this choice.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
    ValueType: string; ValueName: "lid-awake"; \
    ValueData: """{app}\{#MyAppExeName}"""; \
    Flags: uninsdeletevalue; Tasks: startupicon

[Run]
; "Launch now" checkbox on the final page.
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; \
    Flags: nowait postinstall skipifsilent
