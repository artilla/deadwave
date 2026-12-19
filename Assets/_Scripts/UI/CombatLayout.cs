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
        readonly System.Collections.Generic.Dictionary<Graphic, Color> colors = new();
        RawImage strip;
        Rect lastSafe;
        Vector2 lastSize;

        internal CombatLayout(Transform root)
        {
            this.root = root;
            scaler = root.GetComponent<CanvasScaler>();
            landscapeResolution = scaler.referenceResolution;
            landscapeMode = scaler.screenMatchMode;
            Refresh();
        }

        internal void Refresh()
        {
            var size = new Vector2(Screen.width, Screen.height);
            var safe = PortraitLayout.Safe;
            if (size.x <= 0 || size.y <= 0 || (lastSize == size && lastSafe == safe)) return;
            lastSize = size;
            lastSafe = safe;
            layout.Restore();
            scaler.referenceResolution = landscapeResolution;
            scaler.screenMatchMode = landscapeMode;
            if (strip) strip.gameObject.SetActive(PortraitLayout.Active);
            if (!PortraitLayout.Active)
            {
                foreach (var pair in colors)
                    if (pair.Key) pair.Key.color = pair.Value;
                colors.Clear();
                return;
            }

            // A stable 960-unit width inside the cutouts, independent of phone height.
            float unit = 960f / safe.width;
            scaler.referenceResolution = new Vector2(size.x * unit, 1600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            var hud = root.Find("PlayerUI/SafeArea");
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
                // The landscape prefab uses low-alpha labels that disappear against bright camera feeds.
                foreach (string group in new[]{"Time","Health","Weapon","Funds","PauseButton"})
                {
                    var part = hud.Find(group);
                    if (!part) continue;
                    foreach (var graphic in part.GetComponentsInChildren<Graphic>(true))
                    {
                        Color tint = graphic.color;
                        if (tint.a <= 0 || tint.a >= .95f) continue;
                        colors.TryAdd(graphic,tint);
                        tint.a = .96f;
                        graphic.color = graphic.name == "DayText (TMP)" ? MenuTypography.Gold : tint;
                    }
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
            var input = root.Find("ARMobileInputUI");
            if (input)
            {
                var bottom = new Vector2(safe.center.x / size.x,safe.yMin / size.y);
                layout.Place(input.Find("ShotButton"),bottom,293,166,1.1f);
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
