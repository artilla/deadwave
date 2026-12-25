#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DeadWave.Tests
{
    // Play Mode, graphics enabled. The editor camera supplies the bundled test subject.
    // Exercise the game's real UI builders without loading combat, accounts or ads.
    public class LastSelfieTests
    {
        // A test asmdef cannot reference the predefined Assembly-CSharp directly.
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static Type Game(string name) => Assembly.Load("Assembly-CSharp").GetType(name, true);
        static Type Selfie => Game("DeadWave.ZombieSelfie");
        static object Field(object target, string name) =>
            target.GetType().GetField(name, Instance).GetValue(target);

        readonly List<GameObject> owned = new();
        object fonts;
        EventSystem events;
        Canvas view;
        Component controller;
        float oldTimeScale;
        UnityEngine.Random.State oldRandom;

        GameObject Own(GameObject go)
        {
            owned.Add(go);
            return go;
        }

        [SetUp]
        public void Setup()
        {
            oldTimeScale = Time.timeScale;
            oldRandom = UnityEngine.Random.state;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Inconclusive("Selfie rendering requires a graphics device. Omit -nographics.");

            events = EventSystem.current;
            if (!events) events = Own(new GameObject("Test events", typeof(EventSystem))).GetComponent<EventSystem>();
            fonts = Activator.CreateInstance(Game("DeadWave.MenuTypography"));
            foreach (var (slot, asset) in new[] {
                ("headline", "Old Press.ttf"), ("caption", "Jovanny Lemonad - Bender-Bold.otf"),
                ("body", "Montserrat-Bold.ttf") })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Fonts/" + asset);
                Assert.IsTrue(font, asset);
                fonts.GetType().GetField(slot).SetValue(fonts, font);
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var go in owned) if (go) Object.Destroy(go);
            owned.Clear();
            yield return null;
            Selfie.GetMethod("Remember", Static).Invoke(null, new object[] { 0, 0, 0, false });
            Time.timeScale = oldTimeScale;
            UnityEngine.Random.state = oldRandom;
        }

        Button ResultsButton()
        {
            var page = Own(new GameObject("Results", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster)));
            page.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ((Behaviour)page.AddComponent(Game("ARZombieShooter.GameUIManager"))).enabled = false;
            var owner = new GameObject("Result controller", typeof(RectTransform));
            owner.SetActive(false);
            owner.transform.SetParent(page.transform, false);
            var vm = owner.AddComponent(Game("CompleteViewModel"));
            vm.GetType().GetField("fonts", Instance).SetValue(vm, fonts);
            var panel = new GameObject("View", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(owner.transform, false);
            owner.SetActive(true);
            panel.SetParent(page.transform, false);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.sizeDelta = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            vm.GetType().GetMethod("Fit", Instance).Invoke(vm, null);
            return panel.Find("Safe area/After action/ZED selfie").GetComponent<Button>();
        }

        Button CampButton()
        {
            var owner = Own(new GameObject("Camp dependencies"));
            owner.SetActive(false);
            var menu = owner.AddComponent(Game("MainMenuManager"));
            var camp = owner.AddComponent(Game("DeadWave.MenuCamp"));
            var prompt = new GameObject("Prompt", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            prompt.transform.SetParent(owner.transform, false);
            camp.GetType().GetField("prompt", Instance).SetValue(camp, prompt);
            menu.GetType().GetField("typography", Instance).SetValue(menu, fonts);
            menu.GetType().GetProperty("Camp", Instance).SetValue(menu, camp);
            var hunt = Game("DeadWave.HuntOverlay");
            var ui = (MonoBehaviour)hunt.GetMethod("Create", Static).Invoke(null, new object[] { "Camp" });
            Own(ui.gameObject);
            ui.enabled = false;
            hunt.GetField("menu", Instance).SetValue(ui, menu);
            hunt.GetMethod("BuildCamp", Instance).Invoke(ui, new object[] { 7, false, "Test objective" });
            hunt.GetField("lastSize", Instance).SetValue(ui, Vector2.zero);
            hunt.GetMethod("FitScreen", Instance).Invoke(ui, null);
            return ui.transform.Find("Safe area/Outpost/Selfie").GetComponent<Button>();
        }

        void Touch(Button button, bool click = true)
        {
            Assert.IsTrue(button && button.isActiveAndEnabled && button.IsInteractable(), "Button must be usable");
            Canvas.ForceUpdateCanvases();
            var e = new PointerEventData(events) {
                position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            events.RaycastAll(e, hits);
            Assert.IsNotEmpty(hits, button.name);
            var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Assert.AreSame(button.gameObject, target,
                $"Obscured button {button.name}: hit {hits[0].gameObject.name} at {e.position}");
            if (click) Assert.IsTrue(ExecuteEvents.Execute(target, e, ExecuteEvents.pointerClickHandler));
        }

        Transform Find(string item) => view.transform.Find("Stage/" + item);
        bool Visible(string item) => Find(item) && Find(item).gameObject.activeInHierarchy;
        void Press(string item)
        {
            Assert.IsTrue(Visible(item), item);
            Touch(Find(item).GetComponent<Button>());
        }

        static IEnumerator Until(Func<bool> ready, string message)
        {
            float end = Time.realtimeSinceStartup + 10;
            while (!ready())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Timeout waiting for " + message);
                yield return null;
            }
        }

        IEnumerator Ready()
        {
            // NewBoard deactivates the old Stage and destroys it at the end of the frame.
            yield return null;
            yield return Until(() => Visible("SNAP") && Find("SNAP").GetComponent<Button>().IsInteractable(), "shutter");
        }

        IEnumerator WaitForReview()
        {
            yield return Until(() => Visible("Selected photo"), "capture");
            // The new Stage is built during Update. Let the overlay render before
            // hit testing its graphics, which aren't registered until canvas rebuild.
            yield return null;
            yield return Until(() => Find("DONE").GetComponent<Button>().targetGraphic.depth >= 0,
                "rendered review controls");
        }

        IEnumerator Enter(Button entry)
        {
            yield return null;
            Touch(entry);
            var node = GameObject.Find("Last Selfie");
            Assert.IsTrue(node, "Selfie canvas did not open from " + entry.name);
            view = node.GetComponent<Canvas>();
            controller = node.GetComponentInParent(Selfie);
            Own(controller.gameObject);
            yield return Ready();
        }

        [UnityTest]
        public IEnumerator CampDoesNotReusePreviousDefeat()
        {
            Selfie.GetMethod("Remember", Static).Invoke(null, new object[] { 7, 9, 4, false });
            var entry = CampButton();
            yield return Enter(entry);
            object record = Field(controller, "record");
            foreach (string key in new[] { "day", "kills", "heads" })
                Assert.AreEqual(0, Field(record, key), "Last battle leaked into camp: " + key);
            Press("BACK");
            yield return Until(() => !view, "camp return");
            Assert.IsTrue(entry.isActiveAndEnabled && entry.IsInteractable());
        }

        [UnityTest]
        public IEnumerator PortraitCountdownFailureHasOnlyRecoveryButtons()
        {
            yield return Enter(CampButton());
            Press("SNAP");
            yield return null;
            Assert.IsTrue(Visible("Cancel"));
            // Pause the controller's Update so the batch editor's landscape screen
            // cannot automatically replace the portrait board during this test.
            ((Behaviour)controller).enabled = false;
            var tall = Selfie.GetField("tall", Instance);
            bool original = (bool)tall.GetValue(controller);
            tall.SetValue(controller, true);
            Selfie.GetMethod("Unavailable", Instance).Invoke(controller, new object[] { "Camera unavailable." });
            yield return null;
            var board = (RectTransform)view.transform.Find("Stage");
            Assert.Greater(board.rect.height, board.rect.width);
            Assert.IsFalse(Visible("Cancel"));
            var back = Find("BACK").GetComponent<Button>();
            var retry = Find("RETRY").GetComponent<Button>();
            CollectionAssert.AreEquivalent(new[] { back, retry }, board.GetComponentsInChildren<Button>());
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(board, back.transform);
            Assert.IsFalse(bounds.Intersects(
                RectTransformUtility.CalculateRelativeRectTransformBounds(board, retry.transform)));
            Touch(back, false);
            Touch(retry, false);
            SelfiePreviews.ScreenView(view, "TallRetry", board);
            yield return null;
            tall.SetValue(controller, original);
            ((Behaviour)controller).enabled = true;
            Press("RETRY");
            yield return Ready();
            Assert.IsFalse(Visible("RETRY"));
            Press("BACK");
            yield return Until(() => !view, "camp after portrait retry");
        }

        [UnityTest]
        public IEnumerator ResultCountdownRecoversAndRetakes()
        {
            Selfie.GetMethod("Remember", Static).Invoke(null, new object[] { 7, 9, 4, true });
            var entry = ResultsButton();
            yield return Enter(entry);
            var record = Field(controller, "record");
            Assert.AreEqual(7, Field(record, "day"));
            Assert.AreEqual(9, Field(record, "kills"));
            Assert.AreEqual(4, Field(record, "heads"));
            SelfiePreviews.ScreenView(view, "Preview");

            Press("SNAP");
            yield return null;
            Press("Cancel");
            yield return Ready();
            Assert.IsFalse(Visible("Cancel"));

            Press("SNAP");
            yield return null;
            Assert.IsTrue(Visible("Cancel"));
            // Simulate the same error callback as a lost camera during countdown.
            Selfie.GetMethod("Unavailable", Instance).Invoke(controller, new object[] { "Camera unavailable." });
            Assert.IsFalse(Visible("Cancel"), "Cancel remains interactive after the camera fails");
            Assert.IsFalse(Visible("SNAP"));
            // The optional preview renderer must not be what registers the new hit targets.
            yield return null;
            yield return Until(() => Visible("RETRY") && Find("RETRY").GetComponent<Button>().targetGraphic.depth >= 0,
                "rendered retry controls");
            SelfiePreviews.ScreenView(view, "Retry");
            Press("RETRY");
            yield return Ready();
            Assert.IsFalse(Visible("RETRY"));

            // Manual choices are reached by cycling forward from AUTO.
            Press("POSE");
            Press("POSE");
            Press("SNAP");
            Assert.AreEqual("Victory", Field(controller, "pose").ToString());
            // Sample the game's own clock, so expensive captures never accumulate delay.
            float started = (float)Field(controller, "clicked");
            bool peeked = false;
            while (Visible("Cancel"))
            {
                float elapsed = Time.unscaledTime - started;
                if (!peeked && elapsed >= 1.35f)
                {
                    SelfiePreviews.ScreenView(view, "Peek");
                    peeked = true;
                }
                if (elapsed >= 2.48f)
                {
                    SelfiePreviews.ScreenView(view, "Pose");
                    break;
                }
                yield return null;
            }
            yield return WaitForReview();
            var picture = Find("Selected photo").GetComponent<RawImage>();
            var card = picture.texture as Texture2D;
            Assert.IsTrue(card);
            Assert.AreEqual(1080 * 1920, card.width * card.height);
            SelfiePreviews.ScreenView(view, "Review");
            Press("PHOTO ONLY");
            var plain = picture.texture as Texture2D;
            Assert.IsTrue(plain);
            Assert.AreNotSame(card, plain);
            Assert.AreNotEqual(card.GetPixel(0, 0), plain.GetPixel(0, 0), "Missing printed border");
            Press("SURVIVOR ID");
            Assert.AreSame(card, picture.texture);

            Press("RETAKE");
            yield return Ready();
            Assert.IsFalse(Visible("Selected photo"));
            Press("POSE");
            Press("SNAP");
            Assert.AreEqual("Photographer", Field(controller, "pose").ToString());
            yield return WaitForReview();
            Assert.IsTrue(Find("Selected photo").GetComponent<RawImage>().texture);
            Press("DONE");
            yield return Until(() => !view, "result return");
            Assert.IsTrue(entry.isActiveAndEnabled && entry.IsInteractable());
        }

        static object Construct(string type, params object[] args) =>
            Activator.CreateInstance(Game("DeadWave." + type), Instance, null, args, null);

        [Test]
        public void ImportedRigHasFaceShapesAndFingerJoints()
        {
            var model = Resources.Load<GameObject>("LastSelfie/Zed");
            Assert.IsTrue(model);
            var bones = new HashSet<string>();
            bool faceShapes = false;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                if (!mesh || mesh.vertexCount == 0) continue;
                faceShapes |= mesh.blendShapeCount > 0;
                foreach (var bone in skin.bones)
                    if (bone) bones.Add(bone.name);
            }
            Assert.IsTrue(faceShapes, "Missing facial blend shapes on imported skinned mesh");
            foreach (string side in new[] { "L", "R" })
                foreach (string digit in new[] { "Index", "Middle", "Ring", "Pinky", "Thumb" })
                    for (int joint = 1; joint <= 3; joint++)
                        Assert.IsTrue(bones.Contains(digit + joint + side), $"Missing {digit}{joint}{side}");
        }

        [Test]
        public void MatteRedactsBackgroundAndPreservesSoftEdges()
        {
            var shader = Resources.Load<Shader>("LastSelfie/Matte");
            Assert.IsTrue(shader && shader.isSupported);
            var material = new Material(shader);
            var mask = new Texture2D(9, 3, TextureFormat.R8, false, true)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var target = RenderTexture.GetTemporary(27, 9, 0, RenderTextureFormat.ARGB32);
            var image = new Texture2D(27, 9, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            try
            {
                // Match camera resolution ratio. White input makes leaking even transparent
                // background RGB observable, independently of actual camera or ML behaviour.
                byte[] confidence = new byte[27];
                for (int y = 0; y < 3; y++)
                    for (int x = 0; x < 9; x++)
                        confidence[9 * y + x] = (byte)(x < 4 ? 0 : x == 4 ? 204 : 255);
                mask.LoadRawTextureData(confidence);
                mask.Apply(false);
                material.SetTexture("_Mask", mask);
                Graphics.Blit(Texture2D.whiteTexture, target, material, 1);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 27, 9), 0, 0, false);
                Assert.AreEqual(Color.clear, image.GetPixel(4, 4), "Background must be transparent black");
                Assert.AreEqual(Color.white, image.GetPixel(22, 4), "Foreground must remain opaque");
                float edge = image.GetPixel(13, 4).a;
                Assert.Greater(edge, 0f);
                Assert.Less(edge, 1f);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
                Object.Destroy(mask);
                Object.Destroy(material);
            }
        }

        // Match the editor camera's draw path. Move the head across the photo
        // and keep the eyes at the same height when simulating a closer shot.
        static void PositionSample(RenderTexture target, float centerX, float zoom)
        {
            var sample = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/ZedSample.png");
            bool tall = target.height > target.width;
            float width = (tall ? 1015 : 1056) * zoom;
            float height = width * 1.5f;
            var rect = new Rect(target.width * centerX - width * .52f,
                (tall ? 990 : 526) - height * .36f, width, height);
            var prior = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                RenderTexture.active = target;
                GL.Clear(true, true, Color.clear);
                GL.LoadPixelMatrix(0, target.width, target.height, 0);
                Graphics.DrawTexture(rect, sample);
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = prior;
            }
        }

        static byte[] SampleMask(RenderTexture subject)
        {
            int w = subject.width / 3, h = subject.height / 3;
            var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var prior = RenderTexture.active;
            try
            {
                Graphics.Blit(subject, small);
                RenderTexture.active = small;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                return Array.ConvertAll(image.GetPixels32(), c => c.a);
            }
            finally
            {
                RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(small);
                Object.Destroy(image);
            }
        }

        // Project the actual animated rig through its portrait lens and mirrored UI.
        static void AssertClear(object studio, string joint, byte[] mask, int width, string name)
        {
            var zed = Field(studio, "zed");
            var lens = (Camera)Field(zed, "lens");
            var guest = (RawImage)Field(studio, "guest");
            var person = ((RawImage)Field(studio, "person")).rectTransform;
            var point = lens.WorldToViewportPoint(((Transform)Field(zed, joint)).position);
            var uv = Rect.PointToNormalized(guest.uvRect, point);
            var world = guest.rectTransform.TransformPoint(Rect.NormalizedToPoint(guest.rectTransform.rect, uv));
            var frame = Rect.PointToNormalized(person.rect, person.InverseTransformPoint(world));
            Assert.That(frame.x, Is.InRange(.025f, .975f), name + " " + joint + " off frame");
            Assert.That(frame.y, Is.InRange(.19f, .975f), name + " " + joint + " outside card");
            int x = (int)(frame.x * width), y = (int)(frame.y * (mask.Length / width));
            Assert.Less(mask[y * width + x], 50, name + " covered " + joint + " at " + frame);
        }

        [UnityTest]
        public IEnumerator RendersBothFormatsAndAllGestures()
        {
            object record = Construct("SelfieRecord", 7, 9, 4, true, 7, "Ember");
            var poses = Enum.GetValues(Game("DeadWave.ZedPortrait+Pose"));
            Assert.AreEqual(3, poses.Length);
            foreach (var tall in new[] { true, false })
            {
                var owner = Own(new GameObject("Offscreen studio"));
                using var camera = (IDisposable)Construct("SelfieCamera", tall);
                using var studio = (IDisposable)Construct("SelfieStudio", owner.transform, fonts, record, tall);
                var subject = (RenderTexture)Field(camera, "Subject");
                var frame = (RenderTexture)studio.GetType().GetProperty("Frame", Instance).GetValue(studio);
                var compose = studio.GetType().GetMethod("Compose", Instance);
                var capture = studio.GetType().GetMethod("Capture", Instance);
                var setMask = studio.GetType().GetMethod("SetSubjectMask", Instance);
                var center = studio.GetType().GetProperty("GuestCenterX", Instance);
                var entrance = Selfie.GetMethod("Entrance", Static);
                float Center() => (float)center.GetValue(studio);
                byte[] Move(float x, float zoom = 1)
                {
                    if (x > 0) PositionSample(subject, x, zoom);
                    var alpha = SampleMask(subject);
                    setMask.Invoke(studio, new object[] { alpha, subject.width / 3, subject.height / 3 });
                    return alpha;
                }
                void Compose(object pose, float elapsed)
                {
                    object amount = entrance.Invoke(null, new object[] { elapsed });
                    compose.Invoke(studio, new[] { subject, pose, amount, elapsed });
                }

                // The first shot uses the original left-aligned editor sample.
                foreach (var (position, x, zoom) in new[] {
                    ("", 0f, 1f), ("Center", .5f, 1f), ("Right", .72f, 1f),
                    ("Close", .5f, tall ? 1.25f : 1.8f) })
                {
                    var mask = Move(x, zoom);
                    Compose(poses.GetValue(0), 0);
                    // Compare sampled guest pixels with the same input before the entrance.
                    var empty = (Texture2D)capture.Invoke(studio, new object[] { true });
                    var previous = new List<Color32[]> { GuestArea(empty) };
                    Object.Destroy(empty);
                    foreach (object pose in poses)
                    {
                        var name = (tall ? "Tall" : "Wide") + position + pose;
                        if (!tall && x == 0) SelfiePreviews.Sequence(frame, name, t => Compose(pose, t));
                        Compose(pose, 3);
                        var card = (Texture2D)capture.Invoke(studio, new object[] { true });
                        SelfiePreviews.Photo(card, name);
                        Assert.AreEqual(tall ? 1080 : 1920, card.width);
                        Assert.AreEqual(tall ? 1920 : 1080, card.height);
                        if (x != .5f) Assert.AreEqual(x < .5f, Center() > .5f, name + " must use the free side");
                        AssertClear(studio, "head", mask, subject.width / 3, name);
                        AssertClear(studio, "mount", mask, subject.width / 3, name);
                        var guest = GuestArea(card);
                        foreach (var prior in previous)
                            CollectionAssert.AreNotEqual(prior, guest, name + " missing or indistinguishable");
                        previous.Add(guest);
                        Object.Destroy(card);
                        yield return null;
                    }
                    if (position == "Center")
                    {
                        float before = Center();
                        foreach (float offset in new[] { .005f, -.005f, .005f })
                        {
                            Move(.5f + offset);
                            Compose(poses.GetValue(2), 3);
                            Assert.AreEqual(before, Center(), .04f, "Minor motion made ZED jump");
                        }
                    }
                }
            }
        }

        static Color32[] GuestArea(Texture2D photo)
        {
            // ZED can be on either side. Exclude the card border and pose caption.
            var sample = new List<Color32>();
            for (int y = photo.height / 4; y < photo.height * 3 / 4; y += 32)
                for (int x = 48; x < photo.width - 48; x += 32)
                    sample.Add(photo.GetPixel(x, y));
            return sample.ToArray();
        }
    }
}
#endif
