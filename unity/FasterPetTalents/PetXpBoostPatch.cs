using HarmonyLib;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace FasterPetTalents
{
    /// <summary>
    /// Patch C. Multiplies pet XP gain by ModConfig.xpMultiplier.
    ///
    /// For a hit AttackSystem processes — the pet's own, or one from an attack
    /// a player owns, credited to that player's active pet —
    /// PetExtensions.GetExperienceFromDamage produces an AddPetExperienceBuffer
    /// element, consumed by the Burst system PetHandlerSystem
    /// (`pet.objectData.amount += element.amount`) behind a `!IsAtMaxLevel`
    /// guard. That is not the only route: PlayerController.IncreasePetXp raises
    /// the same amount through an InventoryChangeBuffer entry instead, for damage
    /// the PLAYER deals through its own attack (PlayerAttackAspect) and for pet
    /// candy — this prefix does not see either. See CLAUDE.md.
    /// The producer runs in Burst combat code, so the
    /// robust interception point is the consumer system. FasterPetTalentsMod.Init
    /// disables Burst for it so this managed Prefix can run; the Prefix inflates
    /// the pending AddPetExperienceBuffer.amount values before the original
    /// OnUpdate applies them, leaving the max-level guard intact (the boost is a
    /// no-op at the level-10 cap).
    /// </summary>
    [HarmonyPatch(typeof(PetHandlerSystem), "OnUpdate")]
    internal static class PetXpBoostPatch
    {
        static PetXpBoostPatch()
        {
            Debug.Log("[FasterPetTalents] PetXpBoostPatch loaded.");
        }

        [HarmonyPrefix]
        private static void Prefix(ref SystemState state)
        {
            float mult = ModConfig.Instance.xpMultiplier;
            if (mult == 1f)
                return; // boost off — leave amounts untouched

            EntityManager em = state.EntityManager;
            EntityQuery query = state.GetEntityQuery(ComponentType.ReadWrite<AddPetExperienceBuffer>());
            NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                DynamicBuffer<AddPetExperienceBuffer> buf = em.GetBuffer<AddPetExperienceBuffer>(entities[i]);
                for (int j = 0; j < buf.Length; j++)
                {
                    AddPetExperienceBuffer elem = buf[j];
                    int boosted = (int)(elem.amount * mult + 0.5f);
                    if (boosted < 1)
                        boosted = 1;
                    elem.amount = boosted;
                    buf[j] = elem;
                }
            }
            entities.Dispose();
        }
    }
}
