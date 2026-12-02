using System.IO;
using System.Reflection;
using HarmonyLib;

namespace RePrintFixed
{
    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class Localization_Initialize_Patch
    {
        private static void Postfix()
        {
            Localization.RegisterForTranslation(typeof(STRINGS));
            var locale = Localization.GetLocale();
            if (locale != null)
            {
                string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string po = Path.Combine(dir, "translations", locale.Code + ".po");
                if (File.Exists(po))
                    Localization.OverloadStrings(Localization.LoadStringsFile(po, false));
            }
            LocString.CreateLocStringKeys(typeof(STRINGS), null);
        }
    }
}
