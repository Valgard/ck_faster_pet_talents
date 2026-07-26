using ModSettingsMenu.Settings;

namespace FasterPetTalents
{
    /// <summary>
    /// Mod configuration adapter. `enabled` and `xpMultiplier` are now live in-game settings,
    /// read from Mod Settings Menu `SettingHandle`s (bound once in FasterPetTalentsMod.Init via
    /// Bind); `talentCount` stays hardcoded (it mirrors the game's fixed PetTalentBuffer capacity,
    /// not a player choice). The singleton shape (ModConfig.Instance.member) lets this config
    /// source drop in without touching the patch classes — they still read ModConfig.Instance.enabled
    /// / .xpMultiplier unchanged (field -> property is source-compatible).
    ///
    /// Pet talents differ from player talents: a pet has 9 talents (each
    /// costing exactly one point), and vanilla grants floor(level / 2)
    /// points — only 5 at the level-10 cap, enough for 5 of 9. This mod
    /// grants one point per level starting at level 2 (clamp(level - 1, 0,
    /// 9)): 0 points at the just-hatched level 1, 1 at level 2 (same start
    /// as vanilla), reaching exactly 9 at level 10 so the whole tree can be
    /// filled. The clamp at talentCount is redundant at the current
    /// maxLevel of 10 but guards against a future game build raising it.
    /// Set enabled = false (the menu Toggle) for a clean revert to vanilla behavior.
    /// </summary>
    internal sealed class ModConfig
    {
        // Live handles set once by FasterPetTalentsMod.Init via Bind(); null only in the brief pre-Bind
        // window at mod load -> the hardcoded defaults below apply. Defensive: patches fire during
        // gameplay, strictly after Bind, and the framework is a hard dependency (never absent).
        private SettingHandle<bool> _enabledHandle;
        private SettingHandle<int> _xpHandle;

        public void Bind(SettingHandle<bool> enabled, SettingHandle<int> xp)
        {
            _enabledHandle = enabled;
            _xpHandle = xp;
        }

        // Master switch (default true). When false, all patches fall through to vanilla.
        public bool enabled => _enabledHandle != null ? _enabledHandle.Value : true;

        // The pet talent count — the game's hardcoded PetTalentBuffer
        // capacity. Used as the upper clamp so no un-spendable "phantom"
        // point appears if a future build raises the pet max level.
        public int talentCount = 9;

        // XP gain multiplier applied to pet damage XP. 1 = vanilla (boost off — a per-grant minimum
        // of 1 XP is preserved). Backed by the Choice setting [1,2,3,5,10,20,50]; PetXpBoostPatch reads
        // it each OnUpdate so menu changes apply live. Default 3. The talent budget (PointsAtLevel) is
        // independent and unaffected.
        public float xpMultiplier => _xpHandle != null ? _xpHandle.Value : 3f;

        private static readonly ModConfig _instance = new ModConfig();
        public static ModConfig Instance => _instance;

        /// <summary>
        /// Total pet talent points earned at a given pet level under this
        /// mod's formula: clamp(level - 1, 0, talentCount). Shared by both
        /// prefixes so the budget (Patch A) and the available-count display
        /// (Patch B) can never diverge.
        /// </summary>
        public int PointsAtLevel(int level)
        {
            int points = level - 1;
            if (points < 0)
                points = 0;
            if (points > talentCount)
                points = talentCount;
            return points;
        }
    }
}
