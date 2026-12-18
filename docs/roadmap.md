# Faster Pet Talents — Roadmap

Points that are **deliberately cut to stand alone**, not a shopping list for a
release. The useful question is "which point next?", never "what goes into
version X" — a version collects whatever happened to be finished by then.

Each entry records what is already settled and what still has to be decided, so
picking one up does not mean re-deriving the groundwork.

Line citations (`Pug.Other:NNNNNN`) refer to the `1.3.0.2-182b` decompile; the
measurements below are older and name their own build.

## The second XP route, which the boost does not reach

`xpMultiplier` scales pet XP that arrives through `AddPetExperienceBuffer`. Some
of it does not arrive that way, and that share is currently unscaled.

**Settled: the route exists, and it is measured rather than inferred.**
`PlayerController.IncreasePetXp` (`Pug.Other:312079`) raises the pet's
`objectData.amount` by writing an `InventoryChangeBuffer` entry through
`Create.AddAmount`, never touching `AddPetExperienceBuffer` or
`PetHandlerSystem` — so `PetXpBoostPatch` cannot see it. On 2026-09-02, game
version `1.2.1.5-8be0`, with the multiplier at 50 and a fresh pet, the prefix
accounted for 3500 XP across eleven grants while the pet's actual total came to
3550. The missing 50 arrived unscaled; through the buffer the same multiplier
would have made them 2500.

**Settled: two callers feed it, and they are different in kind.**
`AttemptToDealDamageToEnemy` (`:313855`) grants XP for damage the *player*
deals through its own attack, `PlayerAttackAspect`, using the same
`GetExperienceFromDamage` formula the pet's own hits use. A hit from an attack
the player owns that `AttackSystem` processes does not come this way: it reaches
the player's active pet through the buffer, and the boost scales it.
`:94242` grants it for **pet candy** — `xpIncrease = petCandyGivesMuchXp ?
100000 : componentData.xp` — which is XP with no damage anywhere in it. The
100000 hangs on a global `SharedStatic<bool>` debug switch, not on a candy
variety, so ordinary candy grants the database value — `50` for
`PetCandyEntity`, `500` and `5000` for the rare and epic tiers.

**Settled: patching `IncreasePetXp` directly is not the way in.** Its callers
run in Burst — the player path through `PlayerAttackAspect`, the candy path in
`EatableSlotConsumeResultEvaluationSystem.EvaluateConsumeResultJob` (`:94024`)
— so an IL patch on it is not reliably reached. It also takes three
`in` parameters, and a failed bind throws out of the loader's `PatchAll`, which
abandons the patch classes it had not reached yet: a mis-specified attempt here
would take `PetXpBoostPatch` and the talent-formula patches down with it.

**Settled: the consumer-side target is generic, unlike the current one.**
`AddPetExperienceBuffer` carries pet XP and nothing else, which is why the
existing prefix can inflate every element it finds. `InventoryChangeBuffer`
carries every inventory amount change in the game —
`Create.AddAmount(Entity inventory, int index, ObjectID objectID, int amount)`
(`:425645`) is the same call an ordinary stack change goes through. Scaling
indiscriminately there would multiply unrelated inventory operations.

**To decide.** Whether both callers should be scaled at all: a multiplier on
combat XP is the mod's premise, but the same multiplier on a consumable the
player finds or buys turns one candy into fifty, which is a different bargain
and arguably a separate setting. How a pet-XP entry is told apart from any other
amount change if the work happens at the buffer — the pet's slot index is
reachable through `PetOwnerCD`, but whether index plus `ObjectID` is a
sufficient discriminator has not been established, and a false positive here
corrupts inventories rather than merely over-granting. Which system consuming
that buffer is the actual interception point, and whether it is an `ISystem`
that the existing `DisableBurstForSystem` plus `AddWorld` pattern already covers.
And whether the measured 50 XP came from the player's damage or from the candy —
the session that produced them mixed both, so the share each caller contributes
in ordinary play is still unknown, and that share is what decides whether this
point is worth building.
