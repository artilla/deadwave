using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.XR.ARFoundation;
using System.Collections;
using System.Runtime.InteropServices;
using static DeadWave.MenuTypography;
using ARZombieShooter;
using SIS;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace DeadWave
{
    internal sealed class ZombieSelfie : MonoBehaviour
    {
        static ZombieSelfie active;
        internal static bool Showing => active;
        static int day,kills,heads;
        static bool won;
        enum Stage { Starting, Preview, Countdown, Review, Unavailable }
        Stage stage;
        MenuTypography font;
        SelfieRecord record;
        ZedPortrait.Pose pose;
        SelfieStudio studio;
        SelfieCamera cameraFeed;
        ARCameraManager rear;
        ARCameraBackground backdrop;
        ARSession session;
        RectTransform root,board;
        RawImage preview;
        Text note,number,timer;
        Button shutter,cardButton,plainButton,poseButton,cancelButton;
        CanvasGroup reviewControls;
        Texture2D plain,framed;
        bool tall,printMode=true,busy,leaving;
        int last=-1, selected=-1, requiredSample;
        int PoseCount => record.progress>=5 ? 3 : record.progress>=3 ? 2 : 1;
        float clicked,refresh,previewUntil;
        Rect safe;
        Vector2 size;
        Coroutine opening;
        static readonly Color Dark=new Color32(7,17,16,255);

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int DWCaptureSessionsRunning();
#endif
        internal static void Remember(int level,int count,int headshots,bool survived)
        {
            day=level; kills=count; heads=headshots; won=survived;
        }
        // Only a result page can print battle data. Camp keeps unlocks and the equipped badge.
        internal static void Open(MenuTypography fonts) => StartSession(fonts,false);
        internal static void OpenResult(MenuTypography fonts) => StartSession(fonts,true);

        static void StartSession(MenuTypography fonts,bool result)
        {
            if(active)return;
            int progress=GameManager.instance?GameManager.instance.CompletedLevel:0;
            if(won)progress=Mathf.Max(day,progress);
            var go=new GameObject("Zed-"+System.Guid.NewGuid().ToString("N"));
            active=go.AddComponent<ZombieSelfie>();
            active.Setup(fonts,result
                ? new SelfieRecord(day,kills,heads,won,progress,DBManager.ActiveBadge)
                : new SelfieRecord(0,0,0,false,progress,DBManager.ActiveBadge));
        }

        void Setup(MenuTypography typography,SelfieRecord stats)
        {
            font=typography;
            record=stats;
            root=new GameObject("Last Selfie",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster)).GetComponent<RectTransform>();
            root.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=32000;
            Paint(Fill(root,"Curtain"),null,Dark).raycastTarget=true;
            // Stop only active AR components owned by this scene. Never wake a paused AR session.
            Suspend(ref backdrop);
            Suspend(ref rear);
            Suspend(ref session);
            tall=Screen.height>Screen.width;
            StartPreview();
        }
        static void Suspend<T>(ref T owned) where T:Behaviour
        {
            foreach(var b in Object.FindObjectsByType<T>())
                if(b.isActiveAndEnabled){owned=b;b.enabled=false;break;}
        }

        RectTransform Slot(string key,float x,float y,float w,float h) => RectAt(board,key,Middle,x,y,w,h);
        Text Label(string value,float x,float y,float w,float h,int size,Color ink, Font typeface=null)
        {
            var t=Write(Slot(value,x,y,w,h),typeface?typeface:font.caption,value,size,ink);
            t.resizeTextMaxSize=size;t.resizeTextMinSize=size/2;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;
            return t;
        }
        Button Action(string text,float x,float y,float width,float height,UnityAction action,bool primary=false)
        {
            var r=Slot(text,x,y,width,height);
            var button=Control(r,action);
            button.targetGraphic.color=primary?Gold:Ink;
            var t=Write(Fill(r,"Label"),font.caption,text,primary?39:31,primary?Dark:Paper);
            t.resizeTextForBestFit=true;t.resizeTextMinSize=18;t.resizeTextMaxSize=t.fontSize;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            return button;
        }
        void NewBoard()
        {
            if(board){board.name="Previous stage";board.gameObject.SetActive(false);Destroy(board.gameObject);}
            board=RectAt(root,"Stage",Middle,0,0,tall?810:1440,tall?1440:810);
            Fit();
        }
        void Fit()
        {
            size=new Vector2(Screen.width,Screen.height);
            safe=PortraitLayout.Safe;
            board.anchoredPosition=safe.center-size*.5f;
            board.localScale=Vector3.one*Mathf.Min(safe.width/board.sizeDelta.x,safe.height/board.sizeDelta.y);
        }

        void StartPreview()
        {
            if(busy || leaving)return;
            ReleasePreview();
            ClearPhotos();
            NewBoard();
            stage=Stage.Starting;
            refresh=previewUntil=0;
            preview=Paint(Fill(board,"Virtual camp"),null,Dark);
            float top=tall?648:340;
            Paint(Slot("Shade",0,top,tall?810:1440,130),null,Ink);
            Action("BACK",tall?-301:-611,top,160,94,Close);
            Label("SELFIE",tall?-87:-381,top,216,87,57,Paper,font.headline);
#if UNITY_EDITOR
            Label("EDITOR SAMPLE",tall?224:512,top,312,78,33,Gold);
#else
            Label("VIRTUAL CAMP",tall?224:512,top,312,78,33,new Color32(141,239,215,255));
#endif
            Paint(Slot("Guide",0,tall?-561:-316,tall?810:1440,tall?318:178),null,Ink);
            Label("BEHIND YOU",tall?0:-401,tall?-449:-285,552,88,64,Paper,font.headline);
            note=Label("Starting camera...",tall?0:-321,tall?-520:-350,tall?765:738,69,31,Paper);
            number=Label("",0,tall?452:201,330,240,174,Gold,font.headline);
            timer=Label("3 SEC",tall?245:602,tall?-603:138,175,62,36,Gold);
            if(tall)Label(record.day>0?GameText.Format("DAY {0}",record.day.ToString("00")):"CAMP",245,-655,193,52,30,Paper);
            poseButton=Action("POSE",tall?-245:364,tall?-628:-315,tall?266:398,104,CyclePose);
            poseButton.interactable=false;
            ShowSelection();
            var shot=Slot("SNAP",tall?0:602,tall?-628:0,148,148);
            var icon=shot.gameObject.AddComponent<SelfieShutter>();
            icon.color=Gold;
            shutter=shot.gameObject.AddComponent<Button>();
            shutter.targetGraphic=icon;
            shutter.onClick.AddListener(Shoot);
            shutter.interactable=false;
            opening=StartCoroutine(Begin());
        }

        void ShowSelection()
        {
            var label=poseButton.GetComponentInChildren<Text>();
            string name=PoseCount==1 ? "SHHH!" : selected<0 ? "AUTO" :
                SelfieStudio.PoseName((ZedPortrait.Pose)selected);
            label.color=Gold;
            label.lineSpacing=.89f;
            GameText.Set(label,PoseCount==1 ? GameText.Get("SHHH!")+"\n"+GameText.Get("NEXT AT DAY 03") :
                GameText.Get("POSE")+(tall ? "   >\n" : "   /   ")+GameText.Get(name)+(tall ? "" : "   >"));
        }

        void CyclePose()
        {
            if(stage!=Stage.Preview || PoseCount<2)return;
            selected=selected+1>=PoseCount ? -1 : selected+1;
            ShowSelection();
            // Let the player check the framing, then clear the view for the timed entrance.
            previewUntil=selected<0 ? 0 : Time.unscaledTime+1.25f;
            refresh=0;
        }

        IEnumerator Begin()
        {
            // Let ARKit/ARCore relinquish the rear capture device before asking for the front one.
            yield return null;
            yield return null;
            studio=new SelfieStudio(transform,font,record,tall);
            studio.Compose(null,pose,0,0);
            preview.color=Color.white;preview.texture=studio.Frame;
#if UNITY_EDITOR
            cameraFeed=new SelfieCamera(tall);
            yield break;
#else
#if UNITY_ANDROID
            if(!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                var callbacks=new PermissionCallbacks();
                bool answered=false;
                callbacks.PermissionGranted+=_=>answered=true;
                callbacks.PermissionDenied+=_=>answered=true;
                Permission.RequestUserPermission(Permission.Camera,callbacks);
                float until=Time.realtimeSinceStartup+30;
                while(!answered && Time.realtimeSinceStartup<until)yield return null;
            }
            if(!Permission.HasUserAuthorizedPermission(Permission.Camera))
#else
            if(!Application.HasUserAuthorization(UserAuthorization.WebCam))
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            if(!Application.HasUserAuthorization(UserAuthorization.WebCam))
#endif
            {
                Unavailable("Allow camera access in Settings.");yield break;
            }
#if UNITY_ANDROID
            using(var check=AndroidCameraSession.Probe(true))
            {
                float deadline=Time.realtimeSinceStartup+3f;
                while(check.Call<int>("status")==0 && Time.realtimeSinceStartup<deadline)yield return null;
                if(check.Call<int>("status")!=1 || !Application.isFocused)
                {
                    Unavailable("Camera unavailable.");yield break;
                }
            }
#endif
#if UNITY_IOS
            // The first listing makes Unity try every preset on every lens. If ARKit is still capturing,
            // each change to its rear camera blocks the main thread for up to nine seconds.
            float asked=Time.realtimeSinceStartup;
            while(DWCaptureSessionsRunning()>0 && Time.realtimeSinceStartup<asked+6)yield return null;
            float released=Time.realtimeSinceStartup;
#endif
            WebCamDevice[] devices;
            try { devices=WebCamTexture.devices; }
            catch(System.Exception){Unavailable("Camera unavailable.");yield break;}
#if UNITY_IOS
            Debug.Log($"[DW-Selfie] AR camera released in {released-asked:F2}s, cameras listed in {Time.realtimeSinceStartup-released:F2}s");
#endif
            foreach(var device in devices)
            {
                if(!device.isFrontFacing)continue;
                try { cameraFeed=new SelfieCamera(device.name,tall); }
                catch(System.Exception){Unavailable("Camera unavailable.");}
                yield break;
            }
            Unavailable("No front camera found.");
#endif
        }

        void Unavailable(string reason)
        {
            if(stage==Stage.Unavailable || leaving)return;
            EndCountdown();
            stage=Stage.Unavailable;
            // Discard all previous raycast targets before showing recovery.
            ReleasePreview();
            NewBoard();
            SelfieStudio.SetCamp(Paint(Fill(board,"Camp"),null,new Color(.42f,.48f,.5f)),tall);
            Paint(Slot("Camera error",0,0,728,420),null,Ink);
            Paint(Slot("Accent",0,207,728,6),null,Gold);
            Label("CAMERA PAUSED",0,111,660,98,75,Paper,font.headline);
            note=Label(reason,0,14,665,88,34,Paper);
            Action("BACK",-167,-106,304,112,Close);
            Action("RETRY",167,-106,304,112,StartPreview,true);
        }

        void Shoot()
        {
            if(stage!=Stage.Preview || cameraFeed==null || !cameraFeed.Ready)return;
            int options=PoseCount;
            int choice=selected>=0?selected:options==1?0:last<0?Random.Range(0,options):(last+Random.Range(1,options))%options;
            pose=(ZedPortrait.Pose)choice;
            clicked=Time.unscaledTime;
            stage=Stage.Countdown;
            refresh=previewUntil=0;
            timer.enabled=false;
            poseButton.gameObject.SetActive(false);
            shutter.gameObject.SetActive(false);
            GameText.Set(note,"Look at the lens!");
            cancelButton=Action("CANCEL",tall?0:588,tall?-627:-314,200,126,Cancel);
            cancelButton.name="Cancel";
        }
        void EndCountdown()
        {
            if(cancelButton)
            {
                cancelButton.gameObject.SetActive(false);
                Destroy(cancelButton.gameObject);
                cancelButton=null;
            }
            number.text="";
            requiredSample=0;
        }
        void Cancel()
        {
            if(stage!=Stage.Countdown)return;
            EndCountdown();
            stage=Stage.Preview;
            timer.enabled=true;
            poseButton.gameObject.SetActive(true);
            shutter.gameObject.SetActive(true);
            refresh=0;
        }

        internal static float Entrance(float elapsed) =>
            Mathf.SmoothStep(0,.58f,(elapsed-.8f)/.68f)+Mathf.SmoothStep(0,.42f,(elapsed-1.79f)/.73f);

        void Update()
        {
            if(leaving)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&!busy)
            {
                if(stage==Stage.Countdown)Cancel();
                else Close();
                return;
            }
            bool portrait=Screen.height>Screen.width;
            if(tall!=portrait)
            {
                tall=portrait;
                if(stage==Stage.Review)Review();
                else StartPreview();
                return;
            }
            if(size!=new Vector2(Screen.width,Screen.height)||safe!=PortraitLayout.Safe)Fit();
            if(cameraFeed==null)return;
            try { cameraFeed.Pump(studio); }
            catch(System.Exception) { Unavailable("Camera or cutout unavailable.");return; }
            if(cameraFeed.Failed||(!cameraFeed.Received&&cameraFeed.TimedOut))
            {
                Unavailable("Camera or cutout unavailable.");return;
            }
            if(!cameraFeed.Ready)
            {
                if(stage==Stage.Countdown)Cancel();
                shutter.interactable=false;
                poseButton.interactable=false;
                if(cameraFeed.Received && cameraFeed.TimedOut)
                {
                    Unavailable("Check the light and try again.");return;
                }
                if(cameraFeed.Received)GameText.Set(note,"Step into the light. Keep your face visible.");
                if(Time.unscaledTime>refresh){studio.Compose(null,pose,0,0);refresh=Time.unscaledTime+.2f;}
                return;
            }
            if(stage==Stage.Starting)stage=Stage.Preview;
            float now=Time.unscaledTime;
            if(stage==Stage.Preview)
            {
                if(!shutter.interactable || now>refresh)
                {
                    GameText.Set(note,"ZED will move around you.");
                    shutter.interactable=true;
                    poseButton.interactable=PoseCount>1;
                    if(now<previewUntil && selected>=0)
                        studio.Compose(cameraFeed.Subject,(ZedPortrait.Pose)selected,1,now);
                    else studio.Compose(cameraFeed.Subject,pose,0,0);
                    refresh=now+.067f;
                }
                return;
            }
            if(stage!=Stage.Countdown)return;
            float elapsed=now-clicked;
            number.text=elapsed<1?"3":elapsed<2?"2":elapsed<3?"1":"";
            float entrance=Entrance(elapsed);
            if(elapsed>=3 && requiredSample==0)requiredSample=cameraFeed.NextCaptureSample;
            bool finish=requiredSample!=0&&cameraFeed.Sample>=requiredSample;
            if(now>=refresh || finish)
            {
                studio.Compose(cameraFeed.Subject,pose,entrance,now);
                refresh=now+.033f;
            }
            if(!finish)return;
            last=(int)pose;requiredSample=0;
            plain=studio.Capture(false);
            framed=studio.Capture(true);
            ReleasePreview();
            Review();
        }

        void Review()
        {
            stage=Stage.Review;
            NewBoard();
            reviewControls=board.gameObject.AddComponent<CanvasGroup>();
            reviewControls.interactable=!busy;
            bool vertical=framed.height>framed.width;
            var rect=Slot("Selected photo",tall?0:-284,tall?116:-20,tall?735:810,tall?790:596);
            float fit=Mathf.Min(rect.sizeDelta.x/framed.width,rect.sizeDelta.y/framed.height);
            rect.sizeDelta=new Vector2(framed.width,framed.height)*fit;
            rect.localRotation=Quaternion.Euler(0,0,vertical?1.6f:.9f);
            preview=Paint(rect,null,Color.white);
            Label("LAST SELFIE",tall?-125:-458,tall?648:335,490,104,69,Paper,font.headline);
            Action("DONE",tall?270:577,tall?648:335,205,92,Close);
            float x=tall?0:422,y=tall?-395:108,d=tall?180:132,w=tall?340:248;
            cardButton=Action("SURVIVOR ID",x-d,y,w,90,()=>Select(true));
            plainButton=Action("PHOTO ONLY",x+d,y,w,90,()=>Select(false));
            Action("SAVE PHOTO",x,y-118,2*d+w,109,()=>Export(false),true);
            Action("RETAKE",x-d,y-235,w,97,StartPreview);
            Action("SHARE",x+d,y-235,w,97,()=>Export(true));
            note=Label("",x,tall?-326:-230,tall?747:536,tall?42:78,27,Gold);
            Select(printMode);
            if(busy)GameText.Set(note,"Preparing photo...");
        }
        void Select(bool frame)
        {
            printMode=frame;
            preview.texture=frame?framed:plain;
            cardButton.targetGraphic.color=frame?new Color32(92,58,11,255):Ink;
            plainButton.targetGraphic.color=!frame?new Color32(92,58,11,255):Ink;
            note.text="";
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DWExportPhoto(byte[] bytes,int size,int share,string key);
#endif
        void Export(bool share)
        {
            if(busy || stage!=Stage.Review)return;
            busy=true;
            reviewControls.interactable=false;
            GameText.Set(note,"Preparing photo...");
            try
            {
                var bytes=(printMode?framed:plain).EncodeToPNG();
#if UNITY_IOS && !UNITY_EDITOR
                DWExportPhoto(bytes,bytes.Length,share?1:0,gameObject.name);
#elif UNITY_ANDROID && !UNITY_EDITOR
                using var bridge=new AndroidJavaClass("com.lhsg.deadwave.Selfie");
                var data=new sbyte[bytes.Length];
                System.Buffer.BlockCopy(bytes,0,data,0,bytes.Length);
                bridge.CallStatic("exportPhoto",data,share,gameObject.name);
#elif UNITY_EDITOR
                if(share) { OnPhotoResult("closed"); GameText.Set(note,"Use Share on a phone.");return; }
                string path=UnityEditor.EditorUtility.SaveFilePanel("Save Selfie","","DeadWave-ZED","png");
                if(!string.IsNullOrEmpty(path))System.IO.File.WriteAllBytes(path,bytes);
                OnPhotoResult(string.IsNullOrEmpty(path)?"closed":"saved");
#else
                OnPhotoResult("failed");
#endif
            }
            catch(System.Exception) {OnPhotoResult("failed");}
        }
        [UnityEngine.Scripting.Preserve]
        public void OnPhotoResult(string status)
        {
            busy=false;
            if(stage!=Stage.Review)return;
            reviewControls.interactable=true;
            GameText.Set(note,status=="saved"?"PHOTO SAVED":status=="closed"?"":status=="denied"?"Allow saving in Settings.":"Could not export photo.");
        }
        void ReleasePreview()
        {
            if(opening!=null)StopCoroutine(opening);
            opening=null;
            cameraFeed?.Dispose();cameraFeed=null;
            studio?.Dispose();studio=null;
            requiredSample=0;
        }
        void ClearPhotos()
        {
            if(plain)Destroy(plain);
            if(framed)Destroy(framed);
            plain=framed=null;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        bool activityPaused, resumePreview;
        void OnApplicationFocus(bool focused) => CameraFocus(focused && !activityPaused);
        void OnApplicationPause(bool paused)
        {
            activityPaused = paused;
            CameraFocus(!paused && Application.isFocused);
        }
        void CameraFocus(bool usable)
        {
            if(active!=this || leaving || stage==Stage.Review)return;
            if(!usable)
            {
                // Leave the permission coroutine alone. Only a live preview
                // interrupted by focus loss should be resumed automatically.
                if(cameraFeed==null)return;
                ReleasePreview();
                stage=Stage.Unavailable;
                resumePreview=true;
            }
            else if(resumePreview)
            {
                resumePreview=false;
                StartPreview();
            }
        }
#else
        void OnApplicationPause(bool paused)
        {
            if(!active || active!=this||leaving||stage==Stage.Review)return;
            if(paused)
            {
                if(cameraFeed==null)return;
                ReleasePreview();stage=Stage.Unavailable;
            }
            else if(stage==Stage.Unavailable)StartPreview();
        }
#endif
        void Close()
        {
            if(leaving || busy)return;
            leaving=true;
            ReleasePreview();
            Destroy(gameObject);
        }
        void OnDestroy()
        {
            ReleasePreview();ClearPhotos();
            if(active!=this)return;
            active=null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!gameObject.scene.isLoaded || !leaving) return;
#endif
            if(rear)rear.enabled=true;
            if(backdrop)backdrop.enabled=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(session && session.TryGetComponent<AndroidCameraSession>(out var guard))
            {
                guard.WaitForCamera();
                return;
            }
#endif
            if(session)session.enabled=true;
        }
    }
}
