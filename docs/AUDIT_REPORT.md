# Static Analysis, Purification and Build Validation Report

| Field | Value |
|---|---|
| Target | `BabyMonkey` (`BabyMonkey.csproj`, `net8.0`, `Godot.NET.Sdk/4.7.2`) |
| Engine | Godot 4.7.2 stable **Mono** (`godot_bin/Godot_v4.7.2-stable_mono_win64`) |
| Toolchain | .NET SDK 11.0.100 (targets `net8.0`), MSBuild `Godot.NET.Sdk` |
| Analysis host | Windows x86-64 |
| Scope | `Scripts/**` (60 C# files), `project.godot`, `Main.tscn`, export preset |
| Outcome | 0 build errors, 0 runtime warnings, dead code removed, packaging defect fixed |

---

## 1. Method

| Stage | Command | Purpose |
|---|---|---|
| Roslyn analyzer sweep | `dotnet build -c Release /p:EnableNETAnalyzers=true /p:EnforceCodeStyleInBuild=true /p:AnalysisLevel=latest` | Surface dead members, unused assignments, redundant logic |
| Declaration cross-reference | Scan over all 60 files + full-assembly identifier reference counting | Detect members with zero references |
| File-level reachability | Per-file external-reference matrix | Detect unreachable type islands |
| Runtime validation | `--headless --import`, `--headless --quit-after N`, `--headless --main-pack` | Confirm zero-defect execution |
| Packaging validation | `--export-pack` + binary `.pck` directory parser | Confirm asset/dependency completeness |

The analyzer sweep was executed with a temporary `.editorconfig` that promotes
`IDE0051/IDE0052/IDE0059/IDE0031/IDE0075/IDE0180/CA1850/SYSLIB1045/CA1845` to
`warning` (all default to `hidden`/`suggestion`, so they are invisible in a
default build). That file is **not** part of the deliverable and was removed
after measurement.

Baseline measurement: **1,320** distinct analyzer warnings, **1,558** member
declarations scanned, **10** unreferenced members, **6** unreachable source files.

---

## 2. Dead code expunged

| # | Location | Symbol | Evidence | Action |
|---|---|---|---|---|
| 1 | `Scripts/Main.cs` | `_cachedGoBest` | 1 reference (declaration only) | removed |
| 2 | `Scripts/Main.cs` | `_cachedGoBestFontSz` | 1 reference | removed |
| 3 | `Scripts/Main.cs` | `_cachedGoBestStr` | 1 reference | removed |
| 4 | `Scripts/Main.cs` | `_cachedGoBestSz` | 1 reference | removed |
| 5 | `Scripts/Main.cs` | `_cachedGoFooterWings` | 1 reference | removed |
| 6 | `Scripts/Main.cs` | `_cachedGoFooterCoins` | 1 reference | removed |
| 7 | `Scripts/Main.cs` | `_cachedGoFooterHint` | 1 reference | removed |
| 8 | `Scripts/Physics/SpatialGrid.cs` | `SpatialGrid.Raycast(...)` | 0 references assembly-wide | removed |
| 9 | `Scripts/Physics/SpatialGrid.cs` | `struct RaycastHit2D` | 0 references assembly-wide | removed |
| 10 | `Scripts/Main.cs` | dead `out float panelH` in `DrawHelpText` | IDE0059 | replaced with discard `out _` |
| 11 | `Scripts/Main.cs` | redundant `cSz` initialisation | IDE0059 | folded into cached measurement |
| 12 | `Scripts/UI/UiManager.cs` | redundant `nextScreen = null` initialiser | IDE0059 | initialiser removed |

Result: unreferenced-member count **10 → 3**. The three survivors are
documented in §4 (they are unreachable because a *feature* is stubbed out, not
because the code is obsolete).


---

## 3. Inefficient logic corrected

### 3.1 Per-frame work eliminated from the render path

| Location | Before | After | Effect |
|---|---|---|---|
| `Main._Process` | `_clock.Step(dt, FixedTick)` allocated a fresh `Action<float>` delegate on **every rendered frame** (method-group conversion on an instance method is not cached) | single delegate cached in the constructor | −1 heap allocation per frame; GC pressure removed from the frame-pacing critical path |
| `Main.DrawHudText` (combo) | 3 × `Font.GetStringSize` native calls + 1 interpolated string **per frame** while a combo is live | memoised on `(ComboCount, Multiplier, fontSize)` | 0 native calls, 0 allocations on unchanged frames |
| `Main.DrawHudText` (mission goal) | interpolated string **per frame** | memoised on `(Description, Progress, Target, fontSize)` | 0 allocations on unchanged frames |
| `Main.DrawHudText` (combo fit) | `FitFontSize` re-measured the string at base size every frame | fit ratio derived from the cached measurement | −1 native call per frame |

All four follow the existing `_cached*` sentinel convention already used by the
score/coins/streak/HUD counters, so no new pattern was introduced.

### 3.2 Collision broad-phase

`SpatialGrid.Query` de-duplicated hits with `List<T>.Contains`, i.e. an O(n²)
linear scan executed on every fixed simulation tick (60 Hz).

Replaced with a reusable `HashSet<LevelItem>` scratch set seeded from the
caller's accumulator: O(n) behaviour, identical ordering, identical
reference-equality semantics, and still allocation-free because the set is
pre-allocated and only cleared.

### 3.3 Allocation-free crypto

`SHA256.Create()` + `ComputeHash` allocated a disposable `SHA256` instance on
every call at three sites (`AccountManager.ComputeHash`,
`LocalPlatform.SaveCloudData`, `LocalPlatform.LoadCloudData`). Replaced with the
static `SHA256.HashData` (CA1850), which uses the pooled one-shot
implementation: no instance, no `IDisposable`, no finalizer pressure.

### 3.4 Regex in the asset-parse path

`SpriteSheet.ExtractFloats` called `Regex.Matches(s, pattern)` once per
`Rect2I`/`Vector2I` field parsed — several thousand calls while the 690-entry
`assets/` atlas set is indexed. Converted to a compile-time
`[GeneratedRegex]` source-generated matcher (`SpriteSheet` is now `partial`).
Same expression, same semantics, zero pattern-cache lookups.

### 3.5 Redundant string materialisation

| Location | Change |
|---|---|
| `LevelManager` (sheet remap) | `Substring(...) + ".kss"` → `string.Concat(span, ".kss")` (CA1845) |
| `TextureUpscaler.HighQualityPath` | `Substring(...) + suffix + ".png"` → `string.Concat(span, …)` (CA1845) |
| `IntroSequence.Skip` | `if (x != null) x.Stop()` → `x?.Stop()` (IDE0031) |
| `LevelManager.RentItemFromTemplate` | `forceNonObstacle ? false : item.IsObstacle` → `!forceNonObstacle && item.IsObstacle` (IDE0075) |
| `SpatialGrid.ClipAxis` | manual `tmp` swap → tuple swap (IDE0180) |

### 3.6 Analyzer delta

| Diagnostic | Before | After |
|---|---|---|
| `IDE0059` unnecessary assignment | 3 | 0 |
| `IDE0031` null-check simplification | 1 | 0 |
| `IDE0075` conditional simplification | 1 | 0 |
| `IDE0180` tuple swap | 1 | 0 |
| `CA1850` `ComputeHash` → `HashData` | 3 | 0 |
| `SYSLIB1045` non-generated regex | 1 | 0 |
| `CA1845` span-based concat | 2 | 0 |

The residual warnings are dominated by purely stylistic families that were
deliberately **not** applied, because they are churn without behavioural or
performance value and would obscure review of this change set:
`IDE0048` (parenthesisation), `IDE0058` (unused expression value), `IDE0078`
(pattern-matching preference), `IDE0160`/`IDE0130` (namespace style),
`CA1805` (explicit default initialisation).

Two further findings were reviewed and **intentionally retained**:

| Diagnostic | Location | Rationale |
|---|---|---|
| `CA1859` | `Main._platform` typed as `IPlatformServices` | The interface is the platform seam; collapsing it to `LocalPlatform` would hard-wire the only current implementation into the game loop. |
| `CA1001` | `Hero`, `LevelManager`, `AssetManager`, `IntroSequence` hold disposable Godot fields | These are Godot lifecycle objects owned by the scene tree; disposal is handled by `_Notification`/`Node` teardown, not `IDisposable`. |


---

## 4. Findings retained (require owner decision — not auto-removed)

### 4.1 Unreachable feature surface (`P1`)

`GameState.Leaderboard` and `GameState.Account` are fully implemented
(rendering, input handling, auth modals, scrolling, filtering) but **no code
path can enter either state**. The only entry points are:

| Symbol | References |
|---|---|
| `Main.OpenLeaderboard(GameState)` | 1 (declaration only) |
| `Main.OpenAccount(GameState)` | 1 (declaration only) |
| `Main.ExecuteGuestLogin()` | 1 (declaration only) |

Their trigger rectangles are explicitly stubbed to `default` in the sprite
layer, which is why the methods are dead:

```
Scripts/Main.cs:3276   _menuAccountBtnRect = default;
Scripts/Main.cs:3277   _menuLeaderboardBtnRect = default;
Scripts/Main.cs:3479   _gameOverLeaderboardBtnRect = default;
Scripts/Main.cs:3480   _gameOverAccountBtnRect = default;
```

**Not deleted.** These are not obsolete code — they are a live feature whose
launcher was disabled. Deleting them would destroy working functionality;
re-enabling them is a product decision. To restore, assign real rectangles in
`DrawUiSpriteLayer` and add the matching hit tests in `_Input`.

### 4.2 Duplicated rendering subsystem (`P2`, 10 files / ~4,600 lines / 112 KB)

`Scripts/UI/` contains a second, complete menu implementation that is never
instantiated:

| File | External references |
|---|---|
| `Scripts/UI/UiManager.cs` | **0** |
| `Scripts/UI/IUiScreen.cs` | 7 — all inside the island |
| `Scripts/UI/UiContext.cs` | 8 — all inside the island |
| `Scripts/UI/UiDrawingUtils.cs` | 5 — all inside the island |
| `Scripts/UI/Screens/MainMenuScreen.cs` | 1 (`UiManager`) |
| `Scripts/UI/Screens/StoreScreen.cs` | 1 (`UiManager`) |
| `Scripts/UI/Screens/SettingsScreen.cs` | 1 (`UiManager`) |
| `Scripts/UI/Screens/HelpCreditsScreen.cs` | 1 (`UiManager`) |
| `Scripts/UI/Screens/PauseGameOverScreen.cs` | 1 (`UiManager`) |
| `Scripts/UI/Screens/HudOverlay.cs` | 1 (`UiManager`) |

`UiManager` is never constructed, is not referenced from `Main.tscn`, and is not
registered in `project.godot`. Every screen duplicates drawing logic that
`Main.cs` already performs, so the shipped build uses the `Main.cs` path
exclusively.

**Not deleted.** These files carry uncommitted modifications in the working
tree, which indicates an in-flight migration. Removing them is safe from a
runtime standpoint but is a direction decision (monolithic `Main.cs` vs.
screen-object architecture) that belongs to the owner. Everything is recoverable
from version control either way.

### 4.3 Other zero-reference modules (`P3`, retained as tooling/architecture)

| Module | External refs | Status |
|---|---|---|
| `Scripts/Entities/Fsm.cs` | 0 | Documented in `docs/ARCHITECTURE.md`; never instantiated, so zero runtime cost |
| `Scripts/Entities/BehaviorTree.cs` | 0 | Documented in `docs/ARCHITECTURE.md`; never instantiated, so zero runtime cost |
| `Scripts/Content/AssetCatalog.cs` | 0 | Superseded by `AssetManager`; zero runtime cost |
| `Scripts/Tools/AssetAuditor.cs` | 0 | Offline asset-audit CLI |
| `Scripts/Tools/AssetPipelineRunner.cs` | 0 | Offline remaster CLI (`ModernizeTextures`/`ModernizeAudio`) |

These are developer scaffolding, not game code. They compile into the assembly
but are never executed, so they cost nothing at runtime. Removing them would
create documentation drift (`ARCHITECTURE.md`, `README.md` §8) without a runtime
benefit. Flagged for a follow-up decision.

---

## 5. Correctness defects found and fixed

### 5.1 Packed-build asset resolution — **fixed** (`P1`)

`AssetManager.DiscoverFonts` and `AssetManager.DiscoverAudio` built resource
paths with:

```csharp
Path.GetRelativePath(ProjectSettings.GlobalizePath("res://"), file)
```

When the game runs from a packed archive, `res://` has no filesystem
representation, so `GlobalizePath("res://")` returns an empty string and
`Path.GetRelativePath` throws
`ArgumentException: The path is empty. (Parameter 'relativeTo')`.

Observed before the fix, running against the packaged archive:

```
[Warning] [AssetManager] Failed to load font assets\fonts\hvd_11.fnt: The path is empty. (Parameter 'relativeTo')
... 47 warnings total ...
```

Every font, every sound effect and every music stream failed to load — the
exported build would have been silent and would have rendered entirely with the
fallback theme font.

Fix: a cached, never-empty project-root resolver
(`AssetManager.ProjectRoot()`), which falls back from
`ProjectSettings.GlobalizePath("res://")` to the executable directory and then
to the current directory. Both call sites now use it. A loud
`GameLog.Error` was also added for the case where `res://assets` is not
filesystem-reachable at all, so a mis-packaged build fails visibly instead of
silently degrading.

After the fix, the same packaged run reports **0 warnings, 0 errors**.

### 5.2 Combo tier label — **fixed** (`P2`)

`Main.DrawHudText` rendered `ComboTracker.GetTierName(_combo.ComboCount)`, but
`GetTierName` takes a **tier index** (0–5), not a combo count. `AddTrick`
already calls it correctly with `GetTierIndex(...)`. Consequences:

* the displayed tier was wrong from 2 tricks upward (`count 2` → `"GREAT!"`
  instead of `"NICE!"`), and
* from 6 tricks upward the label vanished entirely, because `GetTierName`
  returns `string.Empty` for any index above 5 — the HUD rendered
  `COMBO  1.9x` with a blank tier.

Fix: `GetTierIndex` was promoted from `private` to `public static` and the HUD
now calls `GetTierName(GetTierIndex(_combo.ComboCount))`, matching the
`AddTrick` behaviour.


---

## 6. Build validation

### 6.1 Assembly compilation

| Configuration | Result |
|---|---|
| `dotnet build -c Debug` | **0 errors** → `.godot/mono/temp/bin/Debug/BabyMonkey.dll` |
| `dotnet build -c Release` | **0 errors** → `.godot/mono/temp/bin/Release/BabyMonkey.dll` (433,152 bytes) |

### 6.2 Asset import pipeline

```
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path . --import
→ exit code 0, no ERROR lines
```

### 6.3 Runtime smoke tests

| Mode | Frames | Exit | Warnings / errors |
|---|---|---|---|
| Loose files (`--headless --path .`) | 900 | 0 | **0** |
| Packed archive (`--headless --main-pack build/BabyMonkey.pck`) | 900 | 0 | **0** |

Startup trace is identical between the two modes:

```
[Info] [LocalPlatform] Authenticated as Baby Monkey Rider (PC_LOCAL_PLAYER)
[Info] [Intro] Studio ident cinematic stream resolved
[Info] [QualityProfile] Applied graphics tier: High
[Info] [Main] Initialized with Season: Christmas, Costume: default, Quality: High
```

### 6.4 Portable Windows executable — **blocked by host configuration**

```
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path . `
  --export-release "Windows Desktop" build/win64/BabyMonkey.exe

ERROR: Cannot export project with preset "Windows Desktop" due to configuration errors:
No export template found at the expected path:
  C:/Users/<user>/AppData/Roaming/Godot/export_templates/4.7.2.stable.mono/windows_debug_x86_64.exe
No export template found at the expected path:
  C:/Users/<user>/AppData/Roaming/Godot/export_templates/4.7.2.stable.mono/windows_release_x86_64.exe
```

The templates directory exists but is **empty**. This is an environment gap, not
a project defect.

**Remediation (one-time, ~1 minute):** open the Godot editor →
`Editor → Manage Export Templates… → Download and Install`, or drop the 4.7.2
`.mono` template pack into
`%APPDATA%\Godot\export_templates\4.7.2.stable.mono\`.
Then re-run the export command above. The preset is already written to
`export_presets.cfg` in the working tree.


### 6.5 Packaging completeness — validated via `--export-pack`

Because the executable export needs templates, packaging was validated with
`--export-pack`, which produces the same `.pck` payload the export would embed.
The archive was then parsed with a Godot-4 `.pck` directory reader.

**A packaging defect was found and fixed.** The original preset swept in every
file Godot had ever imported — including the vendored third-party tool tree and
the bundled engine:

| Top-level | Entries before | Entries after |
|---|---|---|
| `assets` | 690 | **690** |
| `tools` | 408 | **0** |
| `godot_bin` | 6 | **0** |
| `Scripts` | 60 | **60** |
| `.godot` | 118 | **96** |
| root | 5 | **4** |
| **Total entries** | **1,287** | **850** |
| **Payload** | **42.20 MB** | **13.71 MB** |
| **Archive size** | **44,372,768 B** | **14,453,128 B** |

Size reduction: **−67.4 %**, with **zero loss of game assets**.

Root cause and fix:

1. `tools/`, `godot_bin/` and `dump/` had no `.gdignore`, so Godot imported
   ~9,000 third-party files (including 21 locale `.po` catalogues) and treated
   them as project resources. Empty `.gdignore` markers were added to all three.
2. The export preset excluded only `docs/*` and `*.uid`. The exclude filter is
   now `docs/*, tools/*, godot_bin/*, dump/*, *.uid, save_data.json,
   config.json`, with `include_filter="assets/*"` retained (it is what forces
   the non-native Kata data files — `.kss`, `.kfab`, `.kata`, `.plist`,
   `.kparticle`, `.prefab` — into the archive; removing it silently dropped 597
   asset entries during verification).

Verified payload contents after the fix:

| Resource | Status |
|---|---|
| `Main.tscn.remap` | present |
| `.godot/exported/…-Main.scn` | present (677 B) |
| `project.binary` | present (1,203 B) |
| `app_icon.png` + `.import` | present (131,677 B) |
| `assets/**` (`.kss`, `.kfab`, `.kata`, `.plist`, `.kparticle`, `.prefab`) | 690 entries |
| `assets/fonts/**` | 9 entries |
| `assets/audio/**` | 36 entries |
| `assets/video/logo_1920_1080_pg.ogv` | 1,036,861 B |
| `assets/menus/ui_sprite_sheet.kss` | present |
| `docs/**`, `tools/**`, `godot_bin/**`, `dump/**` | **absent** (as intended) |

### 6.6 Managed dependency staging

The `.pck` carries resources only. A .NET Godot export additionally emits, next
to the executable:

```
BabyMonkey.dll
BabyMonkey.runtimeconfig.json
data_BabyMonkey_windows_x86_64/    (self-contained runtime)
```

This was confirmed by running the archive with only the `.pck` present: the
engine starts but reports
`Cannot instantiate C# script because the associated class could not be found`.
That is the expected, documented behaviour of a resources-only archive — the
executable export is what stages the managed payload, which is why §6.4 is a
hard prerequisite for the portable artifact.


---

## 7. `.gitignore`

The 96-line legacy file was replaced with a flat list of the seven artifact
paths that actually exist in this tree:

```
.godot/
godot_bin/
build/
dump/
tools/
export_presets.cfg
save_data.json
```

Removed as absent-from-tree or redundant legacy entries: `*.godot`, `.mono/`,
`data_*/`, `mono_crash.*.json`, `*.translation`, `*.uid`, `bin/`, `obj/`,
`[Bb]in/`, `[Oo]bj/`, `[Dd]ebug/`, `[Rr]elease/`, `x64/`, `x86/`, `*.user`,
`*.suo`, `*.userprefs`, `*.sln.DotSettings.user`, `*.pdb`, `*.mdb`,
`*.deps.json`, `*.runtimeconfig.json`, `*.nuget.g.props`,
`*.nuget.g.targets`, `*.assets.cache`, `*.props`, `project.assets.json`,
`project.nuget.cache`, `dist/`, `release/`, `releases/`, `export/`, `exports/`,
`out/`, `output/`, `publish/`, `staging/`, `*.pck`, `*.zip`, `*.7z`, `*.tar.gz`,
`dumps/`, `raw_dump/`, `extracted/`, `Payload/`, `*.apk`, `*.app/`, `*.car`,
`*.mobileprovision`, `SC_Info/`, `iTunesMetadata.plist`, `*.dylib.bak`, the
native-source file list (`Application.cpp`, `InputHandler.*`, `Process.*`,
`dll_main.cpp`, `hook.cpp`, `hidden_remover.cpp`, `relax.*`, `aim_assist.h`,
`signatures.h`, `struct_offsets.h`, `timewarp.h`,
`encrypting-strings-at-compile-time.md`), `*~`, `__pycache__/`, `*.pyc`,
`*.pyo`, `*.py`, `.venv/`, `venv/`, `.pytest_cache/`, `.mypy_cache/`,
`save_data.json.*`, `config.json`, `*.save`, `*.sav`, `*.log`, `*.tmp`,
`*.temp`, `*.bak`, `*.corrupt`, `.vs/`, `.vscode/`, `.idea/`, `.clinerules`,
`*.swp`, `.DS_Store`, `Thumbs.db`, `Desktop.ini`, `desktop.ini`.

Verification (`git check-ignore`, read-only):

| Path | Ignored |
|---|---|
| `.godot/imported` | yes |
| `godot_bin/…/Godot_v4.7.2-stable_mono_win64.exe` | yes |
| `build/BabyMonkey.pck` | yes |
| `dump/Payload` | yes |
| `tools/rea/README.md` | yes |
| `export_presets.cfg` | yes |
| `save_data.json` | yes |
| `Scripts/Main.cs`, `assets/menus/ui_sprite_sheet.kss`, `Main.tscn`, `project.godot`, `README.md`, `docs/ARCHITECTURE.md`, `app_icon.png` | no |

Deliberate omissions, with rationale:

| Omitted | Why |
|---|---|
| `bin/`, `obj/`, `.mono/`, `x64/`, `x86/` | Do not exist. `Godot.NET.Sdk` places all intermediates under `.godot/mono/`, which is already covered. |
| `*.pck`, `*.zip` | Output lives under `build/`, already covered; a bare `*.pck` rule would also hide legitimate future fixture data. |
| `.vscode/`, `.vs/`, `.idea/` | Not present in this tree. |
| `config.json` | Not present at the project root (it is written to `user://`, outside the repository). |
| `*.uid` | Not an artifact. Godot 4.4+ generates `.uid` files as stable resource identifiers and the engine documentation recommends committing them. 57 exist and are intentionally tracked. |

---

## 8. Outstanding items

| # | Priority | Item | Owner action |
|---|---|---|---|
| 1 | **P1** | Windows export templates missing → no `.exe` can be produced | Install the 4.7.2 Mono templates (§6.4) |
| 2 | **P1** | Leaderboard / Account screens unreachable | Decide: re-enable launchers or remove the surface (§4.1) |
| 3 | **P2** | Duplicated `Scripts/UI/` screen subsystem (112 KB, unreachable) | Decide architecture direction, then delete one path (§4.2) |
| 4 | **P3** | `Fsm`, `BehaviorTree`, `AssetCatalog`, `Tools/*` have zero references | Decide keep-as-tooling vs. delete (§4.3) |
| 5 | **P3** | 319 `*~` backup files inside `assets/` are untracked and are being packaged into the `.pck` | Decide whether to purge them and add a `*~` ignore rule |
| 6 | **P3** | `README.md` documents `play.bat`, `docs/audit/` and `docs/legacy/` artefacts that are not present in the tree | Documentation refresh |

---

## 9. Change inventory

| File | Change |
|---|---|
| `Scripts/Main.cs` | 7 dead fields removed; combo/goal string caches added; fixed-tick delegate cached; dead `out`/assignment removed; combo tier label corrected |
| `Scripts/Physics/SpatialGrid.cs` | `Raycast` + `RaycastHit2D` removed; `Query` de-duplication O(n²)→O(n); tuple swap |
| `Scripts/AssetManager.cs` | pack-safe `ProjectRoot()` resolver; loud error when `res://assets` is not filesystem-reachable |
| `Scripts/Core/ComboTracker.cs` | `GetTierIndex` promoted to `public static` |
| `Scripts/Core/AccountManager.cs` | `SHA256.HashData` |
| `Scripts/Platform/LocalPlatform.cs` | `SHA256.HashData` ×2 |
| `Scripts/Core/IntroSequence.cs` | null-conditional stop |
| `Scripts/LevelManager.cs` | ternary simplification; span-based concat |
| `Scripts/SpriteSheet.cs` | `partial` + `[GeneratedRegex]` |
| `Scripts/Tools/TextureUpscaler.cs` | span-based concat |
| `Scripts/UI/UiManager.cs` | redundant initialiser removed |
| `tools/.gdignore`, `godot_bin/.gdignore`, `dump/.gdignore` | **new** — exclude third-party trees from the Godot resource scan |
| `export_presets.cfg` | **new** — Windows Desktop preset per `README.md` §7.1, with corrected filters |
| `.gitignore` | **rewritten** — flat 7-path artifact list |
| `docs/AUDIT_REPORT.md` | **new** — this report |

