using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeadWave
{
    // Dedicated portrait rig. No scene lights or layer edits on the AR cameras.
    internal sealed class ZedPortrait : IDisposable
    {
        internal enum Pose { Quiet, Victory, Photographer }
        readonly Dictionary<string,Transform> parts = new();
        readonly Dictionary<string,Material> materials = new();
        readonly Transform model, spine, head, mount;
        readonly Quaternion neutral, upright;
        readonly Vector3 stand;
        readonly Camera lens;
        readonly Arm[] arms = new Arm[2];
        readonly LineRenderer[] straps = new LineRenderer[2];
        readonly SkinnedMeshRenderer face;
        readonly int pucker, blink, wink, brow, smirk, jaw;
        internal RenderTexture Image { get; }

        // Capturing the imported world bind makes the solver independent of FBX bone roll.
        readonly struct Joint
        {
            internal readonly Transform node;
            readonly Quaternion bind;
            internal Joint(Transform t) {node=t; bind=t.rotation;}
            internal void Rotate(Quaternion pose) => node.rotation=pose*bind;
        }

        sealed class Arm
        {
            internal readonly Joint upper, lower, hand;
            readonly Joint[,] joints=new Joint[5,3];
            internal readonly float sign;
            static readonly string[] Names={"Index","Middle","Ring","Pinky","Thumb"};

            internal Arm(Dictionary<string,Transform> bones, string side)
            {
                upper=new Joint(bones["Upper"+side]);
                lower=new Joint(bones["Lower"+side]);
                hand=new Joint(bones["Hand"+side]);
                sign=side=="L"?-1:1;
                for(int i=0;i<5;i++)
                    for(int k=0;k<3;k++)
                        joints[i,k]=new Joint(bones[Names[i]+(k+1)+side]);
            }

            internal void PoseHand(Quaternion frame, Pose gesture, float lift, Vector3 forearm)
            {
                // Raise through the camera-facing half circle, without a quaternion flip at 180 degrees.
                bool grip=gesture==Pose.Photographer;
                float yaw=Mathf.Lerp(54,grip?67:0,lift)*sign;
                Quaternion palm=frame*Quaternion.AngleAxis(yaw,Vector3.up)
                    * Quaternion.AngleAxis(Mathf.Lerp(13,grip?180:178,lift),Vector3.right);
                // Swing into the elbow-to-hand axis after applying forearm roll. A direct
                // rotation from world down flips the skin when a raised wrist passes vertical.
                lower.Rotate(Quaternion.FromToRotation(palm*Vector3.down,forearm)*palm);
                hand.Rotate(palm);
                for(int d=0;d<5;d++)
                {
                    bool thumb=d==4;
                    bool extended=!grip && (d==0||(d==1&&gesture==Pose.Victory));
                    float spread=0;
                    if(thumb)spread=grip?30:50;
                    else if(extended&&gesture==Pose.Victory)spread=d==0?-25:21;
                    float bend=0;
                    for(int j=0;j<3;j++)
                    {
                        float relaxed=thumb?4:j==1?18:10;
                        float flex=thumb?(grip?12:28):extended?(j==0?-3:4):
                            grip?(j==0?18+d*4:j==1?55:28):(j==0?68:j==1?86:57);
                        bend+=Mathf.Lerp(relaxed,flex,lift);
                        joints[d,j].Rotate(palm*Quaternion.AngleAxis(lift*spread*sign,Vector3.forward)
                            * Quaternion.AngleAxis(-bend,Vector3.right));
                    }
                }
            }
        }

        internal ZedPortrait(Transform owner, int width=720, int height=1000)
        {
            Vector3 origin = owner ? new Vector3(0,-800,0) : Vector3.zero;
            if(owner)
            {
                lens = new GameObject("ZED • portrait lens",typeof(Camera)).GetComponent<Camera>();
                lens.enabled = false;
                lens.transform.SetParent(owner,false);
                lens.transform.position = origin + new Vector3(0,1.47f,-1.5f);
                lens.orthographic = true;
                lens.orthographicSize = .387f;
                lens.nearClipPlane = .5f;
                lens.farClipPlane = 2.2f;
                lens.cullingMask = 1 << 31;
                lens.clearFlags = CameraClearFlags.SolidColor;
                lens.backgroundColor = Color.clear;
                lens.allowHDR = false;
                Image = new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
                Image.Create();
                lens.targetTexture = Image;
            }
            model = Object.Instantiate(Resources.Load<GameObject>("LastSelfie/Zed"),owner,false).transform;
            model.gameObject.SetActive(false);
            foreach(var p in model.GetComponentsInChildren<Transform>(true))
            {
                parts[p.name] = p;
                p.gameObject.layer = owner ? 31 : 0;
            }
            // Generic avatar remains usable with an Animator in other scenes. This instance
            // receives an explicit pose immediately before each portrait is rendered.
            var animator=model.GetComponentInChildren<Animator>(true);
            if(animator)animator.enabled=false;
            spine=parts["Spine"];
            head=parts["Head"];
            mount=parts["LensMount"];
            var up=parts["Chest"].position-spine.position;
            var forward=Vector3.ProjectOnPlane(mount.position-spine.position,up);
            model.rotation=Quaternion.Inverse(Quaternion.LookRotation(-forward,up))*model.rotation;
            model.localScale*=.214f/up.magnitude;
            model.position+=origin+Vector3.up*1.04f-spine.position;
            neutral=spine.rotation;
            upright=head.rotation;
            stand=spine.position;

            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(r.sharedMesh.blendShapeCount>0)face=r;
                r.updateWhenOffscreen=true;
                var slots = r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var source = slots[i];
                    string key = source.name;
                    if (!materials.TryGetValue(key,out var mat))
                    {
                        mat = new Material(Resources.Load<Shader>("LastSelfie/ZedPortrait"));
                        if (key == "Expression" || key == "Weave")
                            mat.mainTexture = Resources.Load<Texture2D>("LastSelfie/"+key);
                        else if(source.HasProperty("_Color")) mat.SetColor("_Tint",source.color);
                        ZedSurface.Configure(mat,key);
                        materials.Add(key,mat);
                    }
                    slots[i]=mat;
                }
                r.sharedMaterials=slots;
            }
            int Shape(string key)
            {
                var mesh=face.sharedMesh;
                for(int i=0;i<mesh.blendShapeCount;i++)
                {
                    var name=mesh.GetBlendShapeName(i);
                    if(name==key||name.EndsWith("."+key,StringComparison.Ordinal))return i;
                }
                throw new InvalidOperationException("ZED facial shape missing: "+key);
            }
            pucker=Shape("Pucker");blink=Shape("Blink");wink=Shape("Wink");
            brow=Shape("BrowRaise");smirk=Shape("Smirk");jaw=Shape("JawOpen");
            arms[0]=new Arm(parts,"L");
            arms[1]=new Arm(parts,"R");
        }

        void Reach(Arm arm, Pose gesture, float lift, Quaternion frame)
        {
            float s=arm.sign;
            Vector3 start=arm.upper.node.position;
            var rest=spine.position+frame*new Vector3(s*.218f,-.217f,-.094f);
            Vector3 target;
            if(gesture==Pose.Photographer)target=mount.position+frame*new Vector3(s*.093f,-.10f,.006f);
            else if(gesture==Pose.Quiet)
            {
                var mouth=head.position+(head.rotation*Quaternion.Inverse(upright))*new Vector3(0,.005f,-.126f);
                target=mouth+frame*new Vector3(-.030f,-.16f,-.019f);
            }
            else target=spine.position+frame*new Vector3(.154f,.452f,-.168f);
            Vector3 end=Vector3.Lerp(rest,target,lift);
            end+=new Vector3(s*.047f,0,-.128f)*(4*lift*(1-lift));
            Vector3 dir=(end-start).normalized;
            float dist=Mathf.Clamp(Vector3.Distance(start,end),.046f,.599f);
            float along=(.31f*.31f-.29f*.29f+dist*dist)/(2*dist);
            Vector3 bend=Vector3.ProjectOnPlane(new Vector3(s*.78f,-1,-.29f),dir).normalized;
            Vector3 joint=start+dir*along+bend*Mathf.Sqrt(Mathf.Max(0,.31f*.31f-along*along));
            arm.upper.Rotate(Quaternion.FromToRotation(Vector3.down,joint-start));
            arm.PoseHand(frame,gesture,lift,end-joint);
        }

        internal void Frame(SelfieFraming.Shot shot,float entrance)
        {
            // Pan the orthographic lens, keeping the hat lettering and gestures
            // unmirrored on either side. The final lean puts the head 12 cm left of the root.
            float h=shot.height;
            lens.orthographicSize=h/2;
            lens.aspect=(float)Image.width/Image.height;
            float width=h*lens.aspect;
            float x=Mathf.Lerp(shot.x<.5f?-.32f:width+.32f,shot.x*width+.12f,entrance);
            float top=Mathf.Lerp(.57f,shot.top,entrance);
            lens.transform.position=new Vector3(.5f*width-x,-800+1.83f+(top-.5f)*h,-1.5f);
        }

        void HangStraps(Transform camera)
        {
            // Attach both ends in world space. Leave slack when he brings the camera up.
            var frame=spine.rotation*Quaternion.Inverse(neutral);
            for(int i=0;i<2;i++)
            {
                var line=straps[i];
                if(!line)
                {
                    var go=new GameObject("Camera strap");
                    go.layer=camera.gameObject.layer;
                    go.transform.SetParent(camera,false);
                    line=straps[i]=go.AddComponent<LineRenderer>();
                    line.sharedMaterial=materials["Rubber"];
                    line.generateLightingData=true;
                    line.widthMultiplier=.006f;
                    line.useWorldSpace=false;
                    line.positionCount=18;
                }
                float s=i==0?-1:1;
                // Guide the webbing over the collar before gravity acts on the free span.
                var neck=spine.position+frame*new Vector3(s*.065f,.433f,-.027f);
                var rim=spine.position+frame*new Vector3(s*.078f,.408f,-.123f);
                var start=spine.position+frame*new Vector3(s*.079f,.387f,-.149f);
                var end=camera.position+frame*new Vector3(s*.067f,.02f,-.002f);
                line.SetPosition(0,camera.InverseTransformPoint(neck));
                line.SetPosition(1,camera.InverseTransformPoint(rim));
                var slack=Mathf.InverseLerp(.19f,.41f,Vector3.Dot(camera.position-spine.position,frame*Vector3.up));
                var bow=frame*new Vector3(s*Mathf.Lerp(.005f,.031f,slack),-Mathf.Lerp(.005f,.179f,slack),-.013f);
                for(int j=2;j<line.positionCount;j++)
                {
                    float t=(float)(j-2)/(line.positionCount-3);
                    var pos=Vector3.Lerp(start,end,t)+bow*(4*t*(1-t));
                    line.SetPosition(j,camera.InverseTransformPoint(pos));
                }
            }
        }
        internal void Render(Pose pose,float amount,float seconds)
        {
            bool photo=pose==Pose.Photographer;
            bool hush=pose==Pose.Quiet;
            float breath=Mathf.Sin(seconds*3.4f);
            spine.position=stand+Vector3.up*(.0035f*breath);
            spine.rotation=Quaternion.Euler(0,0,Mathf.Lerp(-3,9,amount))*neutral;
            head.rotation=Quaternion.Euler(2+breath,photo?-4:5,(hush?12:photo?19:25)*amount+breath)*upright;
            var frame=spine.rotation*Quaternion.Inverse(neutral);
            float expression=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.78f,amount));
            float purse=hush?expression:0;
            face.SetBlendShapeWeight(pucker,100*purse);
            materials["Expression"].SetFloat("_Pucker",purse);
            face.SetBlendShapeWeight(brow,(40+12*breath)*expression);
            face.SetBlendShapeWeight(smirk,hush?0:54*expression);
            face.SetBlendShapeWeight(jaw,hush?0:(46+25*breath)*expression);
            face.SetBlendShapeWeight(wink,photo?100*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.88f,1,amount)):0);
            face.SetBlendShapeWeight(blink,100*Mathf.Clamp01(1-Mathf.Abs(amount-.421f)*12));
            // The head peeks in first, both grips follow their one shared lens anchor.
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,photo ? .75f : .98f,amount));
            float raise=photo ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1,amount)) : 0;
            mount.position=spine.position+frame*Vector3.Lerp(
                new Vector3(0,.185f,-.156f),new Vector3(-.091f,.595f,-.248f),raise);
            HangStraps(mount);
            Reach(arms[0],pose,photo||hush?reach:0,frame);
            Reach(arms[1],pose,photo||!hush?reach:0,frame);
            model.gameObject.SetActive(true);
            if(!lens)return;
            try { lens.Render(); }
            finally { model.gameObject.SetActive(false); }
        }

        Quaternion campHead,campHand,campSpine;
        internal void InCamp(Transform camp)
        {
            Render(Pose.Victory,1,0);
            campHead=head.localRotation;
            campHand=arms[1].hand.node.localRotation;
            campSpine=spine.localRotation;
            model.SetParent(camp,false);
            model.localPosition=new Vector3(2.05f,0,MenuCamp.BarricadeZ+1.20f);
            model.localRotation=Quaternion.Euler(0,-12,0)*model.localRotation;
            model.localScale*=1.19f;
            foreach(var mat in materials.Values)ZedSurface.UseCampLighting(mat);
        }

        internal void LookAtPlayer(float time)
        {
            if(!model)return;
            float greeting=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,.8f,Mathf.Cos(time*.83f)));
            spine.localRotation=campSpine*Quaternion.Euler(1.5f*Mathf.Sin(time*2.3f),0,1.3f*Mathf.Sin(time*1.8f));
            head.localRotation=campHead*Quaternion.Euler(4*Mathf.Sin(time*2),16*(1-greeting),-9*(1-greeting));
            arms[1].hand.node.localRotation=campHand*Quaternion.Euler(0,0,greeting*17*Mathf.Sin(time*7));
            face.SetBlendShapeWeight(jaw,35+greeting*40+12*Mathf.Sin(time*3.1f));
            face.SetBlendShapeWeight(blink,100*Mathf.Clamp01(1-Mathf.Abs(time%3.86f-2.4f)*11));
        }

        public void Dispose()
        {
            if(lens)
            {
                lens.targetTexture=null;
                Object.Destroy(lens.gameObject);
            }
            if(model)Object.Destroy(model.gameObject);
            foreach(var m in materials.Values) Object.Destroy(m);
            if(Image){Image.Release(); Object.Destroy(Image);}
        }
    }
}
