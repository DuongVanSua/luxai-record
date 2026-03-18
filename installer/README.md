# LuxAI Record Installer

## Build flow

1. Publish installer assets:
   `powershell -ExecutionPolicy Bypass -File .\installer\build-installer-assets.ps1`

2. Compile the Inno Setup package:
   - Open `installer\LuxAI.Record.iss` in Inno Setup Compiler and click `Build > Compile`, or
   - Run:
     `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\LuxAI.Record.iss`

3. The installer output is generated in `installer\output`.

## What gets packaged

- `src\LuxAIRecordDesktop` contains the self-contained WPF desktop app source.
- `src\LuxAIRecordVoiceService` contains the voice backend source, packaged into `{app}\Python`.
- Default user settings that point `PythonWorkingDir` to `{app}\Python`.

## Install result

- App installs by default into `%ProgramFiles%\LuxAI Record`.
- Startup shortcuts and uninstall entry use the product name `LuxAI Record`.
- Uninstall also removes both legacy `LuxAI` and current `LuxAI Record` startup registry values.


