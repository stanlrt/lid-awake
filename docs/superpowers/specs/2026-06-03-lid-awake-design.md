# lid-awake — Design Spec

**Date:** 2026-06-03
**Status:** Approved for planning

## Purpose

A minimal Windows 11 tray application that controls whether the laptop sleeps when the lid is closed. A left-click on the tray icon toggles the lid-close behavior for the current power source; a right-click opens a menu for finer control. The app modifies the active Windows power scheme's "lid close action" setting via direct Win32 (`powrprof.dll`) calls.

This is the lightweight counterpart to the WPF `modern-thinkpad-leds-controller` app: it has no main window and no UI framework beyond WinForms' `NotifyIcon`.

## Background: what is actually being controlled

Lid-close behavior is **not** a plain registry toggle. It is a per-power-scheme power setting:

- Subgroup `SUB_BUTTONS` = `{4f971e89-eebd-4455-a8de-9e59040e7347}`
- Setting "lid close action" = `{5ca83367-6e45-459f-a27b-476b1d01c936}`
- Action values: `0` = Stay awake (Windows labels this "Do nothing"), `1` = Sleep, `2` = Hibernate, `3` = Shut down

Windows stores **separate** values for AC (plugged in) and DC (on battery). A write does not take effect until the scheme is re-activated with `PowerSetActiveScheme`.

User-facing language: action value `0` is always shown as **"Stay awake"**, never "Do nothing".

## Behavior summary

- **Left-click:** toggles the lid-close action for the **current power source** between Stay awake (`0`) and that source's remembered sleep action (Sleep `1` by default, or Hibernate `2` if the user last set it so). Icon updates immediately.
- **Right-click:** context menu with independent control of plugged-in and on-battery actions, a "Run at login" toggle, and Exit.
- **Power source change** (plug/unplug): the displayed icon and menu state refresh, because the active source — and therefore the displayed state — may change.

### Right-click menu layout

```
Plugged in  ►  (•) Stay awake   ( ) Sleep   ( ) Hibernate
On battery  ►  ( ) Stay awake   (•) Sleep   ( ) Hibernate
─────────────
☑ Run at login
   Exit
```

Radio items read live from the active scheme and set the chosen source/action directly (bypassing the toggle, giving full control). The shutdown action (`3`) is intentionally **not** exposed in the menu — too easy to trigger accidental data loss.

## Architecture

Single WinForms application, `.NET 10` (`net10.0-windows`), `OutputType=WinExe` (no console window). No main window — an `ApplicationContext` keeps the process alive with only a tray icon and message loop.

A small `xUnit` test project covers the pure logic.

### Components (one responsibility each)

- **`Program.cs`** — entry point. Single-instance guard via named `Mutex`; if another instance holds it, exit silently. Otherwise create `TrayAppContext` and run the message loop.
- **`TrayAppContext.cs`** (`ApplicationContext`) — owns the `NotifyIcon`, builds the context menu, wires the left-click toggle and subscribes to `SystemEvents.PowerModeChanged`. The only UI-aware component. Glue only — delegates all power logic to `LidPolicy` and `PowerSource`.
- **`LidPolicy.cs`** — `powrprof.dll` P/Invoke wrapper. Pure, no UI. API:
  - `Guid GetActiveScheme()` → `PowerGetActiveScheme`
  - `int Read(PowerSourceKind source)` → `PowerReadACValueIndex` / `PowerReadDCValueIndex`; returns current action value (0–3)
  - `void Write(PowerSourceKind source, int value)` → `PowerWriteACValueIndex` / `PowerWriteDCValueIndex`, then `PowerSetActiveScheme(scheme)` to apply live
