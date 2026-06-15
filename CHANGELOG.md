# Changelog

## [0.9.0]

Initial release.

- Pets earn one talent point per level starting at level 2 instead of one
  per two levels, reaching all 9 talents at the level-10 cap (vanilla: 5).
- `clamp(level - 1, 0, 9)` budget formula; pet levelling, level-up feedback,
  and pet damage are unchanged.
