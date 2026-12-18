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

Line citations (`Pug.Other:NNNNNN`) here and in `docs/roadmap.md` refer to the
`1.3.0.2-182b` decompile. Every patch target below is unchanged from `1.2.1.5`
— a decompile comparison, not a re-measurement: `PetExtensions` is identical,
and `PetHandlerSystem`'s 1.3 changes (mount riding, a spawn/despawn effect) do
not touch `UpdatePetToInventoryJob`, which applies the XP.

One 1.3 change reaches the mod's premise without touching a target: **hits on a
training dummy no longer give a pet any XP**, on either route
(`ObjectType.TrainingDummy` checks at `:12600` and `:313852`). A dummy is
therefore no way to see the multiplier work.

**Talent budget (`PetTalentPointFormulaPatch.cs`)** — both prefixes target plain
managed static methods in the **global namespace** (no `using` for game types
needed); no `BurstDisabler` for these:

- **`PetExtensions.GetTotalTalentPoints(int)`** — primary prefix; the talent
  budget the pet talent UI gate (`PetTalentUIElement.CanPlacePoints`) reads.
- **`PetExtensions.GetAvailableTalentPoints(int, ContainedObjectsBuffer)`** —
  defensive prefix for the available-count display, in case the JIT inlines
  the one-line `GetTotalTalentPoints` into this combiner.

**XP boost (`PetXpBoostPatch.cs`)** — `Prefix` on the Burst-compiled
`PetHandlerSystem.OnUpdate`. For a hit that `AttackSystem` processes — the
pet's own, or one from an attack a player owns, which is credited to that
player's active pet —
`PetExtensions.GetExperienceFromDamage(dmg) = clamp(dmg/20, 1, 250)` produces an
`AddPetExperienceBuffer` element (`AttackSystem.CheckForHit`,
`Pug.Other:12602`), consumed by `PetHandlerSystem` (`pet.objectData.amount +=
amount`, guarded `!IsAtMaxLevel`). The prefix multiplies each buffered `amount`
by `ModConfig.xpMultiplier` *before* the original applies it (no-op at the
level-10 cap); it scales the buffered XP, not the combat damage. This is the one
patch that needs `BurstDisabler`: `FasterPetTalentsMod.Init()` calls
`BurstDisabler.DisableBurstForSystem<PetHandlerSystem>()` so the prefix can
bind.

Through 1.2 that call alone was **not enough on a dedicated server**, which is
why `Init()` follows it with a manual `BurstDisabler.AddWorld` pass over
`World.All`. Registering the system only arms the bypass for worlds `AddWorld`
has already seen, and its sole caller `ECSManager.StartEcs` snapshots what is
registered at that moment — a 1.2 dedicated server ran `IMod.Init()` *after*
`StartEcs`. Without the pass `OnUpdate` stayed on the Burst path and the prefix
never fired; since `PetHandlerSystem` is
`WorldSystemFilterFlags.ServerSimulation`-only, that left the XP boost
completely dead there, with no client-side copy to fall back on. A freshly
started 1.3.0.5 dedicated server runs `Init()` before that snapshot (its
`StartEcs` calls the loader's `Update` itself), but the pass stays: the SDK
promises no ordering, and the mod is still tagged for 1.2. It is harmless in the
other orderings — not because the registry is a set, but because `AddWorld` only
arms a world that actually contains the system, and on 1.3 the `StartEcs`
callback resets and re-arms its own worlds anyway. `EarlyInit()` is not an
alternative — `TypeManager` is not initialised that early. Full mechanism in the
parent `../CLAUDE.md` and `../docs/ck/harmony-and-ecs.md`.

**Correction (2026-09-02): that buffer is not the only route to a pet's XP, and
this file claimed it was.** "Pets earn XP only from dealt damage" stood here and
in the patch's own doc comment; it is wrong on both halves.
`PlayerController.IncreasePetXp` (`Pug.Other:312079`) raises the same
`objectData.amount` by writing an `InventoryChangeBuffer` entry directly
(`Create.AddAmount`), never touching `AddPetExperienceBuffer` or
`PetHandlerSystem` — so the prefix does not see it. Two callers:
`AttemptToDealDamageToEnemy` (`:313855`), XP for damage the **player** deals
through its own attack (`PlayerAttackAspect`) — a player-owned hit that
`AttackSystem` processes takes the buffer above instead, and is scaled — and
`:94242`, **pet candy**, which is XP with no damage in it at all.

Measured in play on 2026-09-02, game version `1.2.1.5-8be0`: with
`xpMultiplier` at 50 and a fresh pet, a throwaway probe logged every buffer
element this prefix touched. It accounted for eleven grants totalling 3500 XP
while the pet's actual total came to **3550** — the missing 50 never reached the
prefix, and had they, the same multiplier would have made them 2500. The session
mixed player damage with pet candy, and the amount decides between them: ordinary
`PetCandyEntity` is authored at `xp: 50`, while the player-damage caller would
have needed a hit of 1000-1019 after reduction to reach 50 through
`clamp(dmg / 20, 1, 250)` — against eleven pet grants averaging about six raw XP
that session. Candy is what the numbers support; that the 50 arrive unscaled is
what the measurement itself settles.

Covering those routes is a roadmap point, not a defect to be quietly patched in:
`docs/roadmap.md` carries it, with the two callers, why patching
`IncreasePetXp` directly is not the way in, and what still has to be decided
before it can be built.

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

`enabled` and `xpMultiplier` are **live in-game settings** driven by the Mod
Settings Menu framework: `Init` registers a Toggle (`enabled`, default on) and a
Choice (`xpMultiplier` in {1,2,3,5,10,20,50}, default 3 — the pet-XP multiplier
read by `PetXpBoostPatch`; `1` = off, independent of the talent budget), then
binds their `SettingHandle`s in `ModConfig` (`ModConfig.Bind`) so the getters
return the live values — a field-to-property change, so the patch classes are
unchanged. `talentCount = 9` stays hardcoded (it mirrors the game's fixed
PetTalentBuffer capacity / forward-protection if a future build raises pet max
level, not a player choice). The framework persists the two live values (via
CoreLib) to `mods/FasterPetTalents/config.cfg`; the mod's own code still touches
no `System.IO` (the RoslynCSharp sandbox blocks it). The setting label/hint/
option strings live in `localization/localization.yaml` (EN/DE), generated into
native TextDataBlock assets under `unity/FasterPetTalents/Localization/Generated/`
at build (driven by `LOC_YAML`/`LOC_OUT` in `.envrc`).

**Hard dependency on Mod Settings Menu (+ CoreLib):** both are declared in the
runtime `FasterPetTalents.asmdef` `references` *and* in the ModBuilderSettings
`.asset` `dependencies:` list (each `required: 1`), so the loader refuses to load
the mod without them.
