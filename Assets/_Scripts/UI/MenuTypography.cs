using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace DeadWave
{
    [System.Serializable]
    public sealed class MenuTypography
    {
        public Font headline, caption, body;
        public Texture2D controls;
        public enum Glyph { Coin, Settings, Gun, Bag, Play, Warning }
        public static readonly Color Gold = new Color32(255, 199, 70, 255);
        public static readonly Color Paper = new Color32(255, 249, 229, 255);
        public static readonly Color Ink = new Color32(7, 18, 17, 234);
        public static readonly Vector2 Middle = new Vector2(.5f, .5f);

        public static RectTransform RectAt(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static RectTransform Fill(Transform parent, string name)
        {
            var r = RectAt(parent, name, Middle, 0, 0, 0, 0);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            return r;
        }

        public static RawImage Paint(RectTransform r, Texture texture, Color color)
        {
            var image = r.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public void Icon(Transform parent, Glyph glyph, float x, float y, float width, Color color)
        {
            var r = RectAt(parent, glyph.ToString(), Middle, x, y, width, width);
            Paint(r, controls, color).uvRect = new Rect((int)glyph / 6f, 0, 1f / 6f, 1);
        }

        public static Text Write(RectTransform rect, Font font, string text, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            GameText.Set(label, text);
            return label;
        }

        public void Logo(RectTransform rect, int size)
        {
            rect.localRotation = Quaternion.Euler(0, 0, 2.6f);
            var label = Write(rect, headline, "DEAD <color=#FF4935>WAVE</color>", size, Paper, TextAnchor.MiddleLeft);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .8f);
            shadow.effectDistance = new Vector2(1, -3);
        }

        public static Button Control(RectTransform rect, UnityAction act)
        {
            Paint(rect, null, new Color(1, 1, .91f, .58f));
            var face = Fill(rect, "Face");
            face.sizeDelta = new Vector2(-3, -3);
            var bg = Paint(face, null, Ink);
            bg.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.pressedColor = Gold;
            button.colors = colors;
            if (act != null) button.onClick.AddListener(act);
            return button;
        }
    }
}
