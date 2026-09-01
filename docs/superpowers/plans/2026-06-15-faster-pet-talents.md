# Faster Pet Talents Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Core Keeper mod that lets a pet fill its entire 9-talent tree by max
level — granting one talent point per pet level from level 2 (`clamp(level-1, 0,
9)`), versus vanilla's 1-per-2-levels (max 5).

**Architecture:** Two Harmony prefixes on the managed static helper
`PetExtensions` replace the talent-point *budget* the pet talent UI sees. The
authoritative ECS write (`InventoryUtility.SetPetTalentPoints`) does no budget
validation and trusts the client, so raising the UI-visible budget is
sufficient. No Burst handling and no popup/SFX re-timing are needed (pet
level-up feedback is level-driven, independent of the talent formula).

**Tech Stack:** C# against the Core Keeper game DLLs (`Pug.Other.dll` etc.),
HarmonyLib (auto-discovered by the PugMod loader), Unity 6000.0.59f2 ModBuilder
batchmode build, shared `core_keeper/utils/` build/install scripts. Reference
sibling: `simple-crafting-pool-extender` (cleanest minimal template) and
`faster-talents` (the player-side analogue).

**Spec:** `docs/superpowers/specs/2026-06-15-pet-talent-formula-design.md`

---

## File Structure

All paths are relative to the new mod repo root `faster-pet-talents/` (already
`git init`-ed on branch `main`, with the spec committed).

**Tracked source/identity files (created in this plan):**
- `unity/FasterPetTalents.asset` (+ `.asset.meta`, `.meta`) — ModBuilderSettings
  (mod metadata: name, displayName, requiredOn).
- `unity/FasterPetTalents/FasterPetTalents.asmdef` (+ `.meta`) — runtime
  assembly, references the game DLLs incl. `Pug.Other.dll` + `0Harmony.dll`.
- `unity/FasterPetTalents/FasterPetTalentsMod.cs` (+ `.meta`) — `IMod` bootstrap
  (lifecycle no-ops + one Init log line).
- `unity/FasterPetTalents/ModConfig.cs` (+ `.meta`) — hardcoded-constant
  singleton + the `PointsAtLevel(level)` formula.
- `unity/FasterPetTalents/PetTalentPointFormulaPatch.cs` (+ `.meta`) — the two
  Harmony prefixes.
- `unity/FasterPetTalents/Editor.meta` — Editor folder marker.
- `unity/FasterPetTalents/Editor/FasterPetTalents.Editor.asmdef` (+ `.meta`) —
  editor assembly for the CLI build/publish helpers.
- `unity/FasterPetTalents/Editor/logo.png` (+ `.meta`) — placeholder mod logo
  (real logo is an optional later polish).
- `.gitignore`, `.envrc.example`, `CHANGELOG.md`, `README.md`, `CLAUDE.md`.

**NOT created / deliberately absent:**
- No `Data/` ScriptableData asset — that is wizard cruft the three newer mods
  dropped; this mod doesn't overload game data.
- No `Editor/CLI*Helper.cs` / `LocalizationGenerator.cs` (+ their `.meta`) —
  these are symlinked in by `link.sh` at build time and are gitignored.
- No `<Mod>_modio.asset` yet — the first `upload.sh` publish creates a fresh
  hidden profile and writes the real mod ID. Copying the template's would
  inherit a wrong mod ID.
- No localization, no `BurstDisabler`, no popup/SFX patch (see spec § Out of scope).

**Local-only (gitignored):** `.envrc` (machine paths + identity exports).

---

## Task 1: Scaffold the mod skeleton from the simple-crafting-pool-extender template

**Files:**
- Create (by copy + rename): the whole `unity/` tree + dotfiles listed above.

- [ ] **Step 1: Copy the template tree, excluding the template's git repo, build
  cruft, and template-specific assets**

Run from the `core_keeper/` parent dir:

```bash
SRC=simple-crafting-pool-extender
DST=faster-pet-talents

# unity mirror (rename the inner mod folder during copy)
mkdir -p "$DST/unity/FasterPetTalents"
cp -R "$SRC/unity/SimpleCraftingPoolExtender/." "$DST/unity/FasterPetTalents/"
cp "$SRC/unity/SimpleCraftingPoolExtender.asset"      "$DST/unity/FasterPetTalents.asset"
cp "$SRC/unity/SimpleCraftingPoolExtender.asset.meta" "$DST/unity/FasterPetTalents.asset.meta"
cp "$SRC/unity/SimpleCraftingPoolExtender.meta"       "$DST/unity/FasterPetTalents.meta"

# dotfiles
cp "$SRC/.gitignore" "$SRC/.envrc.example" "$DST/"
```

- [ ] **Step 2: Remove template-specific files that this mod replaces or doesn't need**

```bash
cd faster-pet-talents
M=unity/FasterPetTalents

# Template's two patch sources (we write our own single patch)
rm -f "$M/CraftingNavUIPositionPatch.cs" "$M/CraftingNavUIPositionPatch.cs.meta"
rm -f "$M/SimpleCraftingPoolGrowthPatch.cs" "$M/SimpleCraftingPoolGrowthPatch.cs.meta"

# Template's modio profile asset (a fresh one is created on first publish)
rm -f "$M/Editor/SimpleCraftingPoolExtender_modio.asset" \
      "$M/Editor/SimpleCraftingPoolExtender_modio.asset.meta"

# Any locally-present (gitignored) shared-helper symlinks/metas copied along
rm -f "$M/Editor/CLIBuildHelper.cs" "$M/Editor/CLIBuildHelper.cs.meta" \
      "$M/Editor/CLIPublishHelper.cs" "$M/Editor/CLIPublishHelper.cs.meta" \
      "$M/Editor/LocalizationGenerator.cs" "$M/Editor/LocalizationGenerator.cs.meta"

# macOS noise
find . -name .DS_Store -delete
```

- [ ] **Step 3: Rename the remaining files from the template name to the mod name**

```bash
cd unity/FasterPetTalents
mv SimpleCraftingPoolExtender.asmdef                FasterPetTalents.asmdef
mv SimpleCraftingPoolExtender.asmdef.meta           FasterPetTalents.asmdef.meta
mv SimpleCraftingPoolExtenderMod.cs                 FasterPetTalentsMod.cs
mv SimpleCraftingPoolExtenderMod.cs.meta            FasterPetTalentsMod.cs.meta
mv Editor/SimpleCraftingPoolExtender.Editor.asmdef      Editor/FasterPetTalents.Editor.asmdef
mv Editor/SimpleCraftingPoolExtender.Editor.asmdef.meta Editor/FasterPetTalents.Editor.asmdef.meta
cd ../..
```

(`ModConfig.cs` + `.meta` keep their names; their *contents* are rewritten in Task 3.)

- [ ] **Step 4: Replace the template identity string in all text file contents**

This fixes the `.asset` (`m_Name`, `metadata.name`, `modPath`), both `.asmdef`s
(`name`, `rootNamespace`, references), and the `.gitignore` shared-helper-ignore
paths. It does NOT touch `.cs` sources (rewritten in Task 3–5) or binary files.

```bash
cd faster-pet-talents
grep -rl --binary-files=without-match "SimpleCraftingPoolExtender" unity .gitignore \
  | while read -r f; do
      perl -pi -e 's/SimpleCraftingPoolExtender/FasterPetTalents/g' "$f"
    done

# Human-readable displayName (has spaces, not covered by the identity replace)
perl -pi -e 's/displayName: Simple Crafting Pool Extender/displayName: Faster Pet Talents/' \
  unity/FasterPetTalents.asset
```

- [ ] **Step 5: Remove the CoreLib dependency from the runtime asmdef**

This mod has no CoreLib dependency (spec: `dependencies: []`). Delete the
`"CoreLib"` line from the `references` array in
`unity/FasterPetTalents/FasterPetTalents.asmdef`:

```bash
perl -0pi -e 's/,\s*\n\s*"CoreLib"//' unity/FasterPetTalents/FasterPetTalents.asmdef
```

Verify the `references` array no longer contains `CoreLib` and the JSON is still valid:

