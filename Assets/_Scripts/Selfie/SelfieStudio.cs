using System;
using UnityEngine;
using UnityEngine.UI;
using static DeadWave.MenuTypography;
using Object=UnityEngine.Object;

namespace DeadWave
{
    internal readonly struct SelfieRecord
    {
        public readonly int day,kills,heads,progress;
        public readonly bool won;
        public readonly string badge;

        internal SelfieRecord(int day,int kills,int heads,bool won,int progress,string badge)
        {
            this.day=day;
            this.kills=kills;
            this.heads=heads;
            this.won=won;
            this.progress=progress;
            this.badge=badge;
        }
    }

    // Only this off-screen, explicitly layered composition can be exported. The AR view,
    // camera preview controls and any dialogs never enter this render target.
    internal sealed class SelfieStudio : IDisposable
    {
        readonly Camera lens;
        readonly Canvas canvas;
        readonly RawImage person,guest;
        readonly GameObject card;
        readonly Text poseText;
        readonly ZedPortrait zed;
        readonly SelfieFraming framing;
        internal float GuestCenterX {get;private set;}
        readonly bool tall;
        readonly int w,h;
        internal RenderTexture Frame {get;}
        static readonly Color Parchment=new Color32(243,231,199,255);
        static readonly Color Print=new Color32(16,29,26,255);

        RectTransform Box(Transform parent,string name,float x,float y,float width,float height) =>
            RectAt(parent,name,Middle,x+(width-w)/2,(h-height)/2-y,width,height);

        Text Type(string words,float x,float y,float width,float height,int size,Font font,Color ink,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var t=Write(Box(card.transform,words,x,y,width,height),font,words,size,ink,align);
            t.resizeTextMaxSize=size;
            t.resizeTextMinSize=size/2;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;
            return t;
        }
        void PaperStrip(float x,float y,float width,float height,Color ink) =>
            Paint(Box(card.transform,"Print",x,y,width,height),null,ink);

        internal static void SetCamp(RawImage image,bool portrait)
        {
            var background=Resources.Load<Texture2D>(portrait ? "LastSelfie/CampPortrait" : "LastSelfie/Camp");
            image.texture=background;
            float ratio=(portrait ? 9f/16 : 16f/9)*background.height/background.width;
            var uvSize=new Vector2(Mathf.Min(1,ratio),Mathf.Min(1,1/ratio));
            // Keep the watchtower in frame when trimming the portrait plate.
            image.uvRect=new Rect(Vector2.Scale(Vector2.one-uvSize,new Vector2(portrait ? .74f : .5f,.5f)),uvSize);
        }

