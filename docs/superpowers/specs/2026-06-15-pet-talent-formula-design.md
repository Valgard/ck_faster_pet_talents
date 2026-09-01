# Faster Pet Talents — Design

**Date:** 2026-06-15 **Status:** Approved (brainstorm complete; ready for
implementation plan)

## Summary

`faster-pet-talents` is the pet-side analogue of the existing `faster-talents`
mod. Where `faster-talents` accelerates the *player's* talent-point curve,
this mod accelerates the *pet's* talent-point curve so that a pet can fill its
entire talent tree by the time it reaches max level — mirroring the "unlock
everything" feel of the AllSkills mod, but as a *faster curve* rather than an
instant unlock.

## Background — how pet talents work (from the 1.2.1.4 decompile)

Pet talents differ structurally from player talents:

- **Storage is ECS/DOTS.** A pet's spent talents live in a `PetTalentBuffer`
  (`InternalBufferCapacity(9)`) attached via the pet's inventory aux data.
  Each of the 9 talents costs exactly **1 point** (the point value is binary:
  `HasTalent` == `points > 0`).
- **The point *budget* is computed in managed code.** The static helper
  `PetExtensions` (in `Pug.Other`) owns the curve:

  ```csharp
  public static int GetTotalTalentPoints(int currentXp)
      => (int)math.floor((float)GetLevelFromXP(currentXp) / 2f);

  public static int GetAvailableTalentPoints(int currentXp, ContainedObjectsBuffer containedPetObject)
      => GetTotalTalentPoints(currentXp) - GetSpentTalentPoints(containedPetObject);
  ```

  `PetExtensions.maxLevel == 10`, so vanilla grants `floor(10/2) == 5` points —
  enough for only 5 of the 9 talents.
- **The talent tree is 3 rows of 3.** The UI gate `PetTalentUIElement.CanPlacePoints()`
  unlocks row `talentIndex / 3` only once `spentTalentPoints >= rowIndex`. With
  9 points and top-down spending this is always satisfiable, so it needs no
  special handling.
- **The authoritative write does NOT validate the budget.** The server command
  `InventoryUtility.SetPetTalentPoints(...)` writes `buffer[talentIndex].points`
  directly with no available-points check. The *only* budget enforcement is the
  client-side UI (`CanPlacePoints()` → `GetTotalTalentPoints`; the available
  count display → `GetAvailableTalentPoints`). Raising the budget the UI sees is
  therefore sufficient — the server trusts the client.

This makes the mod **simpler** than `faster-talents`:

- **No Burst handling.** `PetExtensions` is a plain managed static class and all
  callers are managed UI code, so no `BurstDisabler` is needed.
- **No popup / SFX re-sync.** The pet level-up feedback (`GainTalentEffect` puff,
  "PetLeveledUp" chat line, `successTone`) in `Pet.UpdateLevel()` is driven by
  the pet's *level*, not by talent-point grants. Changing the points-per-level
  curve leaves that feedback correct automatically.

## Formula

```
pointsAtLevel(level) = clamp(level - 1, 0, talentCount)
```

with `talentCount = 9`.

| Pet level | Vanilla `floor(level/2)` | This mod `level - 1` |
|-----------|--------------------------|----------------------|
| 1 (fresh hatch) | 0 | 0 |
| 2 | 1 | 1 |
| 3 | 1 | 2 |
| …  | … | … |
| 10 (max) | 5 | 9 |

Design rationale:

- **Level 1 grants 0 points** — pets are level 1 immediately after hatching, so
  the first point should not appear until they have actually levelled.
- **First grant at level 2** preserves vanilla's start level (`floor(2/2) == 1`,
  `floor(1/2) == 0`); the mod only accelerates *after* that — "faster", not
  "instant".
- **Levels 2..10 are exactly 9 levels**, so `level - 1` reaches exactly 9 at max
  level: all 9 talents fillable, with no leftover.
- The `clamp(..., talentCount)` upper bound is **redundant at the current
  `maxLevel = 10`** (`level - 1 <= 9` always) but is kept as forward-protection:
  if a future Core Keeper update raises the pet max level, the cap prevents an
  un-spendable "phantom" point from appearing in the UI.

## Patch targets

A single Harmony patch class with two prefixes, both gated on `ModConfig.enabled`
(returning `true` = run original when disabled):

