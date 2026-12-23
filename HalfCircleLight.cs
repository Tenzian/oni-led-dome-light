using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace OniLEDDomeLight
{
    // A light shape the game does not have: the half of a circle that is on the side the light
    // faces (Light2D.LightDirection), including the row along the surface it is mounted on. The game
    // handles an unknown shape as a light that only reaches its own cell and draws no rays, so the
    // patches below supply the rest.
    internal static class HalfCircleLight
    {
        // Well clear of the values PLib hands out to other mods, which count up from Quad.
        public const LightShape Shape = (LightShape)1000;
    }

    [HarmonyPatch(typeof(DiscreteShadowCaster), nameof(DiscreteShadowCaster.GetVisibleCells), typeof(int), typeof(List<int>), typeof(int), typeof(int), typeof(DiscreteShadowCaster.Direction), typeof(LightShape), typeof(bool))]
    public static class DiscreteShadowCaster_GetVisibleCells_Patch
    {
        public static void Postfix(int cell, List<int> visiblePoints, int range, DiscreteShadowCaster.Direction direction, LightShape shape, bool canSeeThroughTransparent)
        {
            if (shape != HalfCircleLight.Shape)
            {
                return;
            }

            var circle = ListPool<int, LightGridManager.LightGridEmitter>.Allocate();
            DiscreteShadowCaster.GetVisibleCells(cell, circle, range, LightShape.Circle, canSeeThroughTransparent);

            var origin = Grid.CellToXY(cell);
            var facing = DiscreteShadowCaster.DirectionToVector(direction);
            foreach (var lit in circle)
            {
                var xy = Grid.CellToXY(lit);

                // The game has already added the origin cell itself.
                if (lit != cell && (xy.x - origin.x) * facing.x + (xy.y - origin.y) * facing.y >= 0)
                {
                    visiblePoints.Add(lit);
                }
            }

            circle.Recycle();
        }
    }

    // The extents are the area watched for tiles being built or dug, which changes the shadows.
    [HarmonyPatch(typeof(Light2D), "ComputeExtents")]
    public static class Light2D_ComputeExtents_Patch
    {
        public static void Postfix(Light2D __instance, ref Extents __result)
        {
            if (__instance.shape != HalfCircleLight.Shape)
            {
                return;
            }

            var origin = Grid.CellToXY(Grid.PosToCell(__instance.transform.GetPosition() + (Vector3)__instance.Offset));
            var range = (int)__instance.Range;
            __result = new Extents(origin.x - range, origin.y - range, 2 * range + 1, 2 * range + 1);
        }
    }

    // Draws the rays: the game's circle rays on half a quad, turned to face with the light.
    [HarmonyPatch(typeof(LightBuffer), "LateUpdate")]
    public static class LightBuffer_LateUpdate_Patch
    {
        private static readonly AccessTools.FieldRef<LightBuffer, Camera> BufferCamera =
            AccessTools.FieldRefAccess<LightBuffer, Camera>("Camera");

        private static Mesh halfQuad;

        public static void Postfix(LightBuffer __instance)
        {
            if (PropertyTextures.instance == null)
            {
                return;
            }

            var visible = GridVisibleArea.GetVisibleAreaExtended((int)__instance.largestLightRange + 4);
            foreach (var light in Components.Light2Ds.Items)
            {
                if (light == null || light.shape != HalfCircleLight.Shape || !light.drawOverlay || !visible.Contains(light.cachedCell))
                {
                    continue;
                }

                // The rest of the block was filled in by the game's own pass just before this one.
                light.materialPropertyBlock.SetColor("_TintColor", light.overlayColour);

                var position = light.transform.GetPosition() + (Vector3)light.Offset;
                var turn = -90f * ((int)light.LightDirection - (int)DiscreteShadowCaster.Direction.South);
                var matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, 0f, turn), Vector3.one * light.Range);
                Graphics.DrawMesh(HalfQuad(), matrix, __instance.CircleMaterial, LayerMask.NameToLayer("Lights"), BufferCamera(__instance), 0, light.materialPropertyBlock);
            }
        }

        // The lower half of the quad the game draws circle rays on.
        private static Mesh HalfQuad()
        {
            if (halfQuad == null)
            {
                halfQuad = new Mesh
                {
                    name = "Half Light Mesh",
                    vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 0f), new Vector3(1f, -1f), new Vector3(1f, 0f) },
                    uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(1f, 0f), new Vector2(1f, 0.5f) },
                    triangles = new[] { 0, 1, 2, 2, 1, 3 },
                    bounds = new Bounds(Vector3.zero, new Vector3(float.MaxValue, float.MaxValue, float.MaxValue)),
                };
            }

            return halfQuad;
        }
    }
}
