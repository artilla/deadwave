using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    internal sealed class CombatLayout
    {
        readonly Transform root;
        readonly CanvasScaler scaler;
        readonly Vector2 landscapeResolution;
        readonly CanvasScaler.ScreenMatchMode landscapeMode;
        readonly PortraitLayout layout = new();
        readonly Dictionary<Graphic, Color> colors = new();
        readonly Dictionary<FP_Button, float> idleAlpha = new();
        readonly List<GameObject> landscapePlates = new();
        readonly List<UnityEngine.UI.Outline> iconEdges = new();
        static readonly Color32 Glass = new(36, 53, 56, 88);
        RawImage strip;
        Rect lastSafe;
        Vector2 lastSize;

        internal CombatLayout(Transform root)
        {
            this.root = root;
            scaler = root.GetComponent<CanvasScaler>();
            landscapeResolution = scaler.referenceResolution;
            landscapeMode = scaler.screenMatchMode;
            PrepareControls(root.Find("ARMobileInputUI"), root.Find("PlayerUI/SafeArea"));
            Refresh();
        }

        void PrepareControls(Transform input, Transform hud)
        {
            // Parent images are the touchable rings. The new faces sit behind the icons
            // and follow the moving shot button without adding hit targets.
            if (input)
            {
                foreach (string name in new[] { "ShotButton", "ReloadButton", "ChangeButton", "GrenadeButton" })
                {
                    var control = input.Find(name);
                    if (!control || !control.TryGetComponent<FP_Button>(out var button)) continue;
                    idleAlpha.Add(button, button.defaultAlpha);
                    EdgeIcons(control);
                    var rect = MenuTypography.Fill(control, "Landscape fill");
                    rect.SetAsFirstSibling();
                    var face = rect.gameObject.AddComponent<CombatButtonFace>();
                    face.raycastTarget = false;
                    face.color = Glass;
                    landscapePlates.Add(rect.gameObject);
                }
            }
            if (!hud) return;
            AddPlate(hud.Find("PauseButton"), 0, 0, 96);
            AddPlate(hud.Find("Funds"), -48, 5, 236);
        }

        // Put contrast immediately around the glyph, leaving the camera feed visible.
        void EdgeIcons(Transform control)
        {
            foreach (var image in control.GetComponentsInChildren<Image>(true))
            {
                if (image.transform == control || !image.sprite) continue;
                var edge = image.gameObject.AddComponent<UnityEngine.UI.Outline>();
                edge.effectColor = new Color32(14, 25, 27, 182);
                float width = 2.5f / Mathf.Max(1, image.rectTransform.localScale.x);
                edge.effectDistance = new Vector2(width, -width);
                iconEdges.Add(edge);
            }
        }

        void AddPlate(Transform control, float x, float y, float width)
        {
            if (!control) return;
            EdgeIcons(control);
            var rect = MenuTypography.RectAt(control, "Landscape plate", MenuTypography.Middle, x, y, width, 96);
            rect.SetAsFirstSibling();
            MenuTypography.Paint(rect, null, Glass);
            landscapePlates.Add(rect.gameObject);
        }

        void ApplyContrast(Transform hud, bool portrait)
        {
            foreach (var pair in colors)
                if (pair.Key) pair.Key.color = pair.Value;
            colors.Clear();
            foreach (var plate in landscapePlates)
                if (plate) plate.SetActive(!portrait);
            foreach (var edge in iconEdges)
                if (edge) edge.enabled = !portrait;
            foreach (var pair in idleAlpha)
            {
                var button = pair.Key;
                if (!button) continue;
                button.defaultAlpha = portrait ? pair.Value : .9f;
                if (portrait) continue;
                foreach (var image in button.GetComponentsInChildren<Image>(true))
                {
                    colors[image] = image.color;
                    image.color = button.Dynamic && image.transform == button.transform
                        ? MenuTypography.Gold : MenuTypography.Paper;
                }
            }
            if (!hud) return;
            foreach (string group in new[] { "Time", "Health", "Weapon", "Funds", "PauseButton" })
            {
                if (!portrait && group != "Funds" && group != "PauseButton") continue;
                var part = hud.Find(group);
                if (!part) continue;
                foreach (var graphic in part.GetComponentsInChildren<Graphic>(true))
                {
                    Color tint = graphic.color;
                    if (tint.a <= 0 || tint.a >= .95f || landscapePlates.Contains(graphic.gameObject)) continue;
                    colors[graphic] = tint;
                    tint.a = .96f;
                    graphic.color = graphic.name == "DayText (TMP)" ? MenuTypography.Gold : tint;
                }
            }
        }

        internal void Refresh()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var safe = PortraitLayout.Safe;
            if (size.x <= 0 || size.y <= 0 || (lastSize == size && lastSafe == safe)) return;
            lastSize = size;
            lastSafe = safe;
            // End the drag in the old anchor space before saving or restoring geometry.
            var input = root.Find("ARMobileInputUI");
            var shot = input ? input.Find("ShotButton") : null;
            if (shot && shot.TryGetComponent<FP_Button>(out var fire)) fire.CancelDrag();
            layout.Restore();
            scaler.referenceResolution = landscapeResolution;
            scaler.screenMatchMode = landscapeMode;
            var hud = root.Find("PlayerUI/SafeArea");
            bool portrait = PortraitLayout.Active;
            if (strip) strip.gameObject.SetActive(portrait);
            ApplyContrast(hud, portrait);
            if (!portrait) return;

            // A stable 960-unit width inside the cutouts, independent of phone height.
            float unit = 960f / safe.width;
            scaler.referenceResolution = new Vector2(size.x * unit, 1600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            var top = Vector2.up;
            var center = Vector2.one * .5f;
            if (hud)
            {
                if (!strip)
                {
                    var background = MenuTypography.RectAt(hud,"Portrait status",new Vector2(.5f,1),0,-114,940,222);
                    strip = MenuTypography.Paint(background,null,new Color32(7,18,17,200));
                    background.SetAsFirstSibling();
                }
                layout.Place(hud.Find("Time"), top, 108,-17,.72f);
                layout.Place(hud.Find("Funds"), Vector2.one,-276,-10,.72f,348,130);
                layout.Place(hud.Find("Funds/Text (TMP)"),new Vector2(1,.5f),-10,0,.82f);
                layout.Place(hud.Find("PauseButton"), Vector2.one,-75,-61,1,102,102);
                layout.Place(hud.Find("Health"),top,36,-197,.84f);
                layout.Place(hud.Find("Weapon"),top,565,-80,.73f);
                // Projectiles are aimed through the full camera center, not the safe-area center.
                Vector2 delta = (size * .5f - safe.center) * unit;
                layout.Place(hud.Find("AIM"),center,delta.x,delta.y,1.2f);
            }
            if (input)
            {
                var bottom = new Vector2(safe.center.x / size.x,safe.yMin / size.y);
                layout.Place(shot,bottom,293,166,1.1f);
                layout.Place(input.Find("ReloadButton"),bottom,338,415,1.14f);
                layout.Place(input.Find("ChangeButton"),bottom,-330,380,1.14f);
                layout.Place(input.Find("GrenadeButton"),bottom,-330,164,1.14f);
            }
            var middle = safe.center / size;
            var dialog = root.Find("PopupUI/View/dialog");
            if (dialog)
            {
                layout.Place(dialog,middle,0,0,1,883,394);
                layout.Place(dialog.Find("Title"),new Vector2(.5f,1),0,-85,1,850,146);
                layout.Place(dialog.Find("Desc"),new Vector2(.5f,1),0,-263,1,840,186);
            }
        }
    }
}
