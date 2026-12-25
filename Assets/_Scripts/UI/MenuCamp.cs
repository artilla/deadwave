using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using static DeadWave.MenuTypography;

namespace DeadWave
{
    internal sealed class MenuCamp : MonoBehaviour
    {
        // Local +Z points away from the player, even after the AR camp is recentered.
        internal const float BarricadeZ = 1.31f;
        const float SignX = 1.89f;
        static readonly Vector3 FirePit = new Vector3(0, 0, -.74f);

        MainMenuManager menu;
        Camera view;
        Transform campaign, survival;
        Text prompt;
        ZedPortrait zed;
        bool tracking;
        Vector2 displaySize;
        ScreenOrientation orientation;
        int settleFrames;
        readonly Dictionary<string, Transform> props = new Dictionary<string, Transform>();

        internal void Arrange(MainMenuManager owner, GameObject[] cast, AnimationClip[] idle, AnimationClip[] actions)
        {
            menu = owner;
            view = owner.mainCamera.GetComponent<Camera>();
            foreach (var obj in gameObject.scene.GetRootGameObjects()) props[obj.name] = obj.transform;
            // Retire the distant crowd, wreckage and furniture in this scene only.
            foreach (string key in new[] { "GameObject", "GameObject (1)", "zdog", "zdog (1)",
                "Garbages", "Vehicles", "Debrises", "Tires_Concrete_1A", "Stop_Sign_1A", "Arrow_Sign_1A 1",
                "TentOpen_mdl", "mattress", "Divan", "chair_01", "bed_setka", "Shelves_1A", "Barrel1", "Barrel2",
                "Barrel2 (1)", "Smoke", "Fires", "FireHeavy_01 (2)", "Palettes_2A", "Stol - Settings Menu", "Weapon - Shop Menu" })
                if (props.TryGetValue(key, out var obj)) obj.gameObject.SetActive(false);

            // Keep social links to the left of the play area, out of the opening view.
            foreach (string key in new[] { "Facebook", "Instagram", "Youtube" })
                props["Social Menu - " + key].position += new Vector3(-2.6f, 0, -2.7f);
            var reticle = owner.mainCanvas.transform.Find("Image");
            if (reticle) reticle.gameObject.SetActive(false);
            Recenter();
            Place("Campfire_mdl", FirePit.x, 0, FirePit.z, 1.04f);
            var barrel = Place("Barrel_With_Fire_1A(LIT)", 4.68f, .46f, BarricadeZ, .79f);
            var left = Place("Barrel_With_Fire_1A", -4.68f, .46f, BarricadeZ, .79f);
            var fire = Instantiate(barrel.GetChild(0), transform, false);
            fire.localPosition = FirePit + Vector3.up * .18f;
            fire.localScale = Vector3.one * .35f;
            // Keep the foreground smoke below the lead actor's face.
            foreach (var smoke in fire.GetComponentsInChildren<ParticleSystem>())
                if (smoke.transform != fire) smoke.gameObject.SetActive(false);
            var glow = fire.GetComponentInChildren<Light>();
            if (glow)
            {
                glow.range = 4.6f;
                glow.color = new Color(1, .63f, .29f);
                glow.intensity = 1.35f;
            }
            foreach (Transform drum in new[] { left, barrel })
                drum.GetChild(0).localPosition += Vector3.up * .69f;
            foreach (var particle in GetComponentsInChildren<ParticleSystem>())
            {
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var settings = particle.main;
                settings.scalingMode = ParticleSystemScalingMode.Hierarchy;
                settings.simulationSpace = ParticleSystemSimulationSpace.Local;
                settings.startLifetimeMultiplier *= .78f;
                settings.prewarm = settings.loop;
                particle.Play(false);
            }
            Place("Palettes_2E", 3.83f, .35f, 1.43f, .57f, -18);
            Place("Palettes_1A", -3.88f, .12f, 1.15f, .74f, 17);
            Place("Tires_1D 1", -3.51f, .21f, 1.05f, .69f);
            var crate = Place("Weapon Crate", 3.62f, 0, .12f, 1.5f, -21);
            var second = Instantiate(crate, transform, false);
            second.localPosition = new Vector3(-3.82f, 0, .01f);
            second.localRotation = Quaternion.Euler(0, 18, 0);
            foreach (Transform wire in props["egozas"]) wire.gameObject.SetActive(false);
            foreach (int side in new[] { -1, 1 })
            {
                var wire = Instantiate(props["egozas"].GetChild(0), transform, false);
                wire.localPosition = new Vector3(side * 4.42f, .61f, 1.95f);
                wire.localRotation = Quaternion.Euler(0, 90 - side * 15, 0);
                wire.gameObject.SetActive(true);
                Contact(side * 3.85f, .75f, 3.36f, 2.25f);
                Contact(side * SignX, 0, 2.8f, .81f);
            }
            Contact(FirePit.x, FirePit.z, 1.5f, 1.25f);
            var fill = new GameObject("Warm fill").AddComponent<Light>();
            fill.transform.SetParent(transform, false);
            fill.transform.localRotation = Quaternion.Euler(19, -17, 0);
            fill.type = LightType.Directional;
            fill.color = new Color(1, .86f, .69f);
            fill.intensity = .49f;
            var horde = gameObject.AddComponent<CampHorde>();
            horde.Populate(cast, idle, actions);
            foreach (var actor in GetComponentsInChildren<Animator>())
                if (actor.isHuman) Contact(actor.transform.localPosition.x, actor.transform.localPosition.z, 1.5f, 1.1f);
            PlaceFeedingPair();
            zed = new ZedPortrait(null);
            zed.InCamp(transform);
            Contact(2.05f,BarricadeZ+1.20f,1.04f,.83f);
            campaign = Sign(true);
            survival = Sign(false);
            props.Clear();
        }