- **`PowerSource.cs`** — detects plugged-in vs battery via `GetSystemPowerStatus` (kernel32). Exposes `Current` (`PowerSourceKind.AC | DC`). Pure read wrapper; UI subscribes to `SystemEvents.PowerModeChanged` to know when to re-query.
- **`StartupRegistration.cs`** — read/write the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value for "run at login." No admin required.
- **`Icons.cs`** — produces the four tray icons. Draws runtime placeholder shapes via `System.Drawing` at startup; if matching `.ico` files exist in `Resources\`, loads those instead. Disposes GDI handles (`DestroyIcon` after `Icon.FromHandle`).

Boundaries: `LidPolicy`, `PowerSource`, and `StartupRegistration` are pure Win32/registry wrappers usable and testable without the UI. `TrayAppContext` is the only piece that touches WinForms.

## Power logic & data flow

### Toggle (left-click)

1. `src = PowerSource.Current` (AC or DC)
2. `cur = LidPolicy.Read(src)`
3. New value: if `cur == 0` (Stay awake) → `preferredSleepAction[src]`; else → `0`
4. `LidPolicy.Write(src, newValue)`
5. Refresh icon + tooltip

`preferredSleepAction` is per-source in-memory state held by `TrayAppContext` (not `LidPolicy`, which stays stateless). It records which sleep-type action the toggle restores. Rules:

- Initialized at startup from the current scheme: if `LidPolicy.Read(src)` is non-zero, seed it with that value; otherwise default to `1` (Sleep).
- Updated whenever the user picks Sleep (`1`) or Hibernate (`2`) for that source via the right-click menu.

So if the user sets battery to Hibernate via the menu, left-click thereafter toggles battery between Stay awake and Hibernate. State is not persisted across app restarts (re-seeded from the scheme at launch); persisting it is out of scope.

### Icon state

Icon reflects two independent axes:

- **Color = lid state of current source:** `LidPolicy.Read(PowerSource.Current) == 0` → green (awake), else → red (sleep)
- **Shape = current power source:** triangle = plugged in (AC), circle = on battery (DC)

Four combinations: awake-plugged, awake-battery, sleep-plugged, sleep-battery. Runtime-drawn placeholders now; user replaces with designed `.ico` files later by dropping them in `Resources\` (no code change).

Tooltip text mirrors the state in words, e.g. `lid-awake — Plugged in · lid keeps awake`.

Refresh triggers: left-click, any menu change, and `PowerModeChanged`.

## Error handling & edge cases

- **P/Invoke failure** (powrprof returns non-zero): show a balloon tip ("Couldn't change lid setting"), append a line to the error log, keep running. A Win32 hiccup never crashes the app.
- **No battery (desktop):** `GetSystemPowerStatus` reports AC always. The battery menu remains settable; the toggle always acts on AC. Acceptable.
- **Active power plan changed by the user:** re-read on `PowerModeChanged` and on menu-open so checkmarks/icon stay truthful.
- **Single instance:** named `Mutex`; a second launch exits silently with no notification.
- **Startup-registry write denied:** HKCU needs no admin, so unlikely; on failure, revert the menu checkbox and show a balloon.
- **Hibernate unavailable on the system:** the value still writes; Windows falls back if hibernate is disabled. Graying out the menu item is a possible later refinement, not in scope now.

## Logging

Errors only. On a failed Win32 call, append a timestamped line to `%LOCALAPPDATA%\lid-awake\log.txt`. No third-party logging dependency — a small manual writer. No success/info logging (keeps it quiet and lean).

## Packaging & testing

- **Build/publish:** single-file, self-contained, `win-x64`, mirroring the ThinkPad app's publish settings (`PublishSingleFile=true`, `SelfContained=true`, `IncludeNativeLibrariesForSelfExtract=true`). One `.exe`, no installer, runs without a .NET install (~70 MB).
- **Tests:** `lid-awake.Tests` (xUnit). Cover the pure logic:
  - action-value ⇄ semantic mapping (0 ⇄ Stay awake, 1 ⇄ Sleep, 2 ⇄ Hibernate)
  - toggle chooses the correct next value and honors the remembered sleep action
  - `PowerSource` mapping of `GetSystemPowerStatus` flags → `PowerSourceKind`
  - Win32 calls themselves are not mocked; the wrappers are thin.
- **Manual verification:** toggle and close the lid to confirm behavior; unplug to confirm the icon changes shape and the state refreshes.

## Out of scope (YAGNI)

- Shutdown (`3`) as a selectable menu action
- Multiple/custom power-scheme management (operates on the active scheme only)
- Graying out unavailable Hibernate
- Info/success logging
- Any settings window or non-tray UI

## Project layout

```
lid-awake/
  lid-awake.slnx
  src/lid-awake/
    lid-awake.csproj
    Program.cs
    TrayAppContext.cs
    LidPolicy.cs
    PowerSource.cs
    StartupRegistration.cs
    Icons.cs
    app.manifest
  tests/lid-awake.Tests/
    lid-awake.Tests.csproj
    LidPolicyTests.cs
    PowerSourceTests.cs
  docs/superpowers/specs/2026-06-03-lid-awake-design.md
```
