using HarmonyLib;
using UnityEngine;

namespace OniLEDDomeLight
{
    // The game rotates a building's art but not its light, so this turns the light, or the placement
    // preview of it, to face the same way.
    public sealed class DomeLightOrientation : KMonoBehaviour
    {
        // Height above the bottom of the tile that the light and its rays come from, in the
        // unrotated (ceiling mounted) art: where the glass meets the housing.
        private const float GlassHeight = 0.63f;

        private static readonly AccessTools.FieldRef<LightShapePreview, int> PreviousCell =
            AccessTools.FieldRefAccess<LightShapePreview, int>("previousCell");

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.Rotated, OnRotated);
            Apply();
        }

        private void Apply()
        {
            var orientation = TryGetComponent(out Rotatable rotatable) ? rotatable.GetOrientation() : Orientation.Neutral;

            // Both enums step clockwise, and the unrotated light faces down.
            var facing = (DiscreteShadowCaster.Direction)(((int)DiscreteShadowCaster.Direction.South + (int)orientation) % 4);

            if (TryGetComponent(out Light2D light))
            {
                var vector = DiscreteShadowCaster.DirectionToVector(facing);
                var centre = new Vector3(0f, 0.5f);
                light.LightDirection = facing;
                light.Direction = new Vector2(vector.x, vector.y);
                light.Offset = centre + Rotatable.GetRotatedOffset(new Vector3(0f, GlassHeight) - centre, orientation);
                light.FullRefresh();
            }

            if (TryGetComponent(out LightShapePreview preview))
            {
                preview.direction = facing;

                // The preview is only redrawn when it moves to another cell.
                PreviousCell(preview) = -1;
            }
        }

        private void OnRotated(object data)
        {
            Apply();
        }
    }
}