        void PlaceFeedingPair()
        {
            // Retain the authored relative pose and the Eating / Titching controllers.
            var jill = props["Jill"];
            var derrick = props["Derrick"];
            var pair = new GameObject("Feeding pair").transform;
            pair.position = jill.position;
            foreach (var actor in new[] { jill, derrick })
            {
                actor.SetParent(pair, true);
                var animator = actor.GetComponent<Animator>();
                animator.applyRootMotion = false;
                animator.fireEvents = false;
            }
            pair.SetParent(transform, false);
            // Leave room for both the outstretched arm and the kicking legs beyond the drums.
            pair.localScale = Vector3.one * .314f;
            pair.localPosition = new Vector3(-.58f, .08f, BarricadeZ + 1.12f);
            Contact(0, pair.localPosition.z, 2.9f, 1.4f);
        }

        Transform Place(string key, float x, float y, float z, float scale, float yaw = 0)
        {
            var obj = props[key];
            obj.SetParent(transform, false);
            obj.localPosition = new Vector3(x, y, z);
            obj.localRotation = Quaternion.Euler(0, yaw, 0);
            obj.localScale = Vector3.one * scale;
            return obj;
        }

        void Contact(float x, float z, float w, float h)
        {
            var rect = RectAt(transform, "Contact", Middle, 0, 0, w, h);
            rect.localPosition = new Vector3(x, .005f, z);
            rect.localRotation = Quaternion.Euler(90, 0, 0);
            rect.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            Paint(rect, menu.contact, Color.white);
        }

