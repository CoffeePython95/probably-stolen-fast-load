# Fast Load

A Probably Stolen `1.0.1.5` mod that reduces the main-thread save-load freeze
while keeping item icons, layouts, and the menu transition correct.

## Features

- **Fast item UI construction** - during save loading, item UI nodes are
  instantiated directly under their final parent instead of being created under
  a temporary root and immediately reparented. This removes one full UI
  hierarchy operation per node.
- **Deferred item validation** - saved item sprites are resolved during the
  load. The remaining full item validation runs in small batches over the first
  frames after the game is playable, so nested items (storage bays, toolbox
  slots, machine panels) never show `?` placeholders.
- **Skip duplicate preload** - `PlayerStore.PreLoadStore()` deserializes the
  entire save just to read network upgrades, then discards it. Fast Load skips
  that read and applies display-case/fixture upgrades after the real load.
- **Experimental scene preload** - off by default. The 0.2-0.3.x attempt to
  preload `InventoryScene` and swap it with the menu caused stuck loading
  screens and mixed menu/game UI. Leave **Preload the store scene** disabled
  until that path is redesigned; the stable build uses the game's normal
  single-scene load path.

All features can be disabled independently in the game's Mods settings.

## Measured effect

Stable path without scene preloading, an 809-item day-87 save on game `0.46D`,
with all 24 other current mods enabled:

| Metric | Without Fast Load | Fast Load stable |
| --- | ---: | ---: |
| Click -> save loaded (3 runs) | 18.83-19.16 s | 16.54-16.68 s |
| Main-thread freeze (3 runs) | 14.6-14.9 s | 12.0-12.4 s |
| `PlayerStore.LoadGame` | not logged | 5.34-5.39 s |
| Unknown item sprites | - | 0 |

The 2026-11-25 benchmark used the same save copy and the same 24 other mods,
with Fast Load enabled vs disabled; it measured the stable path only (scene
preload off). All runs completed with no exceptions. The relative gain comes
from removing redundant per-item work, which is still the same shape in 1.0.

## Install (players)

1. Build the mod with `build.ps1`, or copy the `dist\FastLoad` folder into:

   ```text
   <game>\Mods\FastLoad
   ```

2. Start the game, open **Mods**, enable/trust **Fast Load**, and restart.

The mod has no declared capabilities and makes no network or file changes of
its own.

## Usage

In the Mods screen:

- **Preload the store scene in the menu (experimental)** - **default off**.
  Do not enable on the stable build; it is the path that caused stuck loading
  screens and mixed UI.
- **Preload delay (seconds)** - only used by the experimental preload.
- **Fast item UI construction** (default on)
- **Skip redundant item validation** (default on)
- **Finish nested validation after load** (default on) - 8 items per frame after
  the first rendered frame.
- **Skip duplicate save preload** (default on)
- **Verbose timing log** (default off) - writes `[FastLoad]` phase and
  deferred-validation progress to `Player.log`.

## Changelog

- **0.4.3** - updated for Probably Stolen `1.0.1.5`. Removed the
  `Harmony.UnpatchAll` teardown patch because the 1.0 mod scanner refuses mods
  that patch Harmony itself. Load-time optimizations are unchanged.
- **0.4.2** - skip Harmony `UnpatchAll` during real application quit. Close time
  with 25 mods drops from ~4.5 s to ~0.57 s; mod `OnDisable` cleanup still runs.
- **0.4.1** - experimental shutdown diagnostic (unconditional unpatch skip);
  superseded by the quit-gated 0.4.2 behavior.
- **0.4.0** - disabled the experimental scene preload by default after reports
  of a stuck loading screen and mixed menu/game state. Stable item-decode,
  validation, and duplicate-preload optimizations remain.
- **0.3.2** - removed the progress bar and percentage, which could freeze during
  the synchronous item decode. The loading screen now shows a stable phase
  message and an explanation that the game is still loading.
- **0.3.1** - starts scene preloading 0.25 s after the menu appears instead of
  1 s, so quick save clicks get more hidden work.
- **0.3.0** - replaced the plain black loading overlay with a proper loading
  screen, progress bar, percentage and phase text. The bar follows preload,
  scene activation and save-decode progress.
- **0.2.0** - added menu scene preloading. The menu scene stays loaded but is
  deactivated after the store scene is ready, avoiding destroyed-object bugs in
  mods such as HologramTrade. Added Fast Load's own persistent loading overlay.
- **0.1.3** - fixed nested items (storage bays, toolbox slots, machine panels)
  showing `?` icons. Nested sprites are resolved during the load; remaining full
  validation runs in small batches after the game becomes playable.
- **0.1.0** - first release: direct-parent UI construction, deferred validation,
  duplicate-preload skip.

## Build from source

```powershell
.\build.ps1 -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen"
.\build.ps1 -GameDir "E:\SteamLibrary\steamapps\common\Probably Stolen" -Install
```

Requires the .NET 8 SDK and the game's managed assemblies.

## Compatibility / caveats

- Targets game `1.0.1.5`. The fast-UI patch is a Harmony transpiler over
  `GameItemElement`'s constructor. If a future game update changes that IL
  pattern, the transpiler finds zero sites and the mod automatically falls back
  to the vanilla construction path; the other optimizations still work.
- If another mod also transpiles the same constructor, the pattern may not
  match; Fast Load logs `fastUiPatch=0` at startup and falls back safely.
- Scene preloading keeps the menu scene in memory but deactivated after the
  store loads. This costs some memory. Disable **Preload the store scene** if
  you need the lowest memory footprint.
- The preload skip re-applies display-case and fixture upgrades immediately
  after `LoadGame`. If a future game version moves those upgrades elsewhere,
  disable that setting.
- Always test a new game version on a copy of a save first.

## License

MIT - see `LICENSE`.
