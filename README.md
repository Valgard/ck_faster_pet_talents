# Faster Pet Talents

A Core Keeper mod that lets a pet fill its **entire talent tree** by max level.

Vanilla grants a pet one talent point every two levels — only 5 points by the
level-10 cap, enough for 5 of its 9 talents. This mod grants **one point per
level from level 2** (`clamp(level - 1, 0, 9)`): the same start as vanilla,
accelerating to exactly 9 points at level 10 so every talent can be unlocked.

It also multiplies pet XP gain (from dealt damage) by a configurable factor
(default **3×**), so a pet reaches its level cap — and fills its talent tree —
faster. Pet combat damage and the level-up feedback are untouched; only the
buffered XP is scaled. Both the master switch and the pet-XP multiplier are
live in-game settings: open **Options → Mod settings** to turn the mod on or
off and pick the multiplier (off, 2×, 3×, 5×, 10×, 20×, 50×).

It affects pet talents only — your character's own skill talents are untouched.

## Compatibility

- Personal-use, non-commercial only (Pugstorm EULA).
- Requires CoreLib and Mod Settings Menu — mod.io will prompt you to install
  both when you subscribe.
- Client-and-server mod: in multiplayer, install it on both the client and the
  server.
