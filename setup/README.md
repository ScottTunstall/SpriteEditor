# SpriteEditor Windows setup

SpriteEditor and this packaging workflow are **Windows-only**. The installer targets x64 Windows and requires .NET 10 Desktop Runtime on the target machine.

## Build the installer

Install the .NET 10 SDK and Inno Setup 6.3 or later, then run this from Windows PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\setup\Build-Setup.ps1
```

If ISCC is not in a standard Inno Setup location, provide its path:

```powershell
powershell -ExecutionPolicy Bypass -File .\setup\Build-Setup.ps1 -IsccPath "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
```

`Build-Setup.ps1` always runs `dotnet build SpriteEditor.sln --configuration Release --no-restore`; it cannot be switched to Debug. The installer is written to `setup/Output/SpriteEditorSetup.exe`.

## Installation behaviour

- The **Select Destination Location** page is always shown, so the user can choose the install folder.
- The optional **Install .NET 10 Desktop Runtime (x64)** task is unchecked by default. When selected, Setup downloads the runtime and installs it silently.
- If that task is not selected, Setup does not download the runtime. Install .NET 10 Desktop Runtime separately before running SpriteEditor.
