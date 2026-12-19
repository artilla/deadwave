using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    // A single graphic on the original aim anchor. The dark edging works on bright AR backgrounds.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PrecisionSight : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float unit = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) / 60f;
            void Quad(Vector2 a, Vector2 b, float width, Color tint)
            {
                Vector2 n = Vector2.Perpendicular((b - a).normalized) * (width * .5f);
                int start = vh.currentVertCount;
                vh.AddVert((a-n)*unit, tint, Vector2.zero);
                vh.AddVert((a+n)*unit, tint, Vector2.zero);
                vh.AddVert((b+n)*unit, tint, Vector2.zero);
                vh.AddVert((b-n)*unit, tint, Vector2.zero);
                vh.AddTriangle(start, start+1, start+2);
                vh.AddTriangle(start, start+2, start+3);
            }
            Color ink = new Color32(5,16,20,230);
            Vector2 axis = Vector2.up;
            for (int i=0; i<4; i++)
            {
                Vector2 side = Vector2.Perpendicular(axis);
                Quad(axis*10,axis*25,6,ink);
                Quad(axis*11,axis*24,3,color);
                Quad(axis*17 + side*10,axis*10 + side*17,5,ink);
                Quad(axis*17 + side*10,axis*10 + side*17,2,color);
                axis = side;
            }
            Quad(Vector2.left*3.6f,Vector2.right*3.6f,7.2f,ink);
            Quad(Vector2.left*2,Vector2.right*2,4,Color.white);
        }
    }
}
