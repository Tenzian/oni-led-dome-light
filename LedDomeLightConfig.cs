using TUNING;
using UnityEngine;

namespace OniLEDDomeLight
{
    // The game finds and registers every IBuildingConfig in a mod assembly by itself. The light and
    // power sit between the Expanded Lights LED Light and the vanilla Ceiling Light.
    public sealed class LedDomeLightConfig : IBuildingConfig
    {
        public const string Id = "LEDDomeLight";

        public const string DisplayName = "LED Dome Light";

        private const int Lux = 1600;

        private const float Range = 8f;

        public override BuildingDef CreateBuildingDef()
        {
            // The first material is the one the building takes its thermal properties from.
            // OnCeiling turns with the building, so rotating it gives walls and floor too.
            var def = BuildingTemplates.CreateBuildingDef(
                Id,
                1,
                1,
                DomeLightColours.DefaultAnimFile,
                10,
                30f,
                new[] { 50f, 50f },
                new[] { "RefinedMetal", "Plastic" },
                800f,
                BuildLocationRule.OnCeiling,
                decor: new EffectorValues { amount = 5, radius = 3 },
                noise: NOISE_POLLUTION.NONE);
            def.PermittedRotations = PermittedRotations.R360;
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 5f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.Floodable = false;
            def.ViewMode = OverlayModes.Light.ID;
            def.AudioCategory = "Metal";
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(GameTags.LightSource);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LoopingSounds>();
            var light = go.AddOrGet<Light2D>();
            light.overlayColour = LIGHT2D.CEILINGLIGHT_OVERLAYCOLOR;
            light.Color = LIGHT2D.CEILINGLIGHT_COLOR;
            light.Range = Range;
            light.Angle = Mathf.PI;
            light.shape = HalfCircleLight.Shape;
            light.drawOverlay = true;
            light.Lux = Lux;
            go.AddOrGet<DomeLightOrientation>();
            go.AddOrGetDef<LightController.Def>();
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go)
        {
            var preview = go.AddComponent<LightShapePreview>();
            preview.lux = Lux;
            preview.radius = Range;
            preview.shape = HalfCircleLight.Shape;
            go.AddOrGet<DomeLightOrientation>();
        }
    }
}
