namespace FasterPetTalents
{
    /// <summary>
    /// Mod configuration. Values are hardcoded constants: Pugstorm's
    /// RoslynCSharp sandbox blocks System.IO, so a runtime config.json
    /// cannot be read. The singleton shape (ModConfig.Instance.field) is
    /// kept so a future config loader could drop in without touching the
    /// patch class.
    ///
    /// Pet talents differ from player talents: a pet has 9 talents (each
    /// costing exactly one point), and vanilla grants floor(level / 2)
    /// points — only 5 at the level-10 cap, enough for 5 of 9. This mod
    /// grants one point per level starting at level 2 (clamp(level - 1, 0,
    /// 9)): 0 points at the just-hatched level 1, 1 at level 2 (same start
    /// as vanilla), reaching exactly 9 at level 10 so the whole tree can be
    /// filled. The clamp at talentCount is redundant at the current
    /// maxLevel of 10 but guards against a future game build raising it.
    /// Set enabled = false for a clean revert to vanilla behavior.
    /// </summary>
    internal sealed class ModConfig
    {
        // Master switch. When false, all patches fall through to vanilla.
        public bool enabled = true;

        // The pet talent count — the game's hardcoded PetTalentBuffer
        // capacity. Used as the upper clamp so no un-spendable "phantom"
        // point appears if a future build raises the pet max level.
        public int talentCount = 9;

        // XP gain multiplier applied to pet damage XP. 1.0 = vanilla (boost
        // off). Float so fractional rates (e.g. 2.5) work; a per-grant minimum
        // of 1 XP is preserved. PetXpBoostPatch reads this. The talent budget
        // (PointsAtLevel) is independent and unaffected.
        public float xpMultiplier = 3f;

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
            if (points < 0) points = 0;
            if (points > talentCount) points = talentCount;
            return points;
        }
    }
}
