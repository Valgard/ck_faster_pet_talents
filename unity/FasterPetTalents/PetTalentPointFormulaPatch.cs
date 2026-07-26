using HarmonyLib;
using UnityEngine;

namespace FasterPetTalents
{
    /// <summary>
    /// Patch A (primary). Replaces PetExtensions.GetTotalTalentPoints — the
    /// pet talent-point budget — with ModConfig's clamp(level - 1, 0, 9)
    /// formula. This is the single source of truth: the pet talent UI's
    /// click gate (PetTalentUIElement.CanPlacePoints) calls it directly, and
    /// the available-count display calls it transitively via
    /// GetAvailableTalentPoints. PetExtensions is a plain managed static
    /// class, so no Burst handling is required; the authoritative ECS write
    /// (InventoryUtility.SetPetTalentPoints) does no budget check and trusts
    /// the client, so raising this budget is sufficient.
    /// </summary>
    [HarmonyPatch(typeof(PetExtensions), nameof(PetExtensions.GetTotalTalentPoints))]
    internal static class PetTotalTalentPointsPatch
    {
        static PetTotalTalentPointsPatch()
        {
            Debug.Log("[FasterPetTalents] PetTotalTalentPointsPatch loaded.");
        }

        [HarmonyPrefix]
        private static bool Prefix(int currentXp, ref int __result)
        {
            if (!ModConfig.Instance.enabled)
                return true; // run original

            int level = PetExtensions.GetLevelFromXP(currentXp);
            __result = ModConfig.Instance.PointsAtLevel(level);
            return false; // skip original
        }
    }

    /// <summary>
    /// Patch B (defensive). GetAvailableTalentPoints is the tiny combiner
    /// GetTotalTalentPoints(xp) - GetSpentTalentPoints(buffer). Patching only
    /// Patch A would miss the display path if the JIT inlined the one-line
    /// GetTotalTalentPoints into this combiner (a known Harmony pitfall).
    /// This prefix recomputes the available count from the mod formula
    /// directly. GetLevelFromXP and GetSpentTalentPoints are unpatched and
    /// called as-is.
    /// </summary>
    [HarmonyPatch(typeof(PetExtensions), nameof(PetExtensions.GetAvailableTalentPoints))]
    internal static class PetAvailableTalentPointsPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(int currentXp, ContainedObjectsBuffer containedPetObject, ref int __result)
        {
            if (!ModConfig.Instance.enabled)
                return true; // run original

            int level = PetExtensions.GetLevelFromXP(currentXp);
            int total = ModConfig.Instance.PointsAtLevel(level);
            __result = total - PetExtensions.GetSpentTalentPoints(containedPetObject);
            return false; // skip original
        }
    }
}
