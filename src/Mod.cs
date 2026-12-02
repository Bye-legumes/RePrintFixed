using HarmonyLib;
using KMod;

namespace RePrintFixed
{
    public sealed class RePrintFixedMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            SlotLayout.Load();
            base.OnLoad(harmony);
            Debug.Log("[RePrintFixed] Loaded.");
        }
    }
}
