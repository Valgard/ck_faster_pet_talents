# CLAUDE.md — Faster Pet Talents

Mod-specific guidance. Shared Core Keeper modding conventions (build scripts,
SDK quirks, macOS/CrossOver loader, sandbox rules) live in the parent
`../CLAUDE.md` — read that first.

## What this mod does

Raises the pet talent-point budget so a pet can fill all 9 of its talents by
max level. Vanilla `PetExtensions.GetTotalTalentPoints(xp) = floor(level / 2)`
(5 at the level-10 cap); this mod uses `clamp(level - 1, 0, 9)` (9 at level 10,
first point at level 2 — same start as vanilla).

It also multiplies pet XP gain (from dealt damage) by a configurable factor
(`xpMultiplier`, default 3×) so a pet reaches its level cap — and thus its
talents — faster. The talent-budget formula and the pet max level are
unchanged.

## Patch targets

**Talent budget (`PetTalentPointFormulaPatch.cs`)** — both prefixes target plain
managed static methods in the **global namespace** (no `using` for game types
needed); no `BurstDisabler` for these:

- **`PetExtensions.GetTotalTalentPoints(int)`** — primary prefix; the talent
  budget the pet talent UI gate (`PetTalentUIElement.CanPlacePoints`) reads.
- **`PetExtensions.GetAvailableTalentPoints(int, ContainedObjectsBuffer)`** —
  defensive prefix for the available-count display, in case the JIT inlines
  the one-line `GetTotalTalentPoints` into this combiner.

**XP boost (`PetXpBoostPatch.cs`)** — `Prefix` on the Burst-compiled
`PetHandlerSystem.OnUpdate`. Pets earn XP only from dealt damage:
`PetExtensions.GetExperienceFromDamage(dmg) = clamp(dmg/20, 1, 250)` produces an
`AddPetExperienceBuffer` element, consumed by `PetHandlerSystem`
(`pet.objectData.amount += amount`, guarded `!IsAtMaxLevel`). The prefix
multiplies each buffered `amount` by `ModConfig.xpMultiplier` *before* the
original applies it (no-op at the level-10 cap); it scales the buffered XP, not
the combat damage. This is the one patch that needs `BurstDisabler`:
`FasterPetTalentsMod.Init()` calls
`BurstDisabler.DisableBurstForSystem<PetHandlerSystem>()` so the prefix can
bind.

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
`enabled` (master switch → vanilla fall-through), `talentCount = 9` (the
upper clamp / forward-protection if a future build raises pet max level), and
`xpMultiplier = 3f` (the pet-XP multiplier read by `PetXpBoostPatch`; `1.0` =
off, independent of the talent budget).