1. **Primary — `PetExtensions.GetTotalTalentPoints(int currentXp)`**
   Prefix computes `pointsAtLevel(GetLevelFromXP(currentXp))`, sets `__result`,
   returns `false`. This is the single source of truth: it feeds both the click
   gate (`CanPlacePoints`) and — transitively — the available-count display.

2. **Defensive — `PetExtensions.GetAvailableTalentPoints(int currentXp,
   ContainedObjectsBuffer)`** Prefix sets `__result =
   pointsAtLevel(GetLevelFromXP(currentXp)) -
   PetExtensions.GetSpentTalentPoints(containedPetObject)`, returns `false`.
   This guards the display path against the JIT inlining the tiny
   `GetTotalTalentPoints` into `GetAvailableTalentPoints` (a known Harmony
   pitfall). `GetLevelFromXP` and `GetSpentTalentPoints` are not patched and are
   called as-is.

`GetLevelFromXP` (and thus the pet's damage scaling via `GetDamage`) is **not**
touched — only the talent-point budget changes, not levelling or combat.

## Configuration

Mirrors the `faster-talents` `ModConfig` singleton. The RoslynCSharp sandbox
blocks `System.IO`, so values are hardcoded constants (no runtime `config.json`);
the singleton shape is kept so a future config loader could drop in without
touching the patch class.

- `enabled = true` — master switch; `false` makes every prefix fall through to
  vanilla.
- `talentCount = 9` — the budget cap (matches the game's hardcoded
  `PetTalentBuffer` capacity); forward-protection only.

A shared helper `PointsAtLevel(int level)` on `ModConfig` (analogous to
`FasterTalents.ModConfig.TalentPointsAtLevel`) is the single formula both
prefixes call.

## Mod identity & structure

Three-level naming (repo / namespace / display name must agree):

- Repo: `faster-pet-talents`
- Namespace: `FasterPetTalents`
- DisplayName: `Faster Pet Talents`

`.envrc` identity (inherits the shared parent `core_keeper/.envrc`):

- `MOD_NAME=FasterPetTalents`
- `MOD_NAME_ID=faster-pet-talents`
- `MOD_SUMMARY` — one-line summary (e.g. "Pets fill their whole talent tree by
  max level — one talent point per level from level 2.")
- `FAKE_MOD_ID=9999994` — next free fake ID (9999995–9999999 are taken by the
  existing five mods)
- `MOD_INSTALL_PATH="$HOME/Library/Caches/faster-pet-talents-build/"`
- `MOD_REPO_ROOT="$PWD"`
- `CK_GAME_VERSION` — current game build (decided at scaffold time; not pinned
  unless a regression demands it)

File layout mirrors `faster-talents` (the proven sibling):

```
unity/FasterPetTalents.asset                       # ModBuilderSettings
unity/FasterPetTalents/FasterPetTalents.asmdef
unity/FasterPetTalents/FasterPetTalentsMod.cs      # IMod bootstrap (lifecycle no-ops + Init log)
unity/FasterPetTalents/ModConfig.cs                # singleton + PointsAtLevel()
unity/FasterPetTalents/PetTalentPointFormulaPatch.cs   # two Harmony prefixes
unity/FasterPetTalents/Editor/FasterPetTalents.Editor.asmdef
unity/FasterPetTalents/Editor/FasterPetTalents_modio.asset   # created on first publish
CHANGELOG.md  README.md  CLAUDE.md  .envrc  .envrc.example  .gitignore
```

The shared `utils/` build/publish scripts and editor helpers are symlinked in by
`link.sh` exactly as for every other mod.

## Explicitly out of scope (YAGNI)

- No tiered formula (the player mod's two-tier curve is overkill for a 10-level,
  9-talent tree).
- No raising of pet `maxLevel`.
- No localisation (`faster-talents` ships none).
- No `BurstDisabler`, no popup/SFX re-timing (see Background).
- No `ranksPerPoint` knob (the curve is fixed at "1 point/level from level 2";
  the player mod's knob does not apply).

## Verification plan

- **Build:** `../utils/build.sh` produces a clean compile (no `CompileFailed`),
  confirming the patch targets resolve against the game DLLs and pass the
  RoslynCSharp sandbox.
- **In-game (fake-ID dev install):** hatch / equip a pet, level it, and confirm
  the pet talent UI shows `level - 1` available points, that all 9 talents can be
  filled at level 10, and that no phantom "1 available" remains after filling.
  Confirm pet level-up feedback and damage are unchanged.
