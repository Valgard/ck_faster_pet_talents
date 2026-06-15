using PugMod;
using UnityEngine;

namespace FasterPetTalents
{
    /// <summary>
    /// Mod bootstrap. The Pugstorm mod loader instantiates this class on
    /// game start and calls the IMod lifecycle methods. The Harmony patch
    /// classes are auto-discovered by the loader — there is no PatchAll()
    /// call. The patch targets (PetExtensions static methods) are plain
    /// managed code, so unlike a DOTS-system patch no BurstDisabler call is
    /// needed.
    /// </summary>
    public sealed class FasterPetTalentsMod : IMod
    {
        public void EarlyInit()
        {
        }

        public void Init()
        {
            Debug.Log(
                $"[FasterPetTalents] Mod initialized. enabled={ModConfig.Instance.enabled}, " +
                $"talentCount={ModConfig.Instance.talentCount}");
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
