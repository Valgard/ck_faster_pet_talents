# Faster Pet Talents

A Core Keeper mod that lets a pet fill its **entire talent tree** by max level.

Vanilla grants a pet one talent point every two levels — only 5 points by the
level-10 cap, enough for 5 of its 9 talents. This mod grants **one point per
level from level 2** (`clamp(level - 1, 0, 9)`): the same start as vanilla,
accelerating to exactly 9 points at level 10 so every talent can be unlocked.

It also multiplies pet XP gain (from dealt damage) by a configurable factor
(default **3×**), so a pet reaches its level cap — and fills its talent tree —
faster. Pet combat damage and the level-up feedback are untouched; only the
buffered XP is scaled. There is no runtime config file (the sandbox blocks
file I/O) — edit `xpMultiplier` (and `talentCount`) in
`unity/FasterPetTalents/ModConfig.cs` and rebuild; `xpMultiplier = 1.0`
disables the boost.

This is the pet-side companion to the **Faster Talents** mod (which does the
same for the player's skill talents).

## Compatibility

- Personal-use, non-commercial only (Pugstorm EULA).
- Client-and-server mod; no dependencies.

## Build & install

See the shared build/install docs in the parent `core_keeper/` project
(`../utils/build.sh`, `../utils/upload.sh`).
