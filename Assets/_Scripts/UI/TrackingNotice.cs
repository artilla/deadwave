using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static DeadWave.MenuTypography;

namespace DeadWave
{
    // Shown while AR starts or loses tracking. This was IMGUI, whose first label makes Unity open every
    // system font: a 5-7 second freeze on recent iPhones. Use only the fonts that ship with the game.
    internal sealed class TrackingNotice
    {
        readonly Canvas canvas;
        readonly RectTransform panel;
        readonly Text message;
        string shown;
        Vector2 size;
        Rect area;

        internal TrackingNotice(Transform owner, Font font, UnityAction home)
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Tracking notice", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(owner, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000; // Above the HUD, below the selfie screen.
            panel = RectAt(root.transform, "Panel", Vector2.zero, 0, 0, 388, 134);
            Paint(panel, null, new Color(.035f, .07f, .07f, .96f)).raycastTarget = true;
            message = Caption(RectAt(panel, "Message", Middle, 0, 28, 346, 66), font, "");
            var button = RectAt(panel, "Main menu", Middle, 0, -37, 156, 48);
            Control(button, home);
            var label = Fill(button, "Label");
            label.sizeDelta = new Vector2(-12, -8);
            Caption(label, font, "Main menu");
        }

        static Text Caption(RectTransform rect, Font font, string text)
        {
            var label = Write(rect, font, text, 17, Paper);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 17;
            return label;
        }

        internal void Show(string text, Vector2 screen, Rect safe)
        {
            if (!canvas) return;
            if (text != shown) GameText.Set(message, shown = text);
            if (screen != size || safe != area) Fit(screen, safe);
            if (!canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true);
        }

        void Fit(Vector2 screen, Rect safe)
        {
            float unit = Mathf.Min(safe.width / 420, safe.height / 260);
            if (unit <= 0) return;
            size = screen;
            area = safe;
            canvas.scaleFactor = unit;
            float y = safe.center.y;
            // Keep the AR recovery prompt clear of the central mission title.
            if (screen.y > screen.x) y -= Mathf.Min(168 * unit, safe.height / 2 - 85 * unit);
            panel.anchoredPosition = new Vector2(safe.center.x, y) / unit + new Vector2(0, -9);
        }

        internal void Hide()
        {
            if (canvas && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
        }
    }
}