```bash
python3 -c "import json;d=json.load(open('unity/FasterPetTalents/FasterPetTalents.asmdef'));assert 'CoreLib' not in d['references'];print('ok, refs:',len(d['references']))"
```
Expected: `ok, refs: <n>` (no exception).

- [ ] **Step 6: Regenerate every asset GUID so nothing collides with another mod**

Each `.meta` carries one root `guid:`, and `FasterPetTalents.asset` carries one
standalone `metadata.guid:`. Both must be globally unique (a duplicate
`metadata.guid` triggers the loader's `Data block loader already added`
failure). The inline `m_Script: {... guid: ...}` references point at game/SDK
DLL classes (`ModBuilderSettings`) and MUST be preserved — the regex below only
matches *standalone* `guid:` lines, never the inline brace form.

```bash
cd faster-pet-talents
# Regenerate the standalone guid on every line of the form "<indent>guid: <32hex>"
# in .meta files and the .asset. uuidgen → 32 lowercase hex, no dashes.
find unity -name '*.meta' -o -name '*.asset' | while read -r f; do
  perl -pi -e 'if (/^\s*guid: [0-9a-f]{32}\s*$/) {
                 my $g = `uuidgen`; chomp $g; $g =~ s/-//g; $g = lc $g;
                 s/guid: [0-9a-f]{32}/guid: $g/;
               }' "$f"
done
```

- [ ] **Step 7: Verify the scaffold — no leftover template names, no GUID
  collisions with sibling mods**

```bash
cd faster-pet-talents
echo "--- leftover template name (expect none) ---"
grep -rn "SimpleCraftingPoolExtender" unity .gitignore || echo "CLEAN"

echo "--- our metadata.guid ---"
NEWGUID=$(grep -A1 'metadata:' unity/FasterPetTalents.asset | grep 'guid:' | awk '{print $2}')
echo "$NEWGUID"

echo "--- collision check against all sibling mods' metadata.guid ---"
grep -rh "guid:" ../*/unity/*.asset 2>/dev/null | grep -A0 "" | sort | uniq -d | grep "$NEWGUID" \
  && echo "COLLISION!" || echo "unique"
```
Expected: `CLEAN`, a 32-hex guid printed, and `unique`.

- [ ] **Step 8: Commit the skeleton**

```bash
git add -A
git commit -m "feat(scaffold): faster-pet-talents skeleton from scpe template, fresh GUIDs"
```

---

## Task 2: Write the local `.envrc` (mod identity)

**Files:**
- Create: `.envrc` (gitignored — local only). The committed `.envrc.example` was
  copied in Task 1 and still shows the template's values; update it too so it
  documents this mod.

- [ ] **Step 1: Write `.envrc`**

```bash
cat > .envrc <<'EOF'
#!/usr/bin/env bash
# Faster Pet Talents — environment variables (gitignored)
#
# Machine-level shared values (UNITY_BIN, SDK_PATH, CK_GAME_VERSION,
# MODIO_DEPS_MAP, LOC_TABLE, the ilspycmd PATH entry) are inherited from the
# parent core_keeper/.envrc. The committed template is .envrc.example.
# After editing, run `direnv allow`.

# --- Inherit shared values from the parent core_keeper/.envrc ---------------
if command -v source_up_if_exists >/dev/null 2>&1; then
    source_up_if_exists          # direnv: walk up to core_keeper/.envrc
elif [ -f ../.envrc ]; then
    source ../.envrc             # manual `source .envrc` fallback
fi

# --- Mod identity (consumed by the shared utils/ scripts) -------------------
export MOD_NAME="FasterPetTalents"
export MOD_NAME_ID="faster-pet-talents"
export MOD_SUMMARY="Pets fill their whole talent tree by max level — one talent point per pet level from level 2 (vanilla: one per two levels)."

# Fake mod.io ID — must be DISTINCT per mod. 9999999 = disable-durability,
# 9999998 = faster-talents, 9999997 = item-checklist,
# 9999996 = caveling-divining-rod, 9999995 = simple-crafting-pool-extender.
export FAKE_MOD_ID="9999994"

export MOD_INSTALL_PATH="$HOME/Library/Caches/faster-pet-talents-build/"
export MOD_REPO_ROOT="$PWD"
EOF
```

