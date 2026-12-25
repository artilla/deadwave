using System;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DeadWave
{
    // Only a matched frame/mask pair ever reaches the preview. Unmasked input stays private.
    internal sealed class SelfieCamera : IDisposable
    {
        readonly WebCamTexture source;
        readonly RenderTexture frame, small;
        readonly Material filter;
        readonly Texture2D input, mask;
        readonly int w,h;
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly AndroidJavaObject segmenter;
        readonly sbyte[] rgba;
#elif UNITY_IOS && !UNITY_EDITOR
        readonly byte[] rgba;
        Task<bool> pending;
#endif
        readonly byte[] confidence;
        float next, lastGood;
        bool warm, processing, mirrored, disposed;
        int rotation;
        readonly float started;
        internal readonly RenderTexture Subject;
        internal bool Ready => warm && Time.realtimeSinceStartup-lastGood<.65f;
        internal bool TimedOut => !Ready && Time.realtimeSinceStartup-Mathf.Max(started,lastGood)>12;
        internal bool Received {get;private set;}
        internal bool Failed {get;private set;}
        internal int Sample {get;private set;}
        // A job submitted before the shutter may still be waiting for its mask.
        internal int NextCaptureSample => Sample + (processing ? 2 : 1);

#if UNITY_EDITOR
        // No real camera or permission requests in Editor. Same composition and timing as the player.
        public SelfieCamera(bool portrait)
        {
            var example=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/ZedSample.png");
            Subject=new RenderTexture(portrait?1080:1920,portrait?1920:1080,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            RenderTexture.active=Subject;
            GL.Clear(true,true,Color.clear);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Subject.width,Subject.height,0);
            Graphics.DrawTexture(portrait?new Rect(-281,440,1015,1523):new Rect(0,-44,1056,1584),example);
            GL.PopMatrix();
            w=Subject.width/3;h=Subject.height/3;
            var sample=RenderTexture.GetTemporary(w,h);
            Graphics.Blit(Subject,sample);
            RenderTexture.active=sample;
            var pixels=new Texture2D(w,h,TextureFormat.RGBA32,false);
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);
            var colors=pixels.GetRawTextureData<Color32>();
            confidence=new byte[w*h];
            for(int i=0;i<confidence.Length;i++)confidence[i]=colors[i].a;
            Object.Destroy(pixels);
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(sample);
        }
#endif
        public SelfieCamera(string front,bool portrait)
        {
            w=portrait?360:640;
            h=portrait?640:360;
            started=Time.realtimeSinceStartup;
            try
            {
                // The photo keeps the full frame. Only the inference input is downsampled.
                frame=BufferTarget(w*3,h*3);
                Subject=BufferTarget(frame.width,frame.height);
                small=BufferTarget(w,h);
                input=new Texture2D(w,h,TextureFormat.RGBA32,false);
                mask=new Texture2D(w,h,TextureFormat.R8,false,true)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                var shader=Resources.Load<Shader>("LastSelfie/Matte");
                if(!shader || !shader.isSupported)throw new NotSupportedException("Selfie matte unavailable");
                filter=new Material(shader);
                filter.SetTexture("_Mask",mask);
                confidence=new byte[w*h];
#if UNITY_ANDROID && !UNITY_EDITOR
                // Resolve with Unity's app class loader. Java owns the inference worker.
                segmenter=new AndroidJavaObject("com.lhsg.deadwave.Selfie$Matte");
                rgba=new sbyte[w*h*4];
#elif UNITY_IOS && !UNITY_EDITOR
                rgba=new byte[w*h*4];
#endif
                source=new WebCamTexture(front,1920,1080,24);
                source.Play();
            }
            catch { Dispose(); throw; }
        }

        static RenderTexture BufferTarget(int width,int height)
        {
            var rt=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32)
                {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            if(rt.Create())return rt;
            Object.Destroy(rt);
            throw new NotSupportedException("Cannot allocate selfie texture");
        }

        public void Pump(SelfieStudio studio)
        {
            if (disposed || Failed) return;
#if UNITY_EDITOR
            if(!source)
            {
                if(Sample==0)studio.SetSubjectMask(confidence,w,h);
                Received=warm=true; Sample++;lastGood=Time.realtimeSinceStartup;return;
            }
#endif
            var prior=RenderTexture.active;
            try { ProcessFrame(studio); }
            finally { RenderTexture.active=prior; }
        }

        void ProcessFrame(SelfieStudio studio)
        {
            if(processing)
            {
                if(!ReadMask())return;
                processing=false;
                Received=true;
                int human=0, clear=0;
                foreach(byte b in confidence){if(b>210)human++; if(b<50)clear++;}
                warm=human>confidence.Length/25 && clear>confidence.Length/10 &&
                     rotation==source.videoRotationAngle && mirrored==source.videoVerticallyMirrored;
                if(warm)
                {
                    mask.LoadRawTextureData(confidence);
                    mask.Apply(false);
                    Graphics.Blit(frame,Subject,filter,1);
                    studio.SetSubjectMask(confidence,w,h);
                    lastGood=Time.realtimeSinceStartup;
                    Sample++;
                }
            }
            if(!source.didUpdateThisFrame||source.width<64||source.height<64||Time.realtimeSinceStartup<next)return;
            next=Time.realtimeSinceStartup+.066f;
            rotation=source.videoRotationAngle;
            float angle=Mathf.Deg2Rad*rotation, co=Mathf.Cos(angle), si=Mathf.Sin(angle);
            mirrored=source.videoVerticallyMirrored;
            float flip=mirrored?-1:1;
            float aspect=rotation%180==0?(float)source.width/source.height:(float)source.height/source.width;
            float ratio=(float)w/h/aspect;
            filter.SetVector("_Crop",new Vector4(-Mathf.Min(1,ratio),Mathf.Min(1,1/ratio),0,0));
            filter.SetVector("_Rotate",new Vector4(co,-si,flip*si,flip*co));
            Graphics.Blit(source,frame,filter,0);
            Graphics.Blit(frame,small);
            RenderTexture.active=small;
            input.ReadPixels(new Rect(0,0,w,h),0,0,false);
            // ReadPixels writes the CPU copy. No Apply/upload required.
#if UNITY_ANDROID && !UNITY_EDITOR
            input.GetRawTextureData<sbyte>().CopyTo(rgba);
            segmenter.Call("submit",rgba,w,h);
#elif UNITY_IOS && !UNITY_EDITOR
            input.GetRawTextureData<byte>().CopyTo(rgba);
            pending=Task.Run(()=>DWPersonMask(rgba,w,h,confidence)==1);
#else
            Failed=true;
#endif
            processing=true;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int DWPersonMask(byte[] rgba, int width, int height, [Out] byte[] alpha);
#endif
        bool ReadMask()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if(!pending.IsCompleted)return false;
            Failed=!pending.GetAwaiter().GetResult();
            pending=null;
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(!segmenter.Call<bool>("ready"))return false;
            var result=segmenter.Call<sbyte[]>("take");
            Failed=result==null || result.Length!=confidence.Length;
            if(!Failed)Buffer.BlockCopy(result,0,confidence,0,result.Length);
#else
            Failed=true;
#endif
            return !Failed;
        }

        static void Release(RenderTexture texture)
        {
            if(!texture)return;
            texture.Release();
            Object.Destroy(texture);
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            warm=false;
            if(source)
            {
                if(source.isPlaying)source.Stop();
                Object.Destroy(source);
            }
            Release(Subject);Release(frame);Release(small);
            Object.Destroy(input);Object.Destroy(mask);Object.Destroy(filter);
#if UNITY_ANDROID && !UNITY_EDITOR
            if(segmenter!=null)
            {
                try { segmenter.Call("close"); }
                catch(AndroidJavaException) { Debug.LogWarning("Could not close selfie detector."); }
                finally { segmenter.Dispose(); }
            }
#endif
        }
    }
}
