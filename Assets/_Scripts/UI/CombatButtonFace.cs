using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    // An inset disc leaves the existing joystick outline visible at any canvas scale.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CombatButtonFace : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = rectTransform.rect;
            float radius = Mathf.Min(bounds.width, bounds.height) * .45f;
            const int sides = 64;
            mesh.AddVert(bounds.center, color, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                var edge = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVert(bounds.center + edge, color, Vector2.zero);
            }
            for (int i = 1; i <= sides; i++)
                mesh.AddTriangle(0, i, i % sides + 1);
        }
    }
}
