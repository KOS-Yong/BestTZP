# Best TZP

A client-side BepInEx plugin for **Lethal Company** that keeps the fun part of TZP-Inhalant (the speed buff and the drunk voice pitch) but tones down what makes it unplayable: the blur, the depth of field, the chromatic aberration and the green gas overlay.

- Plugin GUID: `best.tzp`
- Target: Lethal Company **v81**, BepInEx **5.4.2100**
- Config file: `BepInEx/config/best.tzp.cfg`
- Companion plugin (Chinese config page): [`BestTZP_Chinese`](https://github.com/KOS-Yong/BestTZP/tree/main/src/BestTZP_Chinese)
- Source code: <https://github.com/KOS-Yong/BestTZP>

## What it does

**Screen filter.** When TZP is active, `HUDManager.SetScreenFilters()` writes `drunknessFilter.weight` from the vanilla drunkness curve. The plugin re-evaluates the same vanilla curve, keeps only a configurable share of it (`Blur Strength`) and writes that back — so the blur, DoF and chromatic aberration fade out while the speed buff, the camera feel and `drunkness` itself are untouched. Weight that other systems stack on the same volume is preserved instead of being flattened along with the TZP part.

**Gas overlay.** The green screen tint is driven by `gasImageAlpha.alpha = weight * 1.5`. The plugin recomputes it from the reduced weight times `Gas Overlay`, so the overlay fades with the blur instead of staying at full strength.

**Optional filter wipe.** `[Visual] Clear Other Filters` (default **off**) additionally zeroes fear, flashbang, poison, cadaver bloom and underwater filters while a drunk effect is on you. Damage feedback (HUD hit animation, visor cracks, camera shake) is not a post-processing filter and is never touched by either setting.

**Effect timer HUD.** A top-centre panel shows the remaining seconds, an `INHALING` state, an intensity bar that turns amber below 25%, and a colour-coded drunkness tag (`FAINT` → `BUZZED` → `DRUNK` → `WASTED` → `MAXED`) with a live percentage. It hides itself as soon as the effect is over, so the vanilla exponential tail no longer leaves it stuck on screen.

**Drunk voice pitch.** Vanilla only pitches voices through the `PlayerPitch0..3` mixer parameters written by `SoundManager.SetPlayerVoiceFilters()`, and several situations mute it. The plugin re-asserts the pitch target every frame after the vanilla write, follows the drunkness curve continuously (no hard cut-off), keys off the drunk effect itself rather than the TZP item, keeps the pitch-shifter effect enabled while a voice is pitched, and scales the result with `Voice Pitch Strength`.

Everything is client-side: no network traffic, no gameplay values, and other players cannot tell whether you run it.

## Configuration

| Section | Key | Default | Meaning |
| --- | --- | --- | --- |
| `General` | `Language` | `en` | HUD text language (`en` / `ch`). Config keys, sections and descriptions stay English by design. |
| `Visual` | `Blur Strength` | `0.2` | Share of the vanilla TZP blur to keep: `0` = fully clear, `1` = vanilla. |
| `Visual` | `Gas Overlay` | `0.4` | Multiplier for the green gas overlay. |
| `Visual` | `Clear Other Filters` | `false` | Also wipe the other post-processing filters while drunk. |
| `HUD` | `Show Effect Timer` | `true` | Show the panel while the effect is active. |
| `HUD` | `UI Scale` | `1` | Panel size (`0.4` – `2.5`). |
| `HUD` | `Position X Percent` | `50` | Horizontal centre, percent of screen width. |
| `HUD` | `Position Y Percent` | `2.5` | Distance from the top, percent of screen height. |
| `HUD` | `Show Progress Bar` | `true` | Intensity bar under the timer. |
| `HUD` | `Show Level Tag` | `true` | Drunkness tag with percentage. |
| `Other` | `Enable Voice Pitch` | `true` | Apply the drunk voice pitch. |
| `Other` | `Voice Pitch Strength` | `1` | Pitch multiplier (`0` – `2.5`). |

Editing the `.cfg` while the game runs is supported: the file timestamp is polled and the config is reloaded.

## Build

Requirements: .NET SDK 8+, Lethal Company installed (for `Assembly-CSharp.dll` and the Unity modules) and BepInEx 5 in the same install (for `BepInEx.dll` and `0Harmony.dll`).

Repositories never contain game or mod DLLs. Point the build at your own install:

```powershell
# defaults to D:\Steam\steamapps\common\Lethal Company
$env:LETHAL_GAME_DIR  = "E:\Steam\steamapps\common\Lethal Company"
# where BepInEx.dll and 0Harmony.dll live
$env:BEPINEX_CORE     = "E:\Steam\steamapps\common\Lethal Company\BepInEx\core"

dotnet build src\BestTZP\BestTZP.csproj -c Release
dotnet build src\BestTZP_Chinese\BestTZP_Chinese.csproj -c Release
```

The same values can be passed per build, e.g. `-p:BepInExCore="D:\...\BepInEx\core"`.

Drop the resulting `BestTZP.dll` into `BepInEx\plugins\BestTZP\` and `BestTZP_Chinese.dll` into `BepInEx\plugins\BestTZP_Chinese\`.

## Chinese config page

`src/BestTZP_Chinese` is a separate plugin (`best.tzp.chinese`). It hooks `LethalConfig.MonoBehaviours.ConfigList.LoadConfigsForMod` through reflection and rewrites the `BaseOptions.Section / Name / Description` display fields with Chinese text before the panel is built. It writes nothing to disk and never changes gameplay values. It has no hard dependency: without LethalConfig there is simply no panel to translate, and the plugin only leaves a line in the log.

## Status

Released as **1.1.0** (a documentation release: behaviour is identical to 1.0.1). The source in this repository was reconstructed from the released 1.0.1 binaries (decompiled with ILSpy and cleaned up) so that it builds to the same behaviour; the code was originally written with AI assistance and reviewed line by line against LethalConfig 1.4.6 and the v81 game assemblies.

Feedback: QQ group **1135347402**.
