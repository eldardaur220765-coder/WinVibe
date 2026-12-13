# WinVibe

WinVibe is a Windows 11 desktop customization app built with C# and WPF.

## First version

- Dark glass-inspired control panel.
- Desktop snowfall overlay.
- Snow accumulation along the top edge of the Windows taskbar.
- Optional animated yellow bulldozer that clears the accumulated snow in a repeating cycle.
- Saved local settings.
- Click-through overlay, designed not to intercept clicks on desktop icons, windows, or the taskbar.

The first version focuses on the snow effect. System-wide window transparency and cursor packs are planned for later versions.

## Build

Open the project file under src/WinVibe in Visual Studio 2022 or run:

    dotnet publish src/WinVibe/WinVibe.csproj -c Release -r win-x64 --self-contained true

The GitHub Actions workflow builds a single-file Windows x64 executable and calculates its SHA-256 checksum. Download both files from the workflow run's Artifacts section.

## Requirements

- Windows 11
- .NET 8 SDK only when building locally; the published app is self-contained

## Notes

The first overlay implementation targets the primary monitor and the standard bottom Windows 11 taskbar.