        internal SelfieStudio(Transform owner,MenuTypography fonts,SelfieRecord record,bool tall)
        {
            this.tall=tall;
            framing=new SelfieFraming(tall);
            w=tall?1080:1920;h=tall?1920:1080;
            lens=new GameObject("Survivor ID",typeof(Camera)).GetComponent<Camera>();
            lens.transform.SetParent(owner,false);
            lens.enabled=false;
            lens.transform.position=new Vector3(0,-1200,-2);
            lens.orthographic=true;
            lens.orthographicSize=h*.0005f;
            lens.aspect=(float)w/h;
            lens.cullingMask=1<<30;
            lens.nearClipPlane=.1f;
            lens.farClipPlane=3;
            lens.allowHDR=false;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.black;
            Frame=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32);
            Frame.Create();
            lens.targetTexture=Frame;
            var sheet=RectAt(owner,"Negative",Middle,0,0,w,h);
            canvas=sheet.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=lens;
            sheet.position=new Vector3(0,-1200,0);
            sheet.localScale=Vector3.one*.001f;
            SetCamp(Paint(Fill(sheet,"Virtual camp"),null,Color.white),tall);
            zed=new ZedPortrait(owner,w,h);
            guest=Paint(Fill(sheet,"ZED"),zed.Image,Color.white);
            person=Paint(Fill(sheet,"Survivor"),null,Color.white);
            person.enabled=false;
            card=Fill(sheet,"Day record").gameObject;
            float edge=24,top=tall?h-358:h-197;
            PaperStrip(0,0,w,edge,Parchment);
            PaperStrip(0,0,edge,h,Parchment);
            PaperStrip(w-edge,0,edge,h,Parchment);
            PaperStrip(0,top,w,h-top,Parchment);
            fonts.Logo(Box(card.transform,"Logo",60,43,415,110),76);
            if (!string.IsNullOrEmpty(record.badge)&&WaveBadge.Styles.ContainsKey(record.badge)&&record.badge!="Classic")
            {
                var b=WaveBadge.Create(card.transform,record.badge,106);
                b.rectTransform.anchoredPosition=new Vector2(w/2-130,h/2-103);
                Type(record.badge.ToUpperInvariant(),w-235,155,210,44,33,fonts.caption,Paper,TextAnchor.MiddleCenter);
            }
            bool played=record.day>0;
            Type(!played?"SURVIVOR":record.won?"SURVIVED!":"DEFEAT",54,top+10,tall?604:440,163,125,fonts.headline,Print);
            Type(played?GameText.Format("DAY {0}",record.day.ToString("00")):"ZED",tall?657:493,top+10,tall?364:332,163,104,
                fonts.headline,new Color32(183,60,34,255),TextAnchor.MiddleRight);
            if(tall) PaperStrip(57,top+177,w-114,3,new Color32(148,135,111,255));
            else PaperStrip(865,top+41,3,111,new Color32(148,135,111,255));
            string stats=played?GameText.Format("{0} KILLS     /     {1} HEADSHOTS",record.kills.ToString("00"),record.heads.ToString("00")):
                GameText.Pair("DEAD WAVE","BASE CAMP");
            Type(stats,tall?58:919,top+(tall?185:34),tall?965:720,80,tall?52:43,fonts.caption,Print);
            poseText=Type("ZED",tall?58:919,top+(tall?267:103),tall?728:690,65,36,fonts.caption,Print);
            if(record.progress>=7)
            {
                for(int i=0;i<33;i++)PaperStrip(w-250+i*6,h-(tall?81:126),2+(i*13%4),tall?40:61,Print);
                PaperStrip(0,top,w,8,WaveBadge.Styles.TryGetValue(record.badge??"",out var style)?style.tint:Gold);
            }
            foreach(var t in sheet.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            card.SetActive(false);
        }
        internal static string PoseName(ZedPortrait.Pose pose) => pose switch {
            ZedPortrait.Pose.Quiet => "SHHH!",
            ZedPortrait.Pose.Victory => "CROOKED V",
            _ => "SNAP BACK"
        };

        internal void SetSubjectMask(byte[] mask,int width,int height) => framing.SetMask(mask,width,height);

        internal void Compose(Texture subject,ZedPortrait.Pose pose,float phase,float clock)
        {
            person.texture=subject;
            person.enabled=subject;
            guest.enabled=phase>0;
            var shot=framing.Place(pose);
            GuestCenterX=shot.x;
            if(guest.enabled)
            {
                zed.Frame(shot,phase);
                zed.Render(pose,phase,clock);
            }
            GameText.Set(poseText,GameText.Pair("ZED",PoseName(pose)));
            Draw(false);
        }
        void Draw(bool print)
        {
            card.SetActive(print);
            Canvas.ForceUpdateCanvases();
            lens.Render();
        }
        internal Texture2D Capture(bool print)
        {
            Draw(print);
            var previous=RenderTexture.active;
            try
            {
                RenderTexture.active=Frame;
                var photo=new Texture2D(w,h,TextureFormat.RGB24,false);
                photo.ReadPixels(new Rect(0,0,w,h),0,0,false);
                photo.Apply(false);
                return photo;
            }
            finally { RenderTexture.active=previous; }
        }
        public void Dispose()
        {
            zed.Dispose();
            canvas.gameObject.SetActive(false);
            Object.Destroy(canvas.gameObject);
            lens.targetTexture=null;
            Object.Destroy(lens.gameObject);
            Frame.Release();
            Object.Destroy(Frame);
        }
    }
}