- [ ] **Step 2: Mirror identity into the committed `.envrc.example`**

`.envrc.example` was copied from the template in Task 1 but still carries SCPE's
`MOD_SUMMARY`/`FAKE_MOD_ID`. The Task 1 Step 4 identity replace already fixed
`MOD_NAME`/`MOD_NAME_ID`/`MOD_INSTALL_PATH` references containing the
PascalCase/kebab name, but the prose summary and fake ID need manual fixing:

```bash
perl -pi -e 's{^export MOD_SUMMARY=.*$}{export MOD_SUMMARY="Pets fill their whole talent tree by max level — one talent point per pet level from level 2 (vanilla: one per two levels)."}' .envrc.example
perl -pi -e 's{^export FAKE_MOD_ID=.*$}{export FAKE_MOD_ID="9999994"}' .envrc.example
```

Verify both files agree on identity:

```bash
grep -E 'MOD_NAME=|MOD_NAME_ID=|FAKE_MOD_ID=' .envrc .envrc.example
```
Expected: `FasterPetTalents`, `faster-pet-talents`, `9999994` in both.

- [ ] **Step 3: Allow direnv and confirm the env loads**

```bash
direnv allow
direnv exec . bash -c 'echo "MOD_NAME=$MOD_NAME SDK_PATH=$SDK_PATH UNITY_BIN=$UNITY_BIN"'
```
Expected: `MOD_NAME=FasterPetTalents` and non-empty `SDK_PATH`/`UNITY_BIN`
(proves the parent `.envrc` inheritance works). If `SDK_PATH`/`UNITY_BIN` are
empty, the parent `core_keeper/.envrc` was not inherited — fix the inherit block
before continuing.

- [ ] **Step 4: Commit the example update** (`.envrc` itself is gitignored)

```bash
git add .envrc.example
git commit -m "chore(envrc): faster-pet-talents identity in .envrc.example"
```

---

## Task 3: Write `ModConfig.cs` — the talent-point formula

**Files:**
- Modify (rewrite): `unity/FasterPetTalents/ModConfig.cs`

- [ ] **Step 1: Write the config singleton + formula**

The formula `clamp(level - 1, 0, talentCount)` is the single source of truth,
called by both Harmony prefixes in Task 4. Plain integer math (no
`Unity.Mathematics` needed). Hardcoded constants because the RoslynCSharp
sandbox blocks `System.IO` (no runtime `config.json`); the singleton shape
mirrors `FasterTalents.ModConfig` so a future loader could drop in.

```csharp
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
```

- [ ] **Step 2: Sanity-check the formula values against the spec table**

Confirm by reading: `PointsAtLevel(1)=0`, `(2)=1`, `(3)=2`, `(10)=9`, `(11)=9`
(clamped). Matches the spec's table (level 1 → 0, level 10 → 9). No build yet —
the compile gate is Task 6.

---

## Task 4: Write `PetTalentPointFormulaPatch.cs` — the two Harmony prefixes

**Files:**
- Create: `unity/FasterPetTalents/PetTalentPointFormulaPatch.cs`
- Create: `unity/FasterPetTalents/PetTalentPointFormulaPatch.cs.meta`

- [ ] **Step 1: Write the patch source**

`PetExtensions`, `ContainedObjectsBuffer`, `GetLevelFromXP`, and
`GetSpentTalentPoints` are all in the **global namespace** (verified in the
decompile), so — exactly like `faster-talents` — no game-type `using` is needed
beyond `HarmonyLib` and `UnityEngine`. Harmony matches prefix parameter names to
the original method's parameters: `GetTotalTalentPoints(int currentXp)` and
`GetAvailableTalentPoints(int currentXp, ContainedObjectsBuffer
containedPetObject)`.

```csharp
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
            if (!ModConfig.Instance.enabled) return true;   // run original

            int level = PetExtensions.GetLevelFromXP(currentXp);
            __result = ModConfig.Instance.PointsAtLevel(level);
            return false;   // skip original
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
            if (!ModConfig.Instance.enabled) return true;   // run original

            int level = PetExtensions.GetLevelFromXP(currentXp);
            int total = ModConfig.Instance.PointsAtLevel(level);
            __result = total - PetExtensions.GetSpentTalentPoints(containedPetObject);
            return false;   // skip original
        }
    }
}
```

