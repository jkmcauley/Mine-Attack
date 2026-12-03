using TMPro;
using UnityEngine;

namespace Project.UI
{
    public static class PixelLabel
    {
        public static TextMeshProUGUI Add(Transform parent, string text, float fontSize, Color color, bool raycast = false)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.raycastTarget = raycast;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }
    }
}
