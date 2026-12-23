using HarmonyLib;
using KMod;
using STRINGS;

namespace OniLEDDomeLight
{
    public sealed class LedDomeLightMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            // The base implementation applies every [HarmonyPatch] class in this assembly.
            base.OnLoad(harmony);

            var prefix = "STRINGS.BUILDINGS.PREFABS." + LedDomeLightConfig.Id.ToUpperInvariant() + ".";
            Strings.Add(prefix + "NAME", UI.FormatAsLink(LedDomeLightConfig.DisplayName, LedDomeLightConfig.Id));
            Strings.Add(prefix + "DESC", "A sealed dome lamp that is as happy at the bottom of a water tank as it is on a bedroom wall.");
            Strings.Add(prefix + "EFFECT", "Emits " + UI.FormatAsLink("Light", "LIGHT") + " in a half circle away from the surface it is mounted on, without making heat. Works submerged.");

            Debug.Log("[oni-led-dome-light] OnLoad: mod loaded, Harmony patches applied");
        }
    }

    // Db.Initialize is where the research tree is built, and is before the build menu is used.
    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    public static class Db_Initialize_Patch
    {
        public static void Postfix()
        {
            ModUtil.AddBuildingToPlanScreen("Furniture", LedDomeLightConfig.Id, "lights", CeilingLightConfig.ID);
            Db.Get().Techs.Get("Catalytics").unlockedItemIDs.Add(LedDomeLightConfig.Id);
        }
    }
}
