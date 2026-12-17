using System.Collections.Generic;
using SIS;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One vector emblem shared by shop previews, profile and the results screen.
public sealed class WaveBadge : MaskableGraphic
{
    internal static readonly Dictionary<string, (int cost, Color tint, int rays)> Styles = new()
    {
        ["Classic"] = (0, Color.white, 4),
        ["Aurora"] = (-1, new Color32(91, 255, 211, 255), 8),
        ["Ember"] = (350, new Color32(255, 128, 78, 255), 5),
        ["Frost"] = (900, new Color32(92, 201, 255, 255), 6),
        ["Eclipse"] = (2400, new Color32(202, 147, 255, 255), 10),
        ["Crown"] = (5000, new Color32(255, 207, 80, 255), 12)
    };

    int rays;
    Color baseColor;
    TMP_Text label;

    internal static WaveBadge Create(Transform parent, string style, float size)
    {
        var badge = new GameObject("WaveBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(WaveBadge))
            .GetComponent<WaveBadge>();
        badge.raycastTarget = false;
        badge.rectTransform.SetParent(parent, false);
        badge.rectTransform.sizeDelta = Vector2.one * size;
        badge.SetStyle(style);
        return badge;
    }

    internal static void Apply(TMP_Text text)
    {
        if (!text) return;
        var badge = text.GetComponentInChildren<WaveBadge>(true);
        string style = DBManager.ActiveBadge;
        if (string.IsNullOrEmpty(style) || style == "Classic" || !Styles.ContainsKey(style))
        {
            if (badge) { text.color = badge.baseColor; badge.gameObject.SetActive(false); }
            return;
        }
        if (!badge)
        {
            badge = Create(text.transform, style, text.fontSize);
            badge.baseColor = text.color;
            badge.label = text;
        }
        badge.gameObject.SetActive(true);
        badge.SetStyle(style);
        text.color = badge.color;
    }

    void LateUpdate()
    {
        if (!label || label.textInfo.characterCount == 0) return;
        var bounds = label.textBounds;
        float size = Mathf.Max(1, bounds.size.y * 1.15f);
        rectTransform.sizeDelta = Vector2.one * size;
        rectTransform.localPosition = new Vector3(bounds.min.x - size * .72f, bounds.center.y, 0);
    }

    void SetStyle(string style)
    {
        var data = Styles[style];
        color = data.tint;
        rays = data.rays;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * .48f;
        void Ring(int n, float outer, float inner, float inset, Color tint)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float angle = 2 * Mathf.PI * i / n;
                var p = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * radius * (i % 2 == 0 ? outer : inner);
                mesh.AddVert(p, tint, Vector2.zero);
                mesh.AddVert(p * inset, Color.Lerp(tint, Color.white, .55f), Vector2.zero);
                int a = start + i * 2, b = start + (i + 1) % n * 2;
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
        Ring(8, 1, .88f, .94f, color);
        Ring(rays * 2, .79f, .43f, .66f, color);
        Ring(4, .25f, .2f, 0, Color.white);
    }
}
