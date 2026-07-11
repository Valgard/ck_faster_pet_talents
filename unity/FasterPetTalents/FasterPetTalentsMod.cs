using ModSettingsMenu.Settings;
using PugMod;
using UnityEngine;

namespace FasterPetTalents
{
    /// <summary>
    /// Mod bootstrap. The Pugstorm mod loader instantiates this class on
    /// game start and calls the IMod lifecycle methods. The Harmony patch
    /// classes are auto-discovered by the loader — there is no PatchAll()
    /// call. The talent-budget patch targets (PetExtensions static methods) are
    /// plain managed code. The XP-boost patch (PetXpBoostPatch) is the
    /// exception: it targets the Burst-compiled PetHandlerSystem, so Init
    /// disables Burst for that one system.
    /// </summary>
    public sealed class FasterPetTalentsMod : IMod
    {
        public void EarlyInit()
        {
        }

        public void Init()
        {
            BurstDisabler.DisableBurstForSystem<PetHandlerSystem>();

            // Register faster-pet-talents' settings; ModConfig reads these live handles (patches unchanged).
            // Section uses the default AsDeclared sort, so builder-call order IS render order: the
            // "enabled" master toggle first, then the pet-XP multiplier.
            ModSettings.Section(this)
                .Hint("Pets fill their whole talent tree by max level, and reach it sooner with a pet-XP boost.")
                .Toggle(out var en, "enabled", true)
                .Choice(out var xp, "xpMultiplier", new[] { 1, 2, 3, 5, 10, 20, 50 }, 3)
                .Build();
            ModConfig.Instance.Bind(en, xp);

            Debug.Log(
                $"[FasterPetTalents] Mod initialized. enabled={ModConfig.Instance.enabled}, " +
                $"talentCount={ModConfig.Instance.talentCount}, " +
                $"xpMultiplier={ModConfig.Instance.xpMultiplier}");
        }

        public void ModObjectLoaded(Object obj)
        {
        }

        public void Shutdown()
        {
        }

        public void Update()
        {
        }
    }
}
