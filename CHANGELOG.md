# Changelog

## [1.1.0]

- **In-game settings** under Options -> Mod Settings (via the Mod Settings Menu
  framework): switch the whole mod on/off and pick the pet-XP multiplier
  (off, 2x, 3x, 5x, 10x, 20x, 50x) live.
- Now requires the **Mod Settings Menu** mod and CoreLib, which host the settings.

## [1.0.0]

First stable release — pets fill their whole talent tree by max level and
reach that cap faster.

- Added an XP-gain multiplier (default 3×) applied to pet damage XP, so pets
  reach higher levels — and unlock their talents — faster. Set `xpMultiplier`
  in ModConfig to 1.0 to disable. The talent budget is unchanged and the pet
  max level is still respected.

## [0.9.0]

Initial release.

- Pets earn one talent point per level starting at level 2 instead of one
  per two levels, reaching all 9 talents at the level-10 cap (vanilla: 5).
- `clamp(level - 1, 0, 9)` budget formula; pet levelling, level-up feedback,
  and pet damage are unchanged.
