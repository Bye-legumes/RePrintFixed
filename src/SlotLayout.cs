using System;
using System.IO;
using KMod;

namespace RePrintFixed
{
    /// <summary>
    /// Which of the 4 printing pod slots offer a Duplicant (true) or a Care Package (false).
    /// Persisted to mods/config/RePrintFixed.slots.txt as e.g. "DIDI".
    /// </summary>
    internal static class SlotLayout
    {
        public const int SlotCount = 4;

        private static readonly bool[] isDupe = { true, false, true, false };

        private static string FilePath => Path.Combine(Manager.GetDirectory(), "config", "RePrintFixed.slots.txt");

        public static bool IsDupe(int slot) => slot < 0 || slot >= SlotCount || isDupe[slot];

        public static void Set(int slot, bool dupe)
        {
            if (slot < 0 || slot >= SlotCount)
                return;
            isDupe[slot] = dupe;
            Save();
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return;
                string text = File.ReadAllText(FilePath).Trim().ToUpperInvariant();
                for (int i = 0; i < SlotCount && i < text.Length; i++)
                    isDupe[i] = text[i] != 'I';
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RePrintFixed] Could not read slot layout: " + e.Message);
            }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                char[] chars = new char[SlotCount];
                for (int i = 0; i < SlotCount; i++)
                    chars[i] = isDupe[i] ? 'D' : 'I';
                File.WriteAllText(FilePath, new string(chars));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RePrintFixed] Could not save slot layout: " + e.Message);
            }
        }
    }
}
