# lid-awake

A tiny Windows 11 tray app that controls whether your laptop sleeps when the lid is closed.

No window, no installer — just a tray icon. It flips the active Windows power scheme's
**lid-close action** (via `powrprof.dll`), separately for plugged-in (AC) and on-battery (DC).

## Usage

- **Left-click** the tray icon: toggle the lid-close action for your **current power source**
  between *Stay awake* and *Sleep* (the icon updates instantly).
- **Right-click**: set plugged-in / on-battery behavior independently (Stay awake / Sleep /
  Hibernate), toggle **Run at login**, or exit.

The icon encodes two things: **color** = lid state (green = stays awake, red = sleeps),
**shape** = power source (triangle = plugged in, circle = on battery). Drop your own
`awake-ac.ico` / `awake-dc.ico` / `sleep-ac.ico` / `sleep-dc.ico` into a `Resources\` folder
next to the exe to replace the built-in placeholders.

## Install

Download the latest `.zip` from [Releases](../../releases), extract `lid-awake.exe`, and run it.
Self-contained (no .NET install needed), runs without administrator rights. Enable **Run at login**
from the right-click menu to start it with Windows.

## Build from source

Requires the .NET 10 SDK on Windows.

```sh
dotnet run --project src/lid-awake          # run it
dotnet test                                 # run unit tests
dotnet publish src/lid-awake -c Release     # single-file exe in bin/Release/.../publish/
```

## Project layout

```
src/lid-awake/        WinForms tray app (.NET 10)
  LidPolicy.cs          powrprof P/Invoke: read/write the lid-close action
  PowerSource.cs        detect AC vs battery
  TogglePolicy.cs       pure toggle decision logic (unit-tested)
  TrayAppContext.cs     tray icon + context menu glue
  Icons.cs              runtime-drawn placeholder icons
  StartupRegistration.cs  HKCU "Run at login" entry
tests/lid-awake.Tests/  xUnit tests for the pure logic
```

## How it works

Lid-close behavior is not a single registry value — it is a per-power-scheme setting
(subgroup `SUB_BUTTONS`, setting `5ca83367-…`, values `0`=stay awake, `1`=sleep,
`2`=hibernate). The app reads/writes it for the active scheme and re-activates the scheme
so the change takes effect immediately. Power-source changes (plug/unplug) refresh the icon.

## License

MIT
