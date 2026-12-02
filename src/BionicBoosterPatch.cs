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
            {
                isStartingBooster = true;
                AddTraitStrings(id);
            }
        }

        /// <summary>
        /// The game only ships STRINGS.DUPLICANTS.TRAITS.STARTWITH&lt;BOOSTER&gt;.* for its own starting boosters, so the
        /// promoted ones would show "MISSING.STRINGS...". Build them from the booster item's own (localized) strings,
        /// the same way the vanilla entries are defined.
        /// </summary>
        private static void AddTraitStrings(string boosterId)
        {
            const string traits = "STRINGS.DUPLICANTS.TRAITS.";
            string trait = traits + "STARTWITH" + boosterId.ToUpperInvariant() + ".";
            string item = "STRINGS.ITEMS.BIONIC_BOOSTERS." + boosterId.ToUpperInvariant() + ".";
            const string template = traits + "STARTWITHBOOSTER_DIG1.";

            string name = Get(item + "NAME");
            if (name == null)
                return;
            AddIfMissing(trait + "NAME", name);
            AddIfMissing(trait + "DESC", Get(item + "DESC") ?? "");

            // "Starts with a preinstalled <b>{booster}</b>", taken from a vanilla entry so it stays translated.
            string templateShort = Get(template + "SHORT_DESC");
            string templateName = Get(template + "NAME");
            string shortDesc = templateShort != null && templateName != null && templateShort.Contains(templateName)
                ? templateShort.Replace(templateName, name)
                : "Starts with a preinstalled <b>" + name + "</b>";
            AddIfMissing(trait + "SHORT_DESC", shortDesc);
            AddIfMissing(trait + "SHORT_DESC_TOOLTIP", Get(template + "SHORT_DESC_TOOLTIP") ?? "");
        }

        private static string Get(string key) => Strings.TryGet(key, out StringEntry entry) ? entry.String : null;

        private static void AddIfMissing(string key, string value)
        {
            if (!Strings.TryGet(key, out _))
                Strings.Add(key, value);
        }
    }
}