- [ ] **Step 2: Create the `.meta` GUID carrier for the new source file**

Unity needs a `.meta` with a unique GUID for every asset. Generate one:

```bash
cd faster-pet-talents
NEWG=$(uuidgen | tr -d - | tr 'A-Z' 'a-z')
printf 'fileFormatVersion: 2\nguid: %s\n' "$NEWG" \
  > unity/FasterPetTalents/PetTalentPointFormulaPatch.cs.meta
```

Verify the GUID is unique within the mod:

```bash
grep -rh '^guid:' unity | sort | uniq -d && echo "DUPLICATE!" || echo "all unique"
```
Expected: `all unique`.

---

## Task 5: Write `FasterPetTalentsMod.cs` — the IMod bootstrap

**Files:**
- Modify (rewrite): `unity/FasterPetTalents/FasterPetTalentsMod.cs`

- [ ] **Step 1: Write the bootstrap**

The PugMod loader instantiates this and calls the `IMod` lifecycle;
`[HarmonyPatch]` classes are auto-discovered (no `PatchAll()`). No
`BurstDisabler` call — the patch targets are a plain managed static class.

```csharp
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
```

- [ ] **Step 2: Confirm the `.asset` points the loader at this class**

The ModBuilder discovers the `IMod` by assembly scan, not by name in the
`.asset`; no edit needed. Just confirm the metadata block is correct:

```bash
sed -n '/metadata:/,/dependencies:/p' unity/FasterPetTalents.asset
```
Expected: `name: FasterPetTalents`, `displayName: Faster Pet Talents`,
`requiredOn: 3`, `dependencies: []`.

- [ ] **Step 3: Commit the source**

```bash
git add unity
git commit -m "feat: pet talent-point formula patch + config + bootstrap"
```

---

## Task 6: First build — cache reset + compile gate

This is the "test" for a Core Keeper mod: a clean ModBuilder batchmode build
proves the patch targets resolve against the game DLLs and pass the RoslynCSharp
sandbox. The first build of a newly symlinked mod needs the SDK's stale asset
caches cleared, or `ModBuilder.BuildMod` emits `files: []` despite correct
`.meta`s.

**Preconditions:** The Unity Editor must be **closed** (it locks the project
during batchmode). On macOS the `corekeeper-patch` must be applied to the
installed game's `PugMod.Loader.dll` (re-applied after any game update).

- [ ] **Step 1: Clear the SDK asset caches (first-build requirement for a new
  symlinked mod)**

```bash
cd faster-pet-talents
direnv exec . bash -c '
  rm -rf "$SDK_PATH/Library/SourceAssetDB" \
         "$SDK_PATH/Library/Bee" \
         "$SDK_PATH/Library/ScriptAssemblies" \
         "$SDK_PATH/Library/ArtifactDB" \
         "$SDK_PATH/Library/Artifacts"
  echo "caches cleared"
'
```
Expected: `caches cleared`.

- [ ] **Step 2: Run the build (auto-links via `link.sh`, then ModBuilder batchmode)**

The full log is noisy; tee it so it survives for diagnosis.

```bash
cd faster-pet-talents
mkdir -p "$HOME/Library/Caches/faster-pet-talents-build/"
direnv exec . bash -c '../utils/build.sh 2>&1' \
  | tee "$HOME/Library/Caches/faster-pet-talents-build/build.log" | tail -40
```
Expected: ends with the build script's success line (`✓ Build complete` or
equivalent) and no `error CS####` / `CompileFailed`.

- [ ] **Step 3: Verify the built manifest actually contains the compiled scripts**

```bash
OUT="$HOME/Library/Caches/faster-pet-talents-build"
find "$OUT" -name ModManifest.json -exec sh -c 'echo "--- {} ---"; cat "{}"' \;
```
Expected: a `ModManifest.json` whose `files` array is **non-empty** and lists
the mod's scripts (not `files: []`). An empty list means the cache reset in Step
1 didn't take — re-run Step 1 + Step 2 with the Editor closed.