        Transform Sign(bool story)
        {
            string name = story ? "Campaign" : "Survival";
            var root = Place("Billboard - Play " + name + " Menu", story ? -SignX : SignX, 0, 0, 1);
#if !UNITY_ANDROID
            var oldButton = root.GetComponentInChildren<Button>(true);
#endif
            foreach (Transform child in root) child.gameObject.SetActive(false);
            var collider = root.GetComponent<BoxCollider>();
            collider.center = new Vector3(0, .76f, 0);
            collider.size = new Vector3(2.06f, .91f, .09f);
            var steel = props["Barrel_With_Fire_1A"].GetComponent<Renderer>().sharedMaterial;
            foreach (float x in new float[] { -.75f, .75f })
            {
                Support(root, steel, new Vector3(x, .31f, .06f), new Vector3(.082f, .62f, .09f));
                Support(root, steel, new Vector3(x, .035f, .03f), new Vector3(.22f, .07f, .42f));
            }
            Support(root, steel, new Vector3(0, .76f, .064f), new Vector3(2, .85f, .09f));
            var face = RectAt(root, name, Middle, 0, .76f, 768, 336);
            face.localScale = Vector3.one * (2.08f / 768);
            var canvas = face.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            var plate = Paint(face, story ? menu.campaign : menu.survival, Color.white);
#if !UNITY_ANDROID
            face.gameObject.AddComponent<GraphicRaycaster>();
            plate.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.onClick = oldButton.onClick;
#endif
            var font = menu.typography;
            var heading = Write(RectAt(face, "Mode", Middle, 0, 39, 690, 174), font.headline,
                name.ToUpperInvariant(), 146, story ? Gold : Paper);
            heading.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -6);
            font.Icon(face, Glyph.Play, -193, -83, 45, story ? Gold : Paper);
            var text = Write(RectAt(face, "Play", Middle, 32, -83, 390, 70), font.caption, "PLAY ENDLESS", 49, Paper);
            if (story) prompt = text;
            root.GetComponent<ARSelectableMenu>().BindSign(face);
            return face;
        }

#if UNITY_ANDROID
        // Keep the sign in the AR scene, but route the tap through the same
        // overlay as the rest of the menu. Later siblings take priority.
        internal void BindSigns(RectTransform root)
        {
            Bind(campaign, ARZombieShooter.GamePlayMode.Story);
            Bind(survival, ARZombieShooter.GamePlayMode.Survival);

            void Bind(Transform sign, ARZombieShooter.GamePlayMode mode)
            {
                var area = Fill(root, sign.name + " input");
                var hit = area.gameObject.AddComponent<SignHit>();
                hit.face = (RectTransform)sign;
                hit.view = view;
                var surface = area.gameObject.AddComponent<Image>();
                surface.color = Color.clear;
                var button = area.gameObject.AddComponent<Button>();
                button.targetGraphic = sign.GetComponent<RawImage>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    if (!this || !isActiveAndEnabled || ZombieSelfie.Showing) return;
                    menu.OnPlayGameClicked((int)mode);
                });
            }
        }
#endif

        static void Support(Transform parent, Material material, Vector3 pos, Vector3 size)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = "Steel frame";
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localScale = size;
        }

        public void SetDay(int day, bool resume)
        {
            GameText.Set(prompt, GameText.Format(resume ? "CONTINUE DAY {0}" : "START DAY {0}", day.ToString("00")));
            prompt.resizeTextForBestFit = true;
            prompt.resizeTextMinSize = GameText.Localized ? 20 : 32;
            prompt.resizeTextMaxSize = 49;
            prompt.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        public void Recenter()
        {
            // Set the pose once. Do not parent the camp to the phone during tracking.
            displaySize = new Vector2(Screen.width, Screen.height);
            orientation = Screen.orientation;
            var cam = view.transform;
            var rotation = Quaternion.LookRotation(cam.forward, Vector3.up);
            float height = 8 * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
            float scale = height / 4.62f * Mathf.Min(1, view.aspect / 1.94f);
            transform.SetPositionAndRotation(cam.position + rotation * new Vector3(0, -.74f * scale, 4),
                rotation * Quaternion.Euler(-13, 0, 0));
            transform.localScale = Vector3.one * scale;
        }

        void OnDestroy() => zed?.Dispose();

        void LateUpdate()
        {
            if (ZombieSelfie.Showing) return;
            zed?.LookAtPlayer(Time.unscaledTime);
            // Wait for the AR camera projection to catch up with the rotated display.
            if (displaySize != new Vector2(Screen.width, Screen.height) || orientation != Screen.orientation)
            {
                displaySize = new Vector2(Screen.width, Screen.height);
                orientation = Screen.orientation;
                settleFrames = 3;
            }
            if (settleFrames > 0 && --settleFrames == 0) Recenter();
            if (!tracking && ARSession.state == ARSessionState.SessionTracking)
            {
                tracking = true;
                Recenter();
            }
        }

        public bool NeedsCenter => !Visible(campaign) || !Visible(survival);
        bool Visible(Transform sign)
        {
            var p = view.WorldToViewportPoint(sign.position);
            return p.z > 0 && p.x > .12f && p.x < .88f && p.y > .28f && p.y < .79f;
        }
    }

#if UNITY_ANDROID
    internal sealed class SignHit : MonoBehaviour, ICanvasRaycastFilter
    {
        internal RectTransform face;
        internal Camera view;

        public bool IsRaycastLocationValid(Vector2 point, Camera eventCamera)
        {
            if (!face || !face.gameObject.activeInHierarchy || !view ||
                !view.isActiveAndEnabled || ZombieSelfie.Showing) return false;
            // The camp can move, rotate or go behind the camera between taps.
            if (view.WorldToScreenPoint(face.position).z <= view.nearClipPlane) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(face, point, view);
        }
    }
#endif
}
