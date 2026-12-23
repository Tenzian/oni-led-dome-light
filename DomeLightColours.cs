using System.Collections.Generic;
using Database;
using HarmonyLib;

namespace OniLEDDomeLight
{
    internal static class DomeLightColours
    {
        // The building without a blueprint has white glass, so White is not also a blueprint.
        public const string DefaultAnimFile = "ledDomeLightWhite_kanim";

        // Vanilla lights run at about 0.55 per channel, not 1, so full-strength colours would
        // out-shine them.
        private const double LightStrength = 0.6;

        // The glass colours must match tools/GenerateAnims.cs, which paints the art. The picker sorts
        // the blueprints alphabetically itself, so the order here does not show in game.
        public static readonly IReadOnlyList<DomeLightColour> All = new[]
        {
            new DomeLightColour("Red", 255, 40, 40),
            new DomeLightColour("Orange", 255, 140, 0),
            new DomeLightColour("Yellow", 255, 235, 40),
            new DomeLightColour("Green", 40, 230, 70),
            new DomeLightColour("Cyan", 0, 233, 255),
            new DomeLightColour("Blue", 50, 90, 255),
            new DomeLightColour("Violet", 150, 60, 255),
            new DomeLightColour("Magenta", 255, 0, 220),
        };

        internal static string ToLightHex(byte r, byte g, byte b)
        {
            return string.Format(
                "{0:X2}{1:X2}{2:X2}",
                (int)System.Math.Round(r * LightStrength),
                (int)System.Math.Round(g * LightStrength),
                (int)System.Math.Round(b * LightStrength));
        }
    }

    internal readonly struct DomeLightColour
    {
        public DomeLightColour(string name, byte r, byte g, byte b)
        {
            Name = name;
            AnimFile = "ledDomeLight" + name + "_kanim";
            FacadeId = LedDomeLightConfig.Id + "_" + name;
            LightHex = DomeLightColours.ToLightHex(r, g, b);
        }

        public string Name { get; }

        public string AnimFile { get; }

        public string FacadeId { get; }

        // Used for both the light itself and the rays drawn around it.
        public string LightHex { get; }
    }

    // Runs before BuildingFacades.PostProcess, which is what attaches each facade to its prefab.
    [HarmonyPatch(typeof(PermitResources), nameof(PermitResources.PostProcess))]
    public static class PermitResources_PostProcess_Patch
    {
        public static void Prefix(PermitResources __instance)
        {
            var facades = __instance.BuildingFacades;
            var blueprints = Blueprints.Get().all.buildingFacades;
            foreach (var colour in DomeLightColours.All)
            {
                var name = colour.Name + " " + LedDomeLightConfig.DisplayName;
                var description = "An LED Dome Light with " + colour.Name.ToLowerInvariant() + " glass that glows the same colour.";
                var data = new Dictionary<string, string>
                {
                    { BuildingFacadeCustomData.DATA_KEY_LIGHT_COLOR, colour.LightHex },
                    { BuildingFacadeCustomData.DATA_KEY_LIGHT_OVERLAY_COLOR, colour.LightHex },
                };

                facades.Add(colour.FacadeId, name, description, PermitRarity.Universal, LedDomeLightConfig.Id, colour.AnimFile, data: data);

                // PermitResources copied the facade lists in its constructor, so the new one is not
                // in its flat list until it is added there too.
                __instance.resources.Add(facades.resources[facades.resources.Count - 1]);
                blueprints.Add(new BuildingFacadeInfo(colour.FacadeId, name, description, PermitRarity.Universal, LedDomeLightConfig.Id, colour.AnimFile, data: data));
            }
        }
    }
}