- [ ] **Step 4: Confirm the patch classes registered (no silent compile failure)**

```bash
grep -nE "FasterPetTalents|PetTotalTalentPointsPatch|CompileFailed|error CS" \
  "$HOME/Library/Caches/faster-pet-talents-build/build.log" | tail -20
```
Expected: the build references `FasterPetTalents`; no `CompileFailed` / `error CS` lines.

---

## Task 7: In-game verification (fake-ID dev install)

On macOS, `build.sh` auto-runs `install-macos.sh`, placing the build into the
fake-ID locations (`FAKE_MOD_ID=9999994`) so the loader picks it up next launch.
Do **not** open the in-game Mods menu while the fake-ID install is active (it
triggers a mod.io sync that wipes the local files).

- [ ] **Step 1: Launch Core Keeper and load a world with a pet**

Launch the game (via CrossOver). Equip a pet (any hatched pet). If no leveled
pet is available, a fresh pet starts at level 1.

- [ ] **Step 2: Confirm the mod loaded**

In the game's `Player.log`, confirm the init line:

```
[FasterPetTalents] Mod initialized. enabled=True, talentCount=9
[FasterPetTalents] PetTotalTalentPointsPatch loaded.
```
If these are absent, the mod did not load — check `Player.log` for `Loading mod
with ID 9999994` and for `CompileFailed`.

- [ ] **Step 3: Verify the talent budget in the pet talent UI**

Open the pet talent screen. Confirm the **available talent points** shown equals
`pet level − 1`:
- Level 1 (fresh hatch): **0** available (same as vanilla).
- Level 2: **1** available (same as vanilla — shared start level).
- **Level 3: 2 available** — this is the first observable difference from
  vanilla (vanilla shows 1). This is the minimal smoke test for the formula.

To verify the full "all 9 at max" outcome without grinding to level 10, use the
in-game dev/Quantum console (if enabled) to grant pet XP, or test on an existing
max-level pet: at level 10 the UI must show **9** available and allow filling
**all 9** talents with **no leftover** "1 available" phantom afterward.

- [ ] **Step 4: Confirm nothing else changed**

- Pet level-up feedback still fires (the "level N" chat line, the talent-gain
  puff, the success tone) on each level — unchanged, because it is level-driven.
- Pet damage is unchanged (we did not patch `GetLevelFromXP` / `GetDamage`).

- [ ] **Step 5: Record the result**

If verification passes, note it in the CHANGELOG (Task 8). If the budget is
wrong or the mod didn't load, debug via `Player.log` before proceeding (use the
`superpowers:systematic-debugging` skill).

---

## Task 8: Finalize docs and release notes

**Files:**
- Modify (rewrite): `CHANGELOG.md`, `README.md`, `CLAUDE.md` (copied from the
  template in Task 1, still SCPE-specific).

- [ ] **Step 1: Write `CHANGELOG.md`**

The version + body here become the published modfile version/changelog (the
publish path reads the topmost `## [x.y.z]`). Start pre-1.0 like the
item-checklist precedent.

```bash
cat > CHANGELOG.md <<'EOF'
# Changelog

## [0.9.0]

Initial release.

- Pets earn one talent point per level starting at level 2 instead of one
  per two levels, reaching all 9 talents at the level-10 cap (vanilla: 5).
- `clamp(level - 1, 0, 9)` budget formula; pet levelling, level-up feedback,
  and pet damage are unchanged.
EOF
```

- [ ] **Step 2: Write `README.md`** (player-facing; English per project convention)

```bash
cat > README.md <<'EOF'
# Faster Pet Talents

A Core Keeper mod that lets a pet fill its **entire talent tree** by max level.

Vanilla grants a pet one talent point every two levels — only 5 points by the
level-10 cap, enough for 5 of its 9 talents. This mod grants **one point per
level from level 2** (`clamp(level - 1, 0, 9)`): the same start as vanilla,
accelerating to exactly 9 points at level 10 so every talent can be unlocked.

Pet levelling, level-up feedback, and pet combat damage are untouched — only
the talent-point budget changes.

This is the pet-side companion to the **Faster Talents** mod (which does the
same for the player's skill talents).

## Compatibility

- Personal-use, non-commercial only (Pugstorm EULA).
- Client-and-server mod; no dependencies.

## Build & install

See the shared build/install docs in the parent `core_keeper/` project
(`../utils/build.sh`, `../utils/upload.sh`).
EOF
```

