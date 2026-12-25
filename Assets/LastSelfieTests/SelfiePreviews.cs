#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeadWave.Tests
{
    // Optional outputs for human review. Default test runs do not write any photos.
    static class SelfiePreviews
    {
        static string PreviewDir => Environment.GetEnvironmentVariable("DEADWAVE_SELFIE_PREVIEWS");

        public static void Photo(Texture2D image, string name)
        {
            if (string.IsNullOrEmpty(PreviewDir)) return;
            Directory.CreateDirectory(PreviewDir);
            File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), image.EncodeToPNG());
        }

        static void Read(RenderTexture source, Texture2D image)
        {
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = source;
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0, false);
                image.Apply(false);
            }
            finally { RenderTexture.active = previous; }
        }

        // ScreenCapture is unavailable in some batch editors. Render the live UI to a
        // temporary target and put the overlay back before testing any more buttons.
        public static void ScreenView(Canvas canvas, string name, RectTransform portrait = null)
        {
            if (string.IsNullOrEmpty(PreviewDir)) return;
            int width = portrait ? (int)portrait.rect.width : Screen.width;
            int height = portrait ? (int)portrait.rect.height : Screen.height;
            var scale = portrait ? portrait.localScale : Vector3.one;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var camera = new GameObject("UI capture", typeof(Camera)).GetComponent<Camera>();
            var oldMode = canvas.renderMode;
            var oldCamera = canvas.worldCamera;
            var oldDistance = canvas.planeDistance;
            try
            {
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = target;
                camera.orthographic = true;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 2;
                if (portrait) portrait.localScale = Vector3.one;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Read(target, image);
                Photo(image, name);
            }
            finally
            {
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                canvas.renderMode = oldMode;
                if (portrait) portrait.localScale = scale;
                camera.targetTexture = null;
                Object.Destroy(camera.gameObject);
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }

        // Three seconds at 20 fps from the actual composition and entrance function.
        public static void Sequence(RenderTexture frame, string name, Action<float> compose)
        {
            var path = Environment.GetEnvironmentVariable("DEADWAVE_SELFIE_MOTION");
            if (string.IsNullOrEmpty(path)) return;
            Directory.CreateDirectory(path);
            var target = RenderTexture.GetTemporary(frame.width / 2, frame.height / 2, 0, RenderTextureFormat.ARGB32);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                for (int n = 0; n < 60; n++)
                {
                    compose(n / 20f);
                    Graphics.Blit(frame, target);
                    Read(target, image);
                    File.WriteAllBytes(Path.Combine(path, $"{name}_{n:000}.png"), image.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
#endif
