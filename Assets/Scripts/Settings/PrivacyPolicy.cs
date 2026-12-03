using System;
using Project.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.Settings
{
    public static class PrivacyPolicy
    {
        public const string Title = "Mine Attack Privacy Policy";

        public const string Body =
            "Mine Attack stores high scores, the difficulty you picked, the mute setting, and your ad choice on this device. " +
            "The game does not create an account and does not ask for your name, location, camera, microphone, or contacts.\n\n" +
            "The shop can play a rewarded video ad. The door from the first cave to the second cave can play an interstitial ad. " +
            "Both ads are served by Unity LevelPlay and Unity Ads. Those services may receive an advertising identifier " +
            "and basic device data to deliver and measure the ads. On iOS, the game asks for permission before it uses that identifier. " +
            "If you choose Limit ads, or you decline the iOS permission, the game tells those services not to use your data for personalized advertising.\n\n" +
            "Mine Attack includes combat and ads. It is not directed at children under 13.";

        public static void ShowConsent(Action<bool> onChoice)
        {
            Build("Ads", "Mine Attack can show a rewarded ad in the shop and an ad between the two caves.", true, onChoice);
        }

        public static void Show()
        {
            Build("Privacy", Body, false, null);
        }

        static void Build(string heading, string message, bool choice, Action<bool> onChoice)
        {
            GameObject root = new GameObject("PrivacyCanvas");
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            GameObject panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            RectTransform panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(1100f, 760f);
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.1f, 0.08f, 0.16f, 0.96f);
            Sprite sprite = Resources.Load<Sprite>("RoundedPanel");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            TextMeshProUGUI headingLabel = PixelLabel.Add(panel.transform, heading, 54f, new Color(0.96f, 0.86f, 0.42f));
            headingLabel.rectTransform.sizeDelta = new Vector2(980f, 80f);
            headingLabel.rectTransform.anchoredPosition = new Vector2(0f, 300f);
            TextMeshProUGUI body = PixelLabel.Add(panel.transform, message, 30f, Color.white);
            RectTransform bodyRect = body.rectTransform;
            bodyRect.sizeDelta = new Vector2(980f, choice ? 360f : 460f);
            bodyRect.anchoredPosition = new Vector2(0f, choice ? 40f : -20f);

            if (choice)
            {
                AddChoice(panel.transform, "Allow ads", new Vector2(-180f, -280f), () =>
                {
                    UnityEngine.Object.Destroy(root);
                    onChoice?.Invoke(true);
                });
                AddChoice(panel.transform, "Limit ads", new Vector2(180f, -280f), () =>
                {
                    UnityEngine.Object.Destroy(root);
                    onChoice?.Invoke(false);
                });
            }
            else
            {
                AddChoice(panel.transform, "Close", new Vector2(0f, -300f), () => UnityEngine.Object.Destroy(root));
            }
        }

        static void AddChoice(Transform parent, string caption, Vector2 position, Action click)
        {
            GameObject go = new GameObject(caption);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320f, 84f);
            rect.anchoredPosition = position;
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.95f, 0.78f, 0.28f, 1f);
            Sprite sprite = Resources.Load<Sprite>("RoundedPanel");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => click());
            TextMeshProUGUI label = PixelLabel.Add(go.transform, caption, 32f, new Color(0.15f, 0.1f, 0.05f));
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
