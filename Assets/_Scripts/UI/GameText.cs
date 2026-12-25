using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadWave
{
    // Only player-facing copy goes through this table. Store identifiers, localized
    // prices, save keys and event names always retain their original values.
    internal static class GameText
    {
        static readonly SystemLanguage Language = Application.systemLanguage;
        static readonly Dictionary<string,string> Words = Load(Language);
        internal static bool Localized => Words.Count != 0;
        internal static bool Arabic => Language == SystemLanguage.Arabic && Localized;
        static Font arabic;
        static TMP_FontAsset arabicTmp;
        internal static Font ArabicFont => arabic ? arabic : arabic = Resources.Load<Font>("NotoSansArabic-Regular");

        static Dictionary<string,string> Load(SystemLanguage language)
        {
            var words = new Dictionary<string,string>();
            int column = language switch {
                SystemLanguage.Portuguese => 1, SystemLanguage.Spanish => 2,
                SystemLanguage.Arabic => 3, _ => 0
            };
            if (column == 0) return words;
            var table = Resources.Load<TextAsset>("DeadWaveText");
            if (!table) return words;
            foreach (string row in table.text.Split('\n'))
            {
                string[] fields = row.TrimEnd('\r').Split('|');
                if (fields.Length == 4) words.Add(fields[0], fields[column].Replace("\\n", "\n"));
            }
            return words;
        }

        internal static string Get(string text) =>
            !string.IsNullOrEmpty(text) && Words.TryGetValue(text, out string value) ? value : text;

        internal static string Format(string key, params object[] values) => string.Format(Get(key), values);

        internal static string Pair(string left, string right) =>
            Arabic ? Get(right) + "   /   " + Get(left) : Get(left) + "   /   " + Get(right);

        internal static void Set(Text label, string value)
        {
            label.text = Get(value);
            if (!Localized || string.IsNullOrEmpty(value) || value.StartsWith("DEAD <")) return;
            if (Arabic && HasArabic(label.text)) label.font = ArabicFont;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = Mathf.Max(10, label.fontSize / 2);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
        }

        static bool HasArabic(string value)
        {
            foreach (char c in value)
                if (c >= '\uFE70' && c <= '\uFEFF' || c >= '\uFB50' && c <= '\uFDFF') return true;
            return false;
        }

        internal static void Set(TMP_Text label, string value)
        {
            value = Get(value);
            if (Arabic && !string.IsNullOrEmpty(value) && HasArabic(value))
            {
                if (!arabicTmp) arabicTmp = TMP_FontAsset.CreateFontAsset(ArabicFont);
                label.font = arabicTmp;
                // The lines and number runs were ordered offline. Avoid a second reversal.
                label.isRightToLeftText = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = Mathf.Min(label.fontSizeMin, 14);
            }
            label.text = value;
        }
    }
}
