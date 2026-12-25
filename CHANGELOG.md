# Changelog

## 1.1.0

- Documentation only: the README is now a single English document covering features, the full config table, installation and source attribution, and this changelog is English only. No gameplay, config or behaviour changes.

## 1.0.1

- Filter handling now scales **only the TZP share** of `drunknessFilter.weight`: the plugin mirrors vanilla's own weight curve and subtracts just the part the drunkness curve contributed, so weight stacked on the same volume by other systems is preserved instead of being flattened together with the TZP blur.
- New `[Visual] Clear Other Filters` (default off): off keeps every non-TZP screen effect exactly vanilla; on additionally wipes fear, flashbang, poison, cadaver bloom and underwater while a drunk effect is on you.
- Damage feedback itself (HUD `CriticalHit` / `SmallHit` animation, visor cracks, camera shake) is not a post-processing filter and is never modified.

## 1.0.0

- Initial release as **Best TZP** (GUID `best.tzp`).
- Scales the `HUDManager.drunknessFilter` post-processing weight with a configurable `Blur Strength` (0 = fully clear, 1 = vanilla).
- Adds a `Gas Overlay` multiplier for the green gas overlay shown while inhaling TZP.
- Adds a `Language` option (`en` / `ch`, default `en`) that switches the on-screen HUD labels only; every config key and description stays English.
- Adds an effect timer HUD at the top centre: remaining seconds, `INHALING` state and an intensity bar that turns amber below 25%. Size, position and the bar are configurable under `[HUD]`.
- The HUD hides itself as soon as the effect is over (residual drunkness below 3%, or less than 0.4 s of effect left), so the vanilla exponential tail no longer leaves it stuck on screen.
- Adds a colour-coded drunkness tag left of the timer (`FAINT` → `BUZZED` → `DRUNK` → `WASTED` → `MAXED`) with a live percentage; follows `Language` for the Chinese labels.
- Adds `[Other]`: `Enable Voice Pitch` keys off the drunk effect itself, not the TZP item, so any source that raises drunkness pitches voices too. It follows the curve continuously (no hard 0.15 cut-off), keeps the pitch-shifter effect enabled while a voice is pitched, and is scaled by `Voice Pitch Strength` (1 = vanilla).
- Re-asserts the drunk voice pitch every frame after the vanilla mixer write, so the effect still applies in modded lobbies with more than four voice channels.
- Client-side only; movement speed and `drunkness` itself are untouched by the blur patch.
