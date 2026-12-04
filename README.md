# Baby Monkey (Going Backwards on a Pig)

**A native Windows reconstruction of the 2011 iOS endless runner — rebuilt from scratch in C# on Godot 4.7.**

No emulator, no original engine binary, no external dependencies. One executable, one folder, no installation.

---

## Objective

Keep a mobile game from 2011 playable on hardware that exists today.

The original shipped for iOS 4.3 on 32-bit ARM. That platform is gone: the store listing is gone, the binary will not run on a modern device, and the engine it was built on was never released outside the studio. This project re-implements the game natively for Windows x64, reproducing the gameplay, the content and the feel without emulation.

Concretely: **60 C# files, ~17,300 lines**, driving 690 original art and data assets, rendering at 1080p and above from a 480 × 320 source.

---

## Mission

Preservation, not remastering.

1. **Faithful behaviour.** Physics, timing, scoring, combo tiers, missions and seasonal themes follow the original rules — including the fixed simulation tick the original depended on.
2. **Original content untouched.** The art, audio and level data are the shipped originals, not recreations. Nothing is redrawn or re-recorded.
3. **Honest documentation.** Where the reconstruction had to guess, the repository says so — see [`docs/AUDIT_REPORT.md`](docs/AUDIT_REPORT.md).
4. **Runs forever.** A single portable executable with the runtime and assets embedded, so the game does not depend on a store, a service or a specific machine being online.

---

## Difficulties

What made this project hard, and what it cost.

| # | Problem | Why it was hard |
|---|---|---|
| 1 | **No source code** | The original engine (Kata, in-house) was never released. Only compiled 32-bit ARM binaries existed, so every system — physics, spawning, scoring, audio, UI — had to be re-implemented in C# by observing behaviour and measuring results. |
| 2 | **Undocumented asset formats** | The game stores its world in `.kfab`, `.kscene`, `.kss`, `.kata` and `.kparticle` files: hybrid binary/plist containers with no specification. Each one needed its own parser. Startup parses **472 prefab files, 37 sprite atlases, 18 fonts and 76 audio streams**. |
| 3 | **Sprite atlas reconstruction** | Frames are trimmed and sometimes rotated, with per-frame source offsets and colour rects. Every frame has to be rebuilt out of the atlas at load time, correct to the pixel, or the art tears. |
| 4 | **Frame-exact physics** | The original ran on a fixed tick. Jump feel depends on that: variable-rate physics makes the same input produce different arcs. Reproduced with a deterministic 60 Hz clock, sub-step interpolation, coyote time, input buffering and a 120-frame rollback buffer. |
| 5 | **Resolution independence** | 480 × 320 source art on 1080p, 1440p and ultrawide displays without stretching or cropping the playfield — solved with `canvas_items` stretch plus a runtime Catmull-Rom upscale shader, and a logical playfield that stays 480 × 320 regardless of window size. |
| 6 | **Packed-build asset loading** | Godot cannot enumerate a packed archive through `System.IO`, and imported resources exist inside it only as `.import` sidecars. Asset discovery had to move onto `DirAccess`/`FileAccess`, and atlas images onto `ResourceLoader`. This was the difference between a working build and one that booted with no fonts, no audio and no sprites. |
| 7 | **Silent export failures** | Godot's .NET exporter ships an engine-only executable if the project has no `.sln`, with no error at export time. The result launches and immediately dies with an access violation. Two separate crash classes had to be traced before the build was trustworthy. |

---

## Playing

**Requirements** — Windows 10/11 x64 · OpenGL 3.3 or newer · ~200 MB of disk.

Download the release archive, extract it anywhere, run `BabyMonkey.exe`. Nothing is installed, nothing is written to the registry, no administrator rights are needed, and the .NET runtime travels inside the executable. The folder can live on a USB stick.

Progress is stored in `%APPDATA%\BabyMonkey\` — outside the game folder, so updating the executable never touches your save.

| Action | Keyboard | Gamepad |
|---|---|---|
| Smart jump | `Space` / `W` / `↑` | `A` (Xbox) · `✕` (PS) · `B` (Switch) |
| Monkey jump | `A` / `←` | `X` (Xbox) · `□` (PS) · `Y` (Switch) |
| Pig jump | `D` / `→` / `↓` | `B` (Xbox) · `◯` (PS) · `A` (Switch) |
| Pause / back | `P` / `Esc` | `Start` / `Back` |
| Store · Settings · Fullscreen | `S` · `O` · `F11` | `LB` · `Y` |
| Menu navigation | arrows / `WASD` | D-pad · left stick |

Gamepads are auto-detected (Xbox, PlayStation, Nintendo Switch, and any SDL-compatible
controller). Godot normalizes every pad to the Xbox button layout, so only the on-screen
glyph labels differ per family — the Nintendo A/B and X/Y labels are swapped to match the
physical buttons.

Every control is rebindable in *Settings → Controls*. Use `Q` / `E` (or the shoulder
buttons) to switch between the **Keyboard** and **Gamepad** tabs, select a row and press
confirm to rebind, and `R` to reset the active tab to defaults. The Gamepad tab also exposes
a **Gamepad Profile** selector (Auto / Xbox / PlayStation / Switch, controlling only the
displayed glyphs) and a **Stick Deadzone** slider. Rebinding a button that is already in use
swaps the two bindings so no two actions share one physical button.

The seasonal theme follows the system clock (October = Halloween, December = Christmas);
`F2` cycles it on demand.


---

## Building

Requires the .NET 8 SDK and **Godot 4.7.2 Mono** (with its export templates installed).

```powershell
dotnet build BabyMonkey.sln -c Release
godot --headless --path . --import
godot --headless --path . --export-release "Windows Desktop" build/win64/BabyMonkey.exe
```

The export preset is versioned in `export_presets.cfg`. Keep `BabyMonkey.sln` — without it the managed payload is silently omitted from the executable.

---

## Credits

This port exists because of the people who made the original. Everything here is a reconstruction wrapped around their work.

| Role | Credit |
|---|---|
| Original game design, art, animation, audio, level design | **Kihon** |
| Original engine | **Kata** — Kihon's in-house engine (`KataCC*` behaviour classes) |
| Original release | *Baby Monkey (Going Backwards on a Pig)*, iPhone / iOS, 2011 · bundle identifier `com.kihon.babymonkey` |

**On the original team.** The individual credits for the people who built the iPhone game are preserved inside the game itself: the original credits screen ships untouched in this repository as `assets/menus/Credits.kfab` and is rendered in-game under **Settings → Credits**. Any credit for the original work belongs to those people and to Kihon. This repository only re-implements the runtime around their content.

| Component | Credit / licence |
|---|---|
| Native port (C# re-implementation) | This repository |
| Engine and runtime | [Godot Engine](https://godotengine.org) 4.7.2 — MIT |
| Managed runtime | .NET 8 — MIT |

---

## Legal status

- No original engine binary, store backend or third-party SDK is redistributed or linked here.
- All original artwork, audio, text, level layouts and game design remain the property of their respective rights holders. This project claims no ownership over them.
- Original content is included solely for archival preservation and interoperability research.
- Provided as-is, without warranty. No commercial use is granted by this repository.
- Rights holders may request removal of specific content from the repository owner.

The port's source code is released under the **MIT license** — see [`LICENSE`](LICENSE). That grant covers the code only; the original game content in `assets/` is excluded from it, as detailed in [`NOTICE`](NOTICE).
