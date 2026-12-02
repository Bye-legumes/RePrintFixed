using System.Collections.Generic;
using HarmonyLib;

namespace RePrintFixed
{
    /// <summary>
    /// A Bionic duplicant generated with an archetype (interest) gets a starting booster drawn from
    /// DUPLICANTSTATS.ARCHETYPE_BIONIC_TRAIT_COMPATIBILITY, filtered to boosters flagged as "starting boosters".
    /// Vanilla flags none of the boosters mapped to Research, Hauling, Basekeeping (Tidying) and Rocketry (Piloting),
    /// so those archetypes silently fall back to a random booster from the whole pool (e.g. Piloting -> Digging).
    /// Flag the matching boosters as starting boosters so each archetype gets its own booster.
    /// </summary>
    [HarmonyPatch(typeof(BionicUpgradeComponentConfig), nameof(BionicUpgradeComponentConfig.CreateNewUpgradeComponent))]
    internal static class BionicUpgradeComponentConfig_CreateNewUpgradeComponent_Patch
    {
        private static readonly HashSet<string> ExtraStartingBoosters = new HashSet<string>
        {
            "Booster_Research1",     // Research
            "Booster_Research2",     // Research
            "Booster_Carry1",        // Hauling, Basekeeping
            "Booster_Tidy1",         // Hauling, Basekeeping
            "Booster_Pilot1",        // Rocketry (Spaced Out)
            "Booster_PilotVanilla1", // Rocketry (base game)
        };

        private static void Prefix(string id, ref bool isStartingBooster)
        {
            if (!isStartingBooster && id != null && ExtraStartingBoosters.Contains(id))
                isStartingBooster = true;
        }
    }
}
