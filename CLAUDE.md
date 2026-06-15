# CLAUDE.md — Faster Pet Talents

Mod-specific guidance. Shared Core Keeper modding conventions (build scripts,
SDK quirks, macOS/CrossOver loader, sandbox rules) live in the parent
`../CLAUDE.md` — read that first.

## What this mod does

Raises the pet talent-point budget so a pet can fill all 9 of its talents by
max level. Vanilla `PetExtensions.GetTotalTalentPoints(xp) = floor(level / 2)`
(5 at the level-10 cap); this mod uses `clamp(level - 1, 0, 9)` (9 at level 10,
first point at level 2 — same start as vanilla).

## Patch targets (`PetTalentPointFormulaPatch.cs`)

- **`PetExtensions.GetTotalTalentPoints(int)`** — primary prefix; the talent
  budget the pet talent UI gate (`PetTalentUIElement.CanPlacePoints`) reads.
- **`PetExtensions.GetAvailableTalentPoints(int, ContainedObjectsBuffer)`** —
  defensive prefix for the available-count display, in case the JIT inlines
  the one-line `GetTotalTalentPoints` into this combiner.

Both are plain managed static methods in the **global namespace** (no `using`
for game types needed). No `BurstDisabler`: nothing here is Burst-compiled.

## Why no server-side patch

The authoritative ECS write `InventoryUtility.SetPetTalentPoints` performs **no
budget validation** — it sets the point and trusts the client. The only budget
enforcement is the client-side UI, which reads `PetExtensions`. Raising the
UI-visible budget is therefore sufficient.

## Why no popup/SFX patch

Pet level-up feedback (`Pet.UpdateLevel`: the "PetLeveledUp" chat line, the
`GainTalentEffect` puff, the success tone) is driven by the pet's **level**,
not by talent-point grants, so the talent-formula change leaves it correct.

## Config

`ModConfig` (hardcoded constants — RoslynCSharp sandbox blocks `System.IO`):
`enabled` (master switch → vanilla fall-through) and `talentCount = 9` (the
upper clamp / forward-protection if a future build raises pet max level).
