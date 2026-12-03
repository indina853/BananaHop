# Baby Monkey (Going Backwards on a Pig) — Native PC Port

Technical reference for the native desktop reconstruction of the 2011 iOS title *Baby Monkey (Going Backwards on a Pig)*. This document describes the build, supported platforms, compilation and execution instructions, toolchain, and legal/credit status of the original work.

---

## Contents

| § | Section |
|---|---|
| 1 | Identification |
| 2 | Capabilities |
| 3 | Platforms and requirements |
| 4 | Compiling the C# assembly with the .NET SDK |
| 5 | Initial asset importation |
| 6 | Running the game |
| 7 | Portable executable: operational fidelity |
| 8 | Repository layout |
| 9 | Configuration and save schema |
| 10 | Known limitations |
| 11 | Credits and legal status |
| 12 | Validation log |
| 13 | Restoration changelog |

---

## 1. Identification

| Field | Value |
|---|---|
| Official title | Baby Monkey (Going Backwards on a Pig) |
| Executable / window title | `Baby Monkey (Going Backwards on a Pig)` |
| Internal project name | `BabyMonkey` |
| Assembly name | `BabyMonkey.dll` |
| Port version | `1.0.0` (retail channel) |
| Original bundle identifier | `com.kihon.babymonkey` |
| Original platform / build | iOS 4.3, armv7, 480 × 320 landscape |
| Original engine | Kata (Kihon in-house; `KataCC*` behaviour classes) |
| Port engine | Godot 4.7.2 stable **Mono** |
| Port language | C# (`net8.0`) |
| Renderer | GL Compatibility (`gl_compatibility`) |
| Save schema | `v4` — `user://save_data.json` |
| Config schema | `user://config.json` |
| Repository default branch | `main` |

---

## 2. Capabilities

Everything listed below is implemented in `Scripts/` and reachable in the shipped build.

### 2.1 Boot and presentation

| Capability | Detail |
|---|---|
| Engine branding suppressed | Boot splash image disabled, boot colour matches the game backdrop, engine title never shown |
| Window identity enforced | Title set from `GameIdentity.OfficialTitle` at runtime, not inherited from the engine |
| Debug console noise disabled | `verbose_stdout`, `print_fps`, `print_gpu_profile` all off |
| Studio ident cinematic | Original ident, re-encoded at 1920 × 1080 / 30 fps / Theora + Vorbis, 6.80 s |
| Restored intro fallback | 22-frame original narrative (flip → land backwards → pig buck → ride) + title card |
| Intro skip | Any key, mouse button, touch or gamepad button |
| Menu attract loop | Animated parallax + monkey/pig idle cycle (original `MainMenuBackground` parity) |

### 2.2 Gameplay

| Capability | Detail |
|---|---|
| Endless runner core | Monkey riding a pig backwards, speed ramp, parallax layers, ground/obstacle generation |
| Three jump inputs | Smart jump, monkey-only jump, pig-only jump (independent bodies, independent cooldowns) |
| Physics | Primitive colliders, grounding, coyote time, jump buffering, continuous collision detection |
| Scoring | Distance score + bonus score, combo multiplier with tiers, streak tracking |
| Pickups | Coins, bananas (regular/ripe), streak bananas, angel wings |
| Powerups | Angel wings revive/invincibility with timed boost bar |
| Missions | Five mission types: distance, bananas collected, multiplier reached, obstacles cleared, survive without powerup |
| Costumes | Default, Halloween, Christmas, Super Hero + store costumes; seasonal auto-resolution from system clock with manual override |
| Particles | Pooled emitters (128 pre-allocated) for dust, leaves, wings |
| Determinism | Fixed 60 Hz sub-steps, 50 ms delta clamp, sub-frame interpolation, 120-frame rollback buffer |

### 2.3 Menus and systems

