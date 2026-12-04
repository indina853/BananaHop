# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2026-12-04

### Added
- **Full gamepad support** with automatic family detection (Xbox, PlayStation, Nintendo, generic)
- **Controls & Input Mapping screen** with keyboard/gamepad tabs, per-action rebinding, profile selector (Auto/Xbox/PlayStation/Nintendo), and stick deadzone configuration
- **VirtualInputManager** abstraction layer mapping gamepad buttons/axes/sticks to virtual actions (Confirm, Cancel, Navigate, Jump, Pause, etc.)
- **InputDeviceContext** and **InputRouter** for device-agnostic input handling with keyboard/mouse/gamepad coexistence
- **GamepadProfile** data-driven glyph/label system per controller family
- **GlyphDictionary** unified glyph rendering for keyboard keys and gamepad buttons (A/B/X/Y, LB/RB, LT/RT, D-pad, sticks, Start/Back/Guide)
- **Stick navigation** (left stick + D-pad) for all menus with configurable deadzone
- **RT trigger support** for "Buy Wings" on Game Over screen
- **Mouse cursor auto-hide** when gamepad becomes active device in menus
- **Selector indicators** for focused items: rounded ring for buttons, circular highlight for corner sprites, left accent bar for Pause menu
- **Parallax freeze** when opening Settings/Graphics/Controls from Pause — captures exact scroll positions at pause moment and holds them
- **Settings panel modernization**: larger buttons (30px height, 232px width), better spacing, rounded corners, dual-border, gloss gradient, press pulse glow
- **Controls tab underline** for active tab (modern tab pattern)
- **Row highlights** with rounded corners matching button style
- **DrawCartoonButton** rewrite: rounded rects (triangle fan corners), drop shadow, dual fill (top/bottom), rounded gloss, dual outline, selection pulse halo
- **DrawRoundedRect / DrawRoundedRectOutline / DrawCornerFan / DrawArcStroke** primitives for consistent rounded UI
- **DrawSelectorRing / DrawSelectorCircle / DrawPauseSelectionAccent** selection indicators
- **Continuous UI clock** (`_uiClock`) for smooth animations independent of menu anim timer
- **Export pipeline** targeting `build/win64/BabyMonkey.exe`

### Changed
- **Settings BACK button** moved to bottom-left, circular selector ring
- **Controls BACK button** reduced (28×28), positioned top-left with clearance; content shifted down 16px (title +34, tabs +54, rows +80)
- **Pause menu selection** replaced heavy outline ring with subtle left accent bar + glow
- **Background behavior**: Settings/Graphics/Controls opened from Pause now show frozen parallax frame (exact pause moment) instead of static overlay or live animation
- **IsGameSceneBackground** logic extended to include GraphicsSettings when returning to Pause
- **DrawParallax** and **DrawForegroundGrass** accept optional frozen positions for pause-origin menus
- **FreezeParallaxForPause()** called on direct pause and when opening Settings from Pause
- **Mouse state**: hidden in menus when gamepad is active device; restored on mouse move

### Fixed
- **Device flicker** when using gamepad stick: synthetic key events no longer overwrite active device; stick navigation now marks gamepad as active before dispatch
- **RT trigger** not working on Game Over: added `PollGamepadTriggers()` with edge detection
- **Controls BACK highlight missing** at list end: added circular selector drawn after sprite
- **Settings BACK highlight weak**: replaced sprite scale/brighten with post-draw circular ring
- **Pause MAIN MENU highlight invisible**: added left accent bar drawn after buttons
- **GraphicsSettings background static** when opened from Pause: now shows frozen parallax like other menus
- **Key.Invalid compile error** → replaced with `Key.None` guard
- **DrawCircle signature mismatch** → replaced with `DrawArc` full circle
- **Comment removal** across all modified files per project policy

### Technical Details
- **Input stack**: `VirtualInputManager` → `InputRouter` → `InputDeviceContext` → `Main._Input`/polling
- **Device tracking**: `InputDeviceType` enum (KeyboardMouse, Gamepad) with `CurrentDevice` property
- **Glyph resolution**: `GlyphDictionary.GetGamepadBindingLabel()` / `GetKeyboardBindingLabel()` / `GetControlsPrompt()` / `GetSettingsPrompt()` / `GetPausedPrompt()`
- **Rebind flow**: `RemapAction` enum (8 actions) → `_rebindingActionIndex` → capture via `_Input` → persist via `InputBindingConfig.RemapAction()`
- **Parallax positions**: `_bgXMountains/Hills/Trees/Grass` + `_prevBgX*` for interpolation; `_frozenBgX*` snapshots on pause
- **UI rendering**: Immediate-mode `CanvasItem` via `DrawParallax`, `DrawWorldLayer`, `Draw*Settings*`, `DrawControls*`, `DrawPausedText`, etc.
- **Build**: `dotnet build BabyMonkey.csproj` → Godot 4.7.2 mono export → `build/win64/BabyMonkey.exe`

---

## [1.0.0] - 2026-12-03
### Added
- Initial release: endless runner core, seasonal content, store, costumes, leaderboards, settings (sound/help/credits), pause menu, game over with wings continue