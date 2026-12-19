using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    // Only capture authored geometry. Text, visibility, bindings and game state stay live.
    internal sealed class PortraitLayout
    {
        readonly Dictionary<RectTransform, Geometry> original = new();
        struct Geometry
        {
            public Vector2 min, max, position, size;
            public Vector3 scale;
        }

        internal static bool Active => Screen.height > Screen.width;
        internal static Rect Safe
        {
            get
            {
                var rect = Screen.safeArea;
                return rect.width > 0 && rect.height > 0 ? rect : new Rect(0,0,Screen.width,Screen.height);
            }
        }

        internal void Place(Transform target, Vector2 anchor, float x, float y, float scale = 1,
            float? width = null, float? height = null)
        {
            if (target is not RectTransform r) return;
            if (!original.ContainsKey(r))
                original.Add(r, new Geometry { min = r.anchorMin, max = r.anchorMax,
                    position = r.anchoredPosition, size = r.sizeDelta, scale = r.localScale });
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = new Vector2(x,y);
            r.localScale = Vector3.one * scale;
            r.sizeDelta = new Vector2(width ?? r.sizeDelta.x, height ?? r.sizeDelta.y);
        }

        internal void Restore()
        {
            foreach (var item in original)
            {
                var r = item.Key;
                if (!r) continue;
                var saved = item.Value;
                r.anchorMin = saved.min;
                r.anchorMax = saved.max;
                r.anchoredPosition = saved.position;
                r.sizeDelta = saved.size;
                r.localScale = saved.scale;
            }
            original.Clear();
        }

        internal static Rect Cover(Texture texture, Rect strip, float aspect)
        {
            if (!texture || aspect <= 0 || !Active) return strip;
            float ratio = aspect * texture.height * strip.height / (texture.width * strip.width);
            var size = Vector2.Scale(strip.size, new Vector2(Mathf.Min(1,ratio),Mathf.Min(1,1/ratio)));
            return new Rect(strip.center - size * .5f, size);
        }
    }
}