| Screen | Capabilities |
|---|---|
| Main menu | Play, Store, Settings, key-binding shortcut, wallet/wings/high-score display |
| Pause | Resume, Restart, Settings, Main Menu; keyboard, gamepad, mouse and touch |
| Game over | Score, rank, coins, streak, wings, wallet; Replay, Main Menu, Buy/Use Wings, Leaderboard, Account |
| Store | Three tabs (Powerups, Costumes, Coins); browse, buy, equip, unequip; coin packs |
| Settings | Help, Sound toggle, Credits, Controls, Graphics, Back |
| Graphics | Display mode (Borderless/Windowed), 8 resolution presets, frame cap (off/60/120/144/180/240), VSync, quality preset (Low/Medium/High), particles, parallax layers, texture filter (Bicubic+Mipmaps/Bilinear/Nearest), diagnostic HUD |
| Controls | Rebind 6 actions, reset to defaults, live key capture |
| Help | 3 illustrated pages, tutorial prompt toggle |
| Credits | Original credits plate + back navigation |
| Leaderboard | Local entries, scroll, friends-only filter, rank calculation |
| Account | Local rider profile, display name edit, email/Google/Apple sign-in modals (local only), sync-code export/import, logout, guest mode |

### 2.4 Diagnostics and utilities

| Input | Function |
|---|---|
| `F1` / `F3` | Toggle diagnostic overlay (FPS, frame time, GC heap, GC collections, entities, particles, tier, platform, input device, display mode, VSync) |
| `F2` | Cycle season override (default / Halloween / Christmas / Super Hero) |
| `F11` / `Alt+Enter` | Toggle borderless ↔ windowed |
| `Ctrl+Alt+1…4` | Jump to 1280×720 / 1920×1080 / 2560×1440 / 3840×2160 |

---

## 3. Platforms and requirements

### 3.1 Platform matrix

| Platform | Status | Notes |
|---|---|---|
| Windows 10/11 x86-64 | **Supported & Verified** | Primary target; built and verified as a portable executable |
| Linux / macOS | Not configured | Requires local export presets and platform-specific validation |
| Android / iOS | Not supported | Touch input paths exist, but no mobile export presets are provided |
| Consoles | Not supported | No platform SDK integration |

### 3.2 Runtime requirements

| Item | Minimum | Recommended |
|---|---|---|
| OS | Windows 10 (64-bit) | Windows 11 (64-bit) |
| CPU | x86-64, 2 cores | x86-64, 4 cores |
| GPU | OpenGL 3.3 compatible | Any GPU with OpenGL 4.x / Vulkan drivers |
| RAM | 2 GB | 4 GB |
| Storage | Repository ≈ 20 MB; exported portable build ≈ 90–120 MB (bundled .NET runtime) | — |
| .NET runtime (players) | Bundled with self-contained export | — |
| Network | Not required | — |

### 3.3 Toolchain

| Tool | Version used | Role |
|---|---|---|
| Godot Engine (Mono) | `4.7.2.stable.mono.official.ed1daf0bf` | Runtime, importer, exporter |
| .NET SDK | `11.0.100` (targets `net8.0`) | Compiles `BabyMonkey.csproj` |
| `Godot.NET.Sdk` | `4.7.2` | MSBuild SDK declared in the `.csproj` |
| FFmpeg | `8.1.2-essentials` (`libx264`, `libtheora`, `libvorbis`) | One-time 1080p re-encode of the studio ident |
| PowerShell | 7.x | Helper commands documented below |
| Git | 2.x | Version control |
| `play.bat` | — | Launcher wrapper for the bundled engine |

The engine binary itself is **not** versioned (`godot_bin/` is ignored). Place it at `godot_bin\Godot_v4.7.2-stable_mono_win64\` or adjust `play.bat`.

---

## 4. Compiling the C# assembly with the .NET SDK

The game is 100% C#. Godot loads the compiled assembly; there are no GDScript files. The assembly can be built from a terminal without opening the editor.

### 4.1 Verify the SDK

```powershell
dotnet --list-sdks
```

Any SDK that can target `net8.0` works (8.0 or newer). The project pins `<TargetFramework>net8.0</TargetFramework>` and `Godot.NET.Sdk/4.7.2`.

### 4.2 Restore and build

```powershell
# restore the Godot MSBuild SDK and project references
dotnet restore BabyMonkey.csproj

# debug build (symbols kept, used by the editor and by play.bat)
dotnet build BabyMonkey.csproj -c Debug

