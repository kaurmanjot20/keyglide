# KeyGlide

Hold a key and the touchpad becomes a control pad: sliders on the edges and three buttons on top,
chosen for the app you are using. Release the key and the touchpad behaves normally again.
PCs without a precision touchpad use the same pad on screen with a mouse.

- Windows 10 (1903 or later) and Windows 11, x64
- No account, no telemetry, no network access. Keystrokes are never logged.
- Apps running as administrator do not receive KeyGlide's keys, and the hold key does not work while
  they are in front. KeyGlide does not run as administrator.

## Build

Needs the .NET 10 SDK; the installer also needs NSIS.

    dotnet test KeyGlide.slnx
    dotnet run --project src\KeyGlide.App
    powershell -ExecutionPolicy Bypass -File build-installer.ps1

The installer is written to `dist\`. It installs for the current user only and keeps settings on uninstall.
Builds are unsigned, so SmartScreen will likely warn.

See `TESTING.md` for the manual tests and `NOTES.md` for decisions and limitations.
