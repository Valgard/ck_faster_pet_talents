using ModSettingsMenu.Settings;
using PugMod;
using Unity.Entities;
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
        public void EarlyInit() { }

        public void Init()
        {
            BurstDisabler.DisableBurstForSystem<PetHandlerSystem>();

            // Registering the system is only half of it: the Burst bypass is
            // armed per world by BurstDisabler.AddWorld, whose sole caller is
            // ECSManager.StartEcs, and which snapshots whatever is registered by
            // then. Through 1.2 a dedicated server ran IMod.Init() *after*
            // StartEcs, so without this pass OnUpdate kept going through the
            // Burst path and the prefix was never reached. PetHandlerSystem is
            // ServerSimulation-only, so on a 1.2 dedicated server that left the
            // XP boost completely dead — there is not even a client-side copy of
            // the system. A fresh 1.3.0.5 server runs Init() before that
            // snapshot, but the SDK promises no ordering, so the pass stays.
            // Harmless elsewhere: AddWorld only arms worlds that contain the
            // system, and on 1.3 StartEcs resets and re-arms its worlds anyway.
            foreach (var world in World.All)
                BurstDisabler.AddWorld(world);

            // Register faster-pet-talents' settings; ModConfig reads these live handles (patches unchanged).
            // Section uses the default AsDeclared sort, so builder-call order IS render order: the
            // "enabled" master toggle first, then the pet-XP multiplier.
            ModSettings
                .Section(this)
                .Hint("Pets fill their whole talent tree by max level, and reach it sooner with a pet-XP boost.")
                .Toggle(out var en, "enabled", true)
                .Choice(out var xp, "xpMultiplier", new[] { 1, 2, 3, 5, 10, 20, 50 }, 3)
                .Build();
            ModConfig.Instance.Bind(en, xp);

            Debug.Log(
                $"[FasterPetTalents] Mod initialized. enabled={ModConfig.Instance.enabled}, "
                    + $"talentCount={ModConfig.Instance.talentCount}, "
                    + $"xpMultiplier={ModConfig.Instance.xpMultiplier}"
            );
        }

        public void ModObjectLoaded(Object obj) { }

        public void Shutdown() { }

        public void Update() { }
    }
}
