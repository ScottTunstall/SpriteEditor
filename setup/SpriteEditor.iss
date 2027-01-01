; SpriteEditor Windows installer
; Build-Setup.ps1 always builds SpriteEditor.sln in Release before running ISCC.

[Setup]
AppId={{7E4D0E4A-6D3B-4E0A-9D4A-6E4A2A0F3E71}}
AppName=SpriteEditor
AppVersion=1.0.0
AppPublisher=SpriteEditor
DefaultDirName={autopf}\SpriteEditor
DefaultGroupName=SpriteEditor
DisableDirPage=no
DisableProgramGroupPage=no
UsePreviousAppDir=no
SourceDir=..
OutputDir=setup/Output
OutputBaseFilename=SpriteEditorSetup
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "dotnet10"; Description: "Install .NET 10 Desktop Runtime (x64)"; GroupDescription: "Optional prerequisites:"; Flags: unchecked
Name: "desktopicon"; Description: "Create a desktop icon"; GroupDescription: "Additional icons:"; Flags: unchecked

[Files]
; Package Release output only. The build script creates this directory first.
Source: "src\SpriteEditor\bin\Release\net10.0-windows\*"; DestDir: "{app}"; Flags: ignoreversion

; This file is downloaded only when the optional .NET task is selected.
; ExternalSize is a progress hint and can be updated when the runtime URL changes.
Source: "https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/10.0.0/windowsdesktop-runtime-10.0.0-win-x64.exe"; DestName: "dotnet-desktop-runtime-10.0.0-win-x64.exe"; DestDir: "{tmp}"; ExternalSize: 60_222_728; Flags: external download ignoreversion; Tasks: dotnet10

[Icons]
Name: "{group}\SpriteEditor"; Filename: "{app}\SpriteEditor.exe"
Name: "{autodesktop}\SpriteEditor"; Filename: "{app}\SpriteEditor.exe"; Tasks: "desktopicon"

[Run]
; Install the downloaded Desktop Runtime silently when requested.
Filename: "{tmp}\dotnet-desktop-runtime-10.0.0-win-x64.exe"; Parameters: "/install /quiet /norestart"; Flags: runhidden waituntilterminated; Tasks: dotnet10
