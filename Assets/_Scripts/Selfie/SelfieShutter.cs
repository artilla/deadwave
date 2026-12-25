using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    // Vector viewfinder button at any Canvas scale.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SelfieShutter : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float r=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f;
            Color ink=new Color32(12,22,21,255);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int i=mesh.currentVertCount;
                foreach(var p in new[]{a,b,c,d})mesh.AddVert(p*r,tint,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i+2,i+3,i);
            }
            void Ring(float outer,float inner,Color tint,float y=0)
            {
                Vector2 prev=Vector2.right;
                for(int i=1;i<=60;i++)
                {
                    float phase=Mathf.PI*i/30;
                    var next=new Vector2(Mathf.Cos(phase),Mathf.Sin(phase));
                    var offset=Vector2.up*y;
                    Quad(offset+prev*inner,offset+prev*outer,offset+next*outer,offset+next*inner,tint);
                    prev=next;
                }
            }
            void Box(float x,float y,float w,float h,Color tint)
            {
                Quad(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),tint);
            }
            Ring(1,.94f,color);
            Ring(.886f,0,color);
            Box(-.435f,-.327f,.87f,.59f,ink);
            Box(-.2f,.255f,.4f,.116f,ink);
            Box(-.37f,-.264f,.74f,.464f,color);
            Ring(.207f,.139f,ink,-.028f);
        }
    }
}
