# VALOSWITCH — Resolution & Display Manager

Windows WPF application for monitor resolution profiles and VALORANT workflow automation. It targets Windows 10/11 and .NET 8.

## Features

- Enumerates the primary display's supported modes with `EnumDisplaySettings`.
- Stores custom profiles locally in `%LOCALAPPDATA%\VALOSWITCH\settings.json`.
- Checks modes with `ChangeDisplaySettingsEx(..., CDS_TEST)` before applying them. A manual change has a 15 second confirmation window and returns to the previous mode automatically if it is not confirmed.
- Writes a local recovery marker before a display change and attempts to restore it at the next launch after an abnormal termination.
- Watches only the `VALORANT` / `VALORANT-Win64-Shipping` processes; Riot Client alone does not trigger a mode change.
- Supports global hotkeys through Windows `RegisterHotKey`, with conflict reporting.
- Provides a Windows per-user startup entry and a system tray menu.
- Uses a custom translucent purple/blue glass theme, slow page/card transitions, animated neon switches, and the bundled Jett artwork on the home page.
- Lets you turn off decorative page, card, and background animations in **Settings**; the preference is saved locally.
- Does not require administrator privileges, inject into the game, change monitor device state, or send user data over the network.

### AMD Scaling status

The AMD page currently reports the state as unknown. AMD's official ADLX SDK exposes `IADLXDisplayGPUScaling` and `IADLXDisplayScalingMode`, but its documentation requires building the official C# binding. This application does not include that separately built native binding, so it avoids guessed registry reads and fabricated values. AMD's published references are linked in the About page.

## Build

Install the .NET 8 SDK and run in PowerShell:

```powershell
.\build.ps1
```

The self-contained, single-file x64 executable is written to `publish\VALOSWITCH.exe`.

Or run the project from source:

```powershell
dotnet run --project .\ValoSwitch.csproj
```

## Use

1. Launch `publish\VALOSWITCH.exe`.
2. The initial profiles are created only from modes enumerated for the primary display. If a common VALORANT aspect ratio is not returned by Windows for that monitor/driver, it is not offered as a supported mode.
3. Use **Apply** to test a profile. Choose **Keep mode** within 15 seconds or VALOSWITCH restores the mode that was active before the change.
4. `F1` applies the configured game profile; `F2` restores the saved source mode. Assignments can be changed in **Hotkeys**.
5. To enable automatic switching, open **Startup** and enable detection. The source mode is restored when the VALORANT process exits.

Settings, recovery state and error log are stored locally under `%LOCALAPPDATA%\VALOSWITCH`. The application minimizes to the tray by default; use the tray menu's **Exit** item to close it.

## Project layout

- `Models` — profiles, modes and persisted settings.
- `Services` — Win32 display modes, recovery, startup, tray, hotkeys and process tracking.
- `ViewModels` — page state and commands.
- `Views` — custom WPF pages and confirmation/editor dialogs.
- `Themes` — dark purple/blue theme resources.
- `Assets` — app icon and art cropped from the user-supplied approved VALOSWITCH mockup; the PNG artwork is embedded in the executable.

## Limitations

- The provided reference's lower explanatory panel is a mockup annotation. VALOSWITCH does not instruct users to disable a monitor, and it never changes device state.
- The real monitor and game behavior depends on the display driver and the active Windows session. Automatic switching was not exercised with a running VALORANT installation in this build environment.
- Resolution changes are not applied as part of this verification run. The unsupported-mode check rejects an impossible mode before calling the Windows change API.

## Tested here

- Release build: .NET SDK 8.0.428, zero warnings and zero errors.
- The current environment has no VALORANT process and no AMD ADLX C# binding. Automatic game switching and AMD state retrieval cannot be exercised here.
- A resolution change should be tested on a disposable or recoverable monitor setup; the current test environment's hardware modes are not changed during build verification.
