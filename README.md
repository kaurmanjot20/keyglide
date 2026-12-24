# KeyGlide

Hold one key and your laptop touchpad turns into a small control pad for volume, brightness and
shortcuts. Let go and it's a normal touchpad again.

## What you get

- Slide along the left or right edge for brightness and volume. You see the usual Windows popups.
- Three buttons across the top that change with the app in front: tabs in a browser, undo and save in
  Office, play and skip for music. You can change any of them.
- Previous, play/pause and next along the bottom, even while you're in another app.
- Draw a shape or a letter to open an app or a link, or to press a shortcut.

The hold key is Right Ctrl unless you pick another. If your PC has no precision touchpad, the pad
appears on screen and you use it with the mouse (no drawing there).

## Requirements

64-bit Windows 11, or Windows 10 version 1903 or later. So far I've only run it on one Windows 11 laptop,
so reports from other machines are very welcome.

## Privacy

There's no account, no telemetry and no network code. Keystrokes and typed text are never logged.
Your settings stay in `%APPDATA%\KeyGlide`.

## Things to know

- The installer isn't code signed, so Windows may show "Windows protected your PC". Choose More info,
  then Run anyway. Some antivirus tools are wary of apps that watch for a held key.
- KeyGlide doesn't run as administrator, so it can't work while an administrator window is in front.

## Build it yourself

You need the .NET 10 SDK. Building the installer also needs NSIS.

    dotnet test KeyGlide.slnx
    dotnet run --project src\KeyGlide.App
    powershell -ExecutionPolicy Bypass -File build-installer.ps1

The installer ends up in `dist\`. It installs for the current user only.

If you try it, [TESTING.md](TESTING.md) lists what to check.

## Licence

KeyGlide is under the [GNU GPL version 3](LICENSE). You can use, change and share it. If you share a
changed version, you have to share its source under the same licence.

The installer also ships Microsoft's .NET runtime. [LICENSE-EXCEPTION.txt](LICENSE-EXCEPTION.txt) allows
that combination, and the runtime's notices are in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
