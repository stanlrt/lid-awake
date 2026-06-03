# lid-awake — Implementation Plan

Derived from `2026-06-03-lid-awake-design.md`. Conventions mirror `modern-thinkpad-leds-controller`: file-scoped namespaces, XML-doc comments on public members, `sealed` classes, `LibraryImport` source-generated P/Invoke (`partial` classes), `[StructLayout]`, named GUID/const fields, `Nullable`+`ImplicitUsings` enabled.

Project assembly name is `lid-awake`; root namespace is `LidAwake` (hyphen is not a valid C# identifier).

## Phase 0 — Skeleton + shared contract (done before fan-out)

Files the parallel agents compile against:

- `lid-awake.slnx`
- `src/lid-awake/lid-awake.csproj` — `net10.0-windows`, `WinExe`, `UseWindowsForms=true`, `RootNamespace=LidAwake`, `AssemblyName=lid-awake`, single-file self-contained `win-x64` publish settings, `ApplicationManifest`, `ApplicationHighDpiMode=PerMonitorV2`.
- `src/lid-awake/app.manifest` — `asInvoker` (no admin needed), supportedOS Win10/11.
- `src/lid-awake/Contracts.cs` — shared enums:
  - `enum PowerSourceKind { AC, DC }`
  - `enum LidAction { StayAwake = 0, Sleep = 1, Hibernate = 2, Shutdown = 3 }`
- `tests/lid-awake.Tests/lid-awake.Tests.csproj` — xUnit + FluentAssertions, ProjectReference to app.

## Phase 1 — Parallel components (independent, one agent each)

Each agent writes exactly its file(s) against the shared contract. No agent touches another's file or the csproj/enums.

- **A · `LidPolicy.cs`** — `powrprof.dll` wrapper. `sealed partial class LidPolicy`:
  - `Guid GetActiveScheme()` (`PowerGetActiveScheme`, `LocalFree` the buffer)
  - `LidAction Read(PowerSourceKind source)` (`PowerReadACValueIndex`/`PowerReadDCValueIndex`)
  - `void Write(PowerSourceKind source, LidAction action)` (`PowerWrite{AC,DC}ValueIndex` then `PowerSetActiveScheme`)
  - GUIDs: SUB_BUTTONS `{4f971e89-eebd-4455-a8de-9e59040e7347}`, lid action `{5ca83367-6e45-459f-a27b-476b1d01c936}`.
  - Non-zero Win32 return → throw `Win32Exception` (caller logs + balloons).
- **B · `PowerSource.cs`** — `GetSystemPowerStatus` (kernel32). `sealed partial class PowerSource` with instance `Current` (`PowerSourceKind`) plus a **pure static seam** `MapAcLineStatus(byte acLineStatus) -> PowerSourceKind` (1 = AC/online → AC; 0/255 → DC) for unit testing. `+ PowerSourceTests.cs`.
- **C · `StartupRegistration.cs`** — `sealed class StartupRegistration` over `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value name `lid-awake`. `bool IsEnabled()`, `void Enable(string exePath)`, `void Disable()`. No admin.
- **D · `Icons.cs`** — `static class Icons` producing 4 `Icon`s keyed by `(PowerSourceKind source, bool awake)`. Runtime-drawn with `System.Drawing`: color = state (green awake / red sleep), shape = source (triangle AC / circle DC); 16×16 + 32×32. If `Resources\{name}.ico` exists, load it instead. Dispose GDI handles (`DestroyIcon` after `Icon.FromHandle`).

## Phase 2 — Pure toggle logic (testable, written with integration)

- `TogglePolicy.cs` — `sealed class TogglePolicy`, no Win32/UI. Holds `preferredSleepAction` per `PowerSourceKind`.
  - `void Seed(PowerSourceKind src, LidAction current)` — if current != StayAwake, remember it; else default Sleep.
  - `void RememberMenuChoice(PowerSourceKind src, LidAction chosen)` — when user picks Sleep/Hibernate.
  - `LidAction NextForToggle(PowerSourceKind src, LidAction current)` — current==StayAwake → preferred; else StayAwake.
  - `+ TogglePolicyTests.cs`.

## Phase 3 — Integration (written by orchestrator)

- `TrayAppContext.cs` (`ApplicationContext`) — owns `NotifyIcon`, builds context menu (Stay awake/Sleep/Hibernate radios per source, Run-at-login check, Exit), left-click toggle via `TogglePolicy`+`LidPolicy`, subscribes `SystemEvents.PowerModeChanged`, refreshes icon/tooltip/menu. Catches `LidPolicy` exceptions → error balloon + `ErrorLog`.
- `ErrorLog.cs` — tiny static appender to `%LOCALAPPDATA%\lid-awake\log.txt`, errors only.
- `Program.cs` — `[STAThread]` entry, `ApplicationConfiguration.Initialize()`, single-instance named `Mutex` (silent exit if held), run `TrayAppContext`.

## Phase 4 — Build, test, verify

- `dotnet build` the solution; fix any breaks.
- `dotnet test`.
- Manual: run exe, toggle, close lid, unplug → icon shape changes.

## Parallelization

Phase 1 A/B/C/D run concurrently (disjoint files, shared read-only contract). Phases 2–3 are sequential and done by the orchestrator (highest integration coupling). Phase 4 after merge.