# release build (optimised, no symbols — used for exports)
dotnet build BabyMonkey.csproj -c Release
```

### 4.3 Build output

| Configuration | Output |
|---|---|
| Debug | `.godot/mono/temp/bin/Debug/BabyMonkey.dll` |
| Release | `.godot/mono/temp/bin/Release/BabyMonkey.dll` |

`BabyMonkey.csproj` excludes non-game workspaces from compilation (`dump/**`, `tools/**`, `extracted/**`, `baby/**`), and Release sets `Optimize=true`, `DebugType=none`, `DebugSymbols=false`.

### 4.4 Build troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `SDK 'Godot.NET.Sdk/4.7.2' could not be found` | NuGet cache empty and offline | Connect once, or open the project in the Godot editor to trigger the restore |
| `GodotSharp` reference errors | Engine major/minor differs from the SDK version | Use a 4.7.x Mono engine |
| New `.cs` file not detected in game | Assembly not rebuilt | Re-run `dotnet build` |
| Duplicate type errors | Stale `obj/` from an older file layout | `dotnet clean`, delete `obj/` and `bin/`, rebuild |
| Build succeeds but game shows old code | Engine still running | Close the game/editor, rebuild, relaunch |

---

## 5. Initial asset importation

### 5.1 Why this step exists

`.godot/` is excluded from version control, so a fresh clone has **no import cache**. Two asset pipelines coexist in this project:

| Asset class | Loaded by | Needs Godot import? |
|---|---|---|
| Sprite atlases (`.kss` + `.png`) | `SpriteSheet` via `Image.LoadFromFile` on the globalised path | No — read directly from disk |
| Kata data (`.kfab`, `.kscene`, `.plist`, `.kata`) | `KFabParser` / `KSceneParser` / `PlistParser` / `KAnimationParser` via `File` | No — parsed as text |
| Fonts (`.fnt`, `.ttf`, `.otf`) | `GD.Load<Font>(res://…)` | **Yes** |
| Audio (`.wav`, `.mp3`, `.ogg`) | `GD.Load<AudioStream>(res://…)` | **Yes** |
| Intro cinematic (`.ogv`) | `ResourceLoader.Load<VideoStream>` | No — native Theora resource (only a `.uid` is generated) |

Skipping the import step produces `Cannot open file 'res://.godot/imported/…fontdata'` / `…sample` errors and falls back to the default theme font and silent audio.

### 5.2 Procedure (command line, recommended)

From the repository root directory:

```powershell
# 1. compile first (see section 4)
dotnet build BabyMonkey.csproj -c Debug

# 2. run the headless importer — generates .godot/imported and .uid files
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe `
  --headless --path . --import

# 3. verify: no ERROR lines and exit code 0
echo $LASTEXITCODE
```

### 5.3 Procedure (editor)

Open the project once with the editor; the import runs automatically on first scan:

```powershell
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe --path .
```

Wait until the file-system dock finishes scanning, then close the editor.

### 5.4 Import troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `Cannot open file 'res://.godot/imported/…fontdata'` | Import cache missing or stale | Re-run `--headless --path . --import` |
| Fonts render as fallback | `.fnt` never imported | Same as above; confirm the `.import` file exists next to the `.fnt` |
| No music/SFX | `.wav`/`.mp3` not imported | Same as above |
| Cinematic does not play | `.ogv` missing or renamed | Keep `assets/video/logo_1920_1080_pg.ogv`; the fallback narrative plays otherwise |
| Import hangs | Asset scan on a slow disk | Re-run; the scan is idempotent |

---

## 6. Running the game

```powershell
# bundled launcher (uses godot_bin\Godot_v4.7.2-stable_mono_win64\...)
.\play.bat

# direct launch
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe --path .

# headless smoke test (no window, 600 frames)
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe `
  --headless --path . --quit-after 600

# re-enable engine diagnostics for a single run
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe `
  --path . --verbose
```

### 6.1 Control reference

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Smart jump | `Space` / `W` / `↑` | `A` | tap anywhere |
| Monkey jump | `A` / `←` | `X` | tap left half |
| Pig jump | `D` / `→` / `↓` | `B` | tap right half |
| Pause / resume | `P` / `Esc` | `Back` | pause button |
| Start (Settings) | `Enter` | `Start` | settings button |
| Store | `S` | `LB` | store button |
| Settings | `O` | `Y` | settings button |
| Use wings | `E` | `RT` | wings button |
| Replay (game over) | `R` | `A` | replay button |
| Navigate menus | arrows / `WASD` | `D-pad` | tap |

Rebindable actions (`Settings → Controls`): monkey jump, pig jump, smart jump, pause, store, settings. `Start`, `Esc`, `F1`–`F3` and `F11` are fixed system inputs.

---

## 7. Portable executable: operational fidelity

### 7.1 Export preset (Windows x86-64)

`export_presets.cfg` is not versioned. Configure the Windows export preset in the editor with the following parameters:

| Field | Value |
|---|---|
| Preset name | `Windows Desktop` |
| Binary format | Single executable, embedded `.pck` |
| Architecture | `x86_64` |
| Renderer | `gl_compatibility` |
| Embed PCK | `true` |
| Script mode | .NET assembly |
| Include filter | `assets/*` |
| Exclude filter | `docs/*`, `*.uid`, `*.ipa` |

### 7.2 Export command

```powershell
godot_bin\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe `
  --headless --path . --export-release "Windows Desktop" "build/win64/BabyMonkey.exe"
```

### 7.3 Portable layout

```
build/win64/
├── BabyMonkey.exe                    application + embedded .pck
├── BabyMonkey.dll                    managed assembly
├── BabyMonkey.runtimeconfig.json     .NET host configuration
└── data_BabyMonkey_windows_x86_64/   bundled .NET runtime (self-contained export)
```

| Deployment property | Status |
|---|---|
| Installation required | No |
| Registry / system-wide writes | None |
| Administrator elevation | Not required |
| Working-directory dependency | None (`res://` embedded in the executable) |
| Network access for gameplay | None |
| Engine branding in the build | Suppressed (splash disabled, title enforced at runtime) |
| Uninstall | Delete the folder and the `user://` data directory |

### 7.4 Fidelity on modern hardware

| Area | Behaviour |
|---|---|
| Resolution independence | 1920 × 1080 viewport, `canvas_items` stretch, `expand` aspect; logical playfield stays 480 × 320 |
| HiDPI / 4K | `LinearWithMipmapsAnisotropic` filtering plus the sprite upscale shader keeps the original art stable at 2160p |
| Ultrawide | 2560 × 1080 and 3440 × 1440 presets; extra width expands the parallax field instead of stretching sprites |
| Aspect handling | `expand` — no letterboxing, no crop of the playfield |
| Window modes | Borderless (default, mouse confined while playing) and Windowed (minimum 640 × 360) |
| Frame pacing | Fixed 60 Hz simulation sub-steps independent of render rate; caps at 60/120/144/180/240 or uncapped |
| Tearing | VSync on by default, toggleable |
| Adaptive load | Quality tiers Low/Medium/High adjust particle budget, parallax layers and texture filtering |
| Input latency | Latched press/release with deferred release, so single-frame taps register |
| Gamepad | Hot-plug detection across devices 0–3; glyphs switch automatically to controller prompts |
| Touch | On-screen pause/settings buttons appear only when a touchscreen is reported |
| Determinism | 50 ms delta clamp, 120-frame rollback buffer, no dependence on wall-clock for physics |
| Audio continuity | Stream-pause based state preservation across pause, settings and window focus changes |

### 7.5 Runtime data location

| Platform | Path |
|---|---|
| Windows | `%APPDATA%\Godot\app_userdata\Baby Monkey (Going Backwards on a Pig)\` |

Files written: `save_data.json` (progress), `config.json` (bindings + video/audio settings). Both are written atomically (temp file + replace) and validated on load.

---

## 8. Repository layout

```
baby/
├── project.godot              engine configuration (branding, window, debug flags)
├── Main.tscn                  entry scene (single Node2D with Scripts/Main.cs)
├── BabyMonkey.csproj          MSBuild project (Godot.NET.Sdk 4.7.2, net8.0)
├── play.bat                   launcher
├── app_icon.png               application icon (ident plate + window icon)
├── Scripts/                   all C# source
│   ├── Main.cs                state machine, input routing, rendering, UI screens
│   ├── AssetManager.cs        asset discovery, audio players, music state
│   ├── Hero.cs                monkey + pig physics, animation, particles
│   ├── LevelManager.cs        procedural level, pickups, obstacles, parallax
│   ├── Core/                  GameIdentity, IntroSequence, session, account, leaderboard,
│   │                          clock, combo, missions, replay, snapshots, pooling, telemetry
│   ├── Content/               Kata parsers, catalogs, quality profile, seasonal resolver
│   ├── Entities/              FSM, behaviour tree
│   ├── Physics/               spatial grid
│   ├── Platform/              input config/router/device tracker, virtual input, platform services
│   ├── Rendering/             camera, canvas proxies, upscale material
│   ├── UI/                    glyph dictionary, UI manager, screens
│   ├── Debug/                 overlay, parser auditor
│   └── Tools/                 asset auditor, pipeline runner, audio/texture tools
├── assets/                    original content (Kata data, atlases, audio, fonts)
│   └── video/logo_1920_1080_pg.ogv   the only cinematic in the build
├── docs/
│   ├── ARCHITECTURE.md        subsystem map
│   ├── audit/                 parser audit reports
│   └── legacy/                320 × 480 original ident (`.gdignore`d, excluded from build)
├── .gitignore                 build/cache/decompilation exclusions
└── README.md                  this document
```

---

## 9. Configuration and save schema

### 9.1 `config.json`

| Key | Default | Range / values |
|---|---|---|
| `primary_jump_key` | `Space` | any `Key` enum name |
| `monkey_jump_key` | `A` | any `Key` enum name |
| `pig_jump_key` | `D` | any `Key` enum name |
| `pause_key` | `P` | any `Key` enum name |
| `store_key` | `S` | any `Key` enum name |
| `settings_key` | `O` | any `Key` enum name |
| `start_key` | `Enter` | any `Key` except `Escape`/`Tab`/`Backspace` |
| `alternate_jump_keys` | `["Up","W"]` | list of `Key` names |
| `display_mode` | `Borderless` | `Borderless`, `Windowed` |
| `resolution_width` / `resolution_height` | `1920` / `1080` | 640–7680 × 360–4320 |
| `frame_rate_limit` | `0` | `0`, `60`, `120`, `144`, `180`, `240` |
| `vsync_enabled` | `true` | bool |
| `graphics_tier` | `High` | `Low`, `Medium`, `High` |
| `particles_enabled` | `true` | bool |
| `full_parallax` | `true` | bool |
| `texture_filter` | `HighQuality` | `HighQuality`, `Standard`, `Nearest` |
| `show_telemetry_overlay` | `false` | bool |
| `sound_muted` | `false` | bool |
| `tutorial_enabled` | `true` | bool |

### 9.2 `save_data.json` (v4)

| Key | Type | Meaning |
|---|---|---|
| `version` | int | `4` |
| `high_score` | int | best run score |
| `total_coins` | int | Monkey Bucks wallet |
| `total_bananas` | int | lifetime bananas |
| `wings_count` | int | angel wings inventory |
| `record_streak` | int | best streak |
| `equipped_costume` | string | active costume id |
| `unlocked_costumes` | string[] | owned costume ids |

---

## 10. Known limitations

| Area | Limitation |
|---|---|
| Platform support | Currently configured and verified exclusively for Windows x86-64 |
| Video codec | Godot core decodes Ogg Theora only; the ident is Theora/Vorbis, not H.264 |
| Online services | No OpenFeint / Game Center / TapJoy / Facebook; accounts and leaderboards are local |
| Replays | Run recording exists (`ReplayRecorder`); there is no replay playback UI |
| Parser coverage | Kata behaviours implemented natively by the original binary (ads, store dialogs, social overlays) are ignored, not emulated |
| Touch overlay | Shown only when the platform reports a touchscreen |

---

## 11. Credits and legal status

### 11.1 Original work

| Role | Credit |
|---|---|
| Original game design, art, audio, level design | **Kihon** — identified by the bundle identifier `com.kihon.babymonkey` and by the in-game credits screen (`Credits.kfab`, `kbmKihonButton`) |
| Original engine | **Kata** (Kihon in-house engine; behaviour classes `KataCC*`, `kbm*`) |
| Original release | *Baby Monkey (Going Backwards on a Pig)*, iOS, 2011 |

All original artwork, audio, text, level layouts and game design remain the property of their respective rights holders. This port claims no ownership over them.

### 11.2 Port and tooling

| Component | Credit / licence |
|---|---|
| Native port (C# re-implementation) | This repository |
| Engine and runtime | [Godot Engine](https://godotengine.org) 4.7.2 (MIT) |
| Managed runtime | .NET 8 (MIT) |
| Media re-encode | [FFmpeg](https://ffmpeg.org) 8.1.2 (LGPL/GPL) — used offline, not linked |
| Decryption tool used for acquisition | Clutch 2.0.4 (external, not distributed here) |

### 11.3 Legal status

- No original engine binary, no original store backend and no third-party SDK is redistributed or linked.
- Original content is included solely for archival preservation and interoperability research.
- The project is provided as-is, without warranty; no commercial use is granted by this repository.
- Rights holders may request removal of specific content from the repository owner.

---

## 12. Validation log

Executed against this working tree (Windows x86-64, .NET SDK 11.0.100 targeting `net8.0`,
Godot `4.7.2.stable.mono`):

| Check | Command | Result |
|---|---|---|
| Compile | `dotnet build BabyMonkey.csproj -t:Rebuild` | 0 warnings, 0 errors |
| Assembly contents | metadata scan of `BabyMonkey.dll` | `IntroSequence`, `GameIdentity`, `StartKey`, `PauseAllAudio`, `ResumeAllAudio`, `GetStartHint`, `GetBindingLabel`, `FindActiveGamepad` present |
| Asset import | `--headless --path . --import` | 0 errors |
| Runtime boot | `--headless --path . --quit-after 600` | exit 0, 0 errors |
| Boot log | `[Info] [Intro]` / `[Info] [Main]` | `Studio ident cinematic stream resolved` / `Initialized with Season: Christmas, Costume: default, Quality: High` |
| Cinematic | `ffprobe assets/video/logo_1920_1080_pg.ogv` | theora 1920×1080 @ 30 fps, 6.80 s + vorbis 48 kHz |
| Versioned residue | `git ls-files` | 0 tracked `*~` files |
| Ignore rules | `git check-ignore --no-index` | `*~`, `save_data.json`, `*.uid`, `dump/`, `tools/`, `godot_bin/`, `.godot/` matched |
| Hardcoded prompts | source sweep outside `GlyphDictionary` | 0 remaining |

---

## 13. Restoration changelog

| # | Change | Files |
|---|---|---|
| 1 | Engine branding suppressed (boot splash off, boot colour matched), official window title enforced at runtime, debug stdout flags disabled | `project.godot`, `Scripts/Core/GameIdentity.cs`, `Scripts/Main.cs` |
| 2 | Legacy intro restored: studio ident cinematic (1920 × 1080 Theora) plus the 22-frame narrative fallback, skip on any input, aspect-correct letterboxing | `Scripts/Core/IntroSequence.cs`, `assets/video/logo_1920_1080_pg.ogv`, `docs/legacy/` |
| 3 | Input abstraction: `Start` mapped exclusively to the Settings hierarchy during gameplay, gamepad device class added, glyph dictionary replacing all hardcoded prompts, binding-aware prompt cache, `Start` reserved from rebinding | `Scripts/Platform/InputBindingConfig.cs`, `Scripts/Platform/InputDeviceContext.cs`, `Scripts/Platform/InputRouter.cs`, `Scripts/Platform/VirtualInput/*`, `Scripts/UI/GlyphDictionary.cs`, `Scripts/Main.cs`, `Scripts/UI/Screens/*` |
| 4 | Audio state preserved across pause, settings and window focus changes (music + 16 SFX streams, stream-pause based) | `Scripts/AssetManager.cs`, `Scripts/Main.cs` |
| 5 | Repository hygiene: production `.gitignore`, 319 decompiler residues untracked, `tools/` (9 345 files) excluded, local save state untracked | `.gitignore`, git index |
| 6 | Technical documentation | `README.md` |