- [ ] **Step 3: Write the mod-specific `CLAUDE.md`**

```bash
cat > CLAUDE.md <<'EOF'
# CLAUDE.md — Faster Pet Talents

Mod-specific guidance. Shared Core Keeper modding conventions (build scripts,
SDK quirks, macOS/CrossOver loader, sandbox rules) live in the parent
`../CLAUDE.md` — read that first.

## What this mod does

Raises the pet talent-point budget so a pet can fill all 9 of its talents by
max level. Vanilla `PetExtensions.GetTotalTalentPoints(xp) = floor(level / 2)`
(5 at the level-10 cap); this mod uses `clamp(level - 1, 0, 9)` (9 at level 10,
first point at level 2 — same start as vanilla).

## Patch targets (`PetTalentPointFormulaPatch.cs`)

- **`PetExtensions.GetTotalTalentPoints(int)`** — primary prefix; the talent
  budget the pet talent UI gate (`PetTalentUIElement.CanPlacePoints`) reads.
- **`PetExtensions.GetAvailableTalentPoints(int, ContainedObjectsBuffer)`** —
  defensive prefix for the available-count display, in case the JIT inlines
  the one-line `GetTotalTalentPoints` into this combiner.

Both are plain managed static methods in the **global namespace** (no `using`
for game types needed). No `BurstDisabler`: nothing here is Burst-compiled.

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
`enabled` (master switch → vanilla fall-through) and `talentCount = 9` (the
upper clamp / forward-protection if a future build raises pet max level).
EOF
```

- [ ] **Step 4: Commit the docs**

```bash
git add CHANGELOG.md README.md CLAUDE.md
git commit -m "docs: changelog, readme, mod CLAUDE for faster-pet-talents"
```

- [ ] **Step 5 (optional, later): Publish to mod.io**

Only after in-game verification passes and the user decides to release:

```bash
direnv exec . bash -c '../utils/upload.sh --dry-run'   # validate first
direnv exec . bash -c '../utils/upload.sh'             # creates hidden profile + writes <Mod>_modio.asset
```
A new mod.io profile is created **hidden** — review on the website and switch to
visible manually. The real mod ID is written into
`unity/FasterPetTalents/Editor/FasterPetTalents_modio.asset` (commit it).

---

## Self-Review

**Spec coverage:**
- Formula `clamp(level-1,0,9)` → Task 3. ✓
- Two prefixes (`GetTotalTalentPoints` primary + `GetAvailableTalentPoints`
  defensive) → Task 4. ✓
- No Burst / no popup / no localization → Tasks 4–5 (bootstrap has no
  BurstDisabler; no extra patch files). ✓
- Config (`enabled`, `talentCount`) → Task 3. ✓
- Identity `faster-pet-talents`/`FasterPetTalents`/`Faster Pet Talents`,
  `FAKE_MOD_ID=9999994` → Tasks 1–2. ✓
- No `Data/` asset, no modio asset until publish, gitignored shared-helper metas
  → Task 1 (deliberate omissions documented). ✓
- Verification (build compile gate + in-game) → Tasks 6–7. ✓

**Placeholder scan:** No TBD/TODO; all code blocks and commands are literal. The
real mod logo is left as the copied placeholder `logo.png` — acceptable for a
dev build and an explicit optional polish (the player mod shipped without a
bespoke logo initially too).

**Type/name consistency:** `ModConfig.PointsAtLevel(int)` defined in Task 3 is
the only formula entry point and is called identically in both prefixes in Task
4. Class names `PetTotalTalentPointsPatch` / `PetAvailableTalentPointsPatch` are
used consistently. Namespace `FasterPetTalents` throughout. Patch targets match
the verified decompile signatures.
