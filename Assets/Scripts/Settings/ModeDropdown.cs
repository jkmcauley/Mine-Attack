using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.Settings
{
    /// <summary>
    /// Builds the options-scene mode list and keeps its lettering on the styled label.
    /// </summary>
    [ExecuteAlways]
    public class ModeDropdown : MonoBehaviour
    {
        public const string PrefKey = "ModeIndex";

        static readonly string[] Names = { "Normal Mode", "Hard Mode", "Pro Mode" };
        static readonly Color LightBlue = new Color(0.62f, 0.84f, 0.96f, 1f);
        static readonly Color HighlightWhite = Color.white;
        static readonly Color PressRed = new Color(0.86f, 0.18f, 0.16f, 1f);
        const float ItemHeight = 80f;
        const float ListPadding = 48f;

        [SerializeField] TMP_FontAsset _font;
        [SerializeField] LevelDifficulty[] _modes;

        TMP_Dropdown _dropdown;
        bool _settingUp;

        void OnEnable()
        {
            Setup();
        }

        void OnDisable()
        {
            if (_dropdown != null)
                _dropdown.onValueChanged.RemoveListener(OnModePicked);
        }

        void Setup()
        {
            if (_settingUp || !gameObject.scene.IsValid())
                return;

            _settingUp = true;
            _dropdown = GetComponentInChildren<TMP_Dropdown>(true);
            Style style = ReadStyle(_dropdown);
            if (_dropdown == null)
                _dropdown = CreateDropdown();

            Round(_dropdown);
            FitList(_dropdown);
            Paint(_dropdown);
            Apply(style, _dropdown.captionText);
            Apply(style, _dropdown.itemText);
            FillOptions(_dropdown);

            if (Application.isPlaying)
            {
                _dropdown.onValueChanged.RemoveListener(OnModePicked);
                _dropdown.onValueChanged.AddListener(OnModePicked);
                OnModePicked(_dropdown.value);
            }

            _settingUp = false;
        }

        TMP_Dropdown CreateDropdown()
        {
            TMP_DefaultControls.Resources resources = new TMP_DefaultControls.Resources
            {
                standard = LoadSprite("RoundedPanel"),
                background = LoadSprite("RoundedPanel"),
                inputField = LoadSprite("RoundedPanel"),
                knob = LoadSprite("RoundedPanel"),
                checkmark = LoadSprite("DropdownCheck"),
                dropdown = LoadSprite("DropdownArrow"),
                mask = LoadSprite("RoundedPanel")
            };

            GameObject root = TMP_DefaultControls.CreateDropdown(resources);
            root.name = "ModeDropdown";
            root.transform.SetParent(transform, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(43f, 40f);
            rect.sizeDelta = new Vector2(560f, 84f);

            Image background = root.GetComponent<Image>();
            background.color = LightBlue;

            TMP_Dropdown dropdown = root.GetComponent<TMP_Dropdown>();
            Image arrow = root.transform.Find("Arrow")?.GetComponent<Image>();
            if (arrow != null)
                arrow.color = new Color(0.98f, 0.86f, 0.42f, 1f);

            return dropdown;
        }

        void Round(TMP_Dropdown dropdown)
        {
            Sprite panel = LoadSprite("RoundedPanel");
            if (panel == null)
                return;

            RoundImage(dropdown.GetComponent<Image>(), panel);
            if (dropdown.template != null)
                RoundImage(dropdown.template.GetComponent<Image>(), panel);
        }

        static void FitList(TMP_Dropdown dropdown)
        {
            if (dropdown.template == null || dropdown.itemText == null)
                return;

            RectTransform template = dropdown.template;
            template.sizeDelta = new Vector2(0f, ItemHeight * Names.Length + ListPadding * 2f);

            RectTransform item = dropdown.itemText.transform.parent as RectTransform;
            RectTransform content = item.parent as RectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, ItemHeight + ListPadding * 2f);

            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            item.anchoredPosition = Vector2.zero;
            item.sizeDelta = new Vector2(0f, ItemHeight);

            RectTransform label = dropdown.itemText.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(12f, 0f);
            label.offsetMax = new Vector2(-12f, 0f);

            RectTransform viewport = content.parent as RectTransform;
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12f, 12f);
            viewport.offsetMax = new Vector2(-12f, -12f);

            Mask mask = viewport.GetComponent<Mask>();
            if (mask != null)
            {
                if (Application.isPlaying)
                    Destroy(mask);
                else
                    DestroyImmediate(mask);
            }

            Image viewportImage = viewport.GetComponent<Image>();
            if (viewportImage != null)
                viewportImage.enabled = false;
            if (viewport.GetComponent<RectMask2D>() == null)
                viewport.gameObject.AddComponent<RectMask2D>();
        }

        static void Paint(TMP_Dropdown dropdown)
        {
            Image background = dropdown.GetComponent<Image>();
            if (background != null)
                background.color = Color.white;

            if (dropdown.template != null)
            {
                Image templateImage = dropdown.template.GetComponent<Image>();
                if (templateImage != null)
                    templateImage.color = LightBlue;
            }

            ColorBlock colors = dropdown.colors;
            Color selected = colors.selectedColor;
            colors.normalColor = LightBlue;
            colors.highlightedColor = HighlightWhite;
            colors.pressedColor = PressRed;
            colors.selectedColor = selected;
            dropdown.colors = colors;

            if (dropdown.itemText == null)
                return;

            Toggle toggle = dropdown.itemText.GetComponentInParent<Toggle>(true);
            if (toggle == null)
                return;

            if (toggle.targetGraphic is Image itemBackground)
                itemBackground.color = Color.white;

            ColorBlock itemColors = toggle.colors;
            Color itemSelected = itemColors.selectedColor;
            itemColors.normalColor = LightBlue;
            itemColors.highlightedColor = HighlightWhite;
            itemColors.pressedColor = HighlightWhite;
            itemColors.selectedColor = itemSelected;
            toggle.colors = itemColors;
        }

        static void RoundImage(Image image, Sprite panel)
        {
            if (image == null)
                return;

            image.sprite = panel;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
        }

        void FillOptions(TMP_Dropdown dropdown)
        {
            int keep = PlayerPrefs.HasKey(PrefKey) ? PlayerPrefs.GetInt(PrefKey) : dropdown.value;
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(Names));
            dropdown.SetValueWithoutNotify(Mathf.Clamp(keep, 0, Names.Length - 1));
            dropdown.RefreshShownValue();
        }

        Style ReadStyle(TMP_Dropdown dropdown)
        {
            TMP_Text source = FindStyleLabel(dropdown);
            if (source != null && !IsUntouched(source))
            {
                return new Style
                {
                    font = source.font,
                    material = source.fontSharedMaterial,
                    color = source.color,
                    size = source.fontSize,
                    fontStyle = source.fontStyle,
                    custom = true
                };
            }

            return new Style
            {
                font = _font,
                color = new Color(0.98f, 0.86f, 0.42f, 1f),
                size = 40f,
                fontStyle = FontStyles.Normal,
                custom = false
            };
        }

        TMP_Text FindStyleLabel(TMP_Dropdown dropdown)
        {
            TMP_Text named = null;
            TMP_Text other = null;
            TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (dropdown != null && text.transform.IsChildOf(dropdown.transform))
                    continue;

                if (text.gameObject.name.IndexOf("Label", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    named = text;
                else
                    other = text;
            }

            if (named != null)
                return named;
            if (other != null)
                return other;
            return dropdown != null ? dropdown.captionText : null;
        }

        static bool IsUntouched(TMP_Text text)
        {
            return text.fontSize <= 14.01f && text.color.r < 0.25f && text.color.g < 0.25f && text.color.b < 0.25f;
        }

        static void Apply(Style style, TMP_Text text)
        {
            if (text == null)
                return;

            if (style.font != null)
                text.font = style.font;
            if (style.custom && style.material != null)
                text.fontSharedMaterial = style.material;

            text.color = style.color;
            text.fontSize = style.size;
            text.fontStyle = style.fontStyle;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.Midline;
        }

        void OnModePicked(int index)
        {
            index = Mathf.Clamp(index, 0, Names.Length - 1);
            PlayerPrefs.SetInt(PrefKey, index);
            if (_modes != null && index < _modes.Length && _modes[index] != null)
                LevelDifficulty.Use(_modes[index]);
        }

        static Sprite LoadSprite(string resourceName)
        {
            return Resources.Load<Sprite>(resourceName);
        }

        struct Style
        {
            public TMP_FontAsset font;
            public Material material;
            public Color color;
            public float size;
            public FontStyles fontStyle;
            public bool custom;
        }
    }
}
