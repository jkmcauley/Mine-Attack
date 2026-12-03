using Project.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    public class PauseMenu : MonoBehaviour
    {
        const float PauseScale = 0.3f;
        static readonly Vector2 BarSize = new Vector2(72f, 196f) * PauseScale;
        static readonly float BarGap = BarSize.x * (20f / 41f);
        static readonly Vector2 PauseSize = new Vector2(BarSize.x * 2f + BarGap, BarSize.y);
        const float PauseFromRight = 80f;
        const float PauseFromTop = 28f;

        GameObject _button;
        GameObject _overlay;
        Sprite[] _frames;

        public static PauseMenu Create(Transform canvas, Sprite[] frames)
        {
            GameObject host = new GameObject("PauseMenu");
            host.transform.SetParent(canvas, false);
            RectTransform hostRect = host.AddComponent<RectTransform>();
            Stretch(hostRect);
            PauseMenu menu = host.AddComponent<PauseMenu>();
            menu._frames = frames;
            menu.Build();
            return menu;
        }

        public void Show()
        {
            if (_overlay != null)
                _overlay.SetActive(true);
            if (_button != null)
                _button.SetActive(false);
            if (_overlay != null)
                _overlay.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (_overlay != null)
                _overlay.SetActive(false);
        }

        void Update()
        {
            if (_button != null && (_overlay == null || !_overlay.activeSelf))
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                SafeAreaPad.Insets(canvas, out _, out float right, out _, out float top);
                RectTransform rect = _button.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(-PauseFromRight - right, -PauseFromTop - top);

                bool playing = GameManager.Instance != null
                    && !GameManager.WaitingToStart
                    && GameManager.Instance.CurrentState == GameState.Playing;
                if (_button.activeSelf != playing)
                    _button.SetActive(playing);
            }
        }

        void Build()
        {
            _button = MakePauseButton();
            _button.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.PauseGame();
            });

            _overlay = new GameObject("PauseOverlay");
            _overlay.transform.SetParent(transform, false);
            RectTransform overlayRect = _overlay.AddComponent<RectTransform>();
            Stretch(overlayRect);
            Image dim = _overlay.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.04f, 0.08f, 0.72f);
            dim.raycastTarget = true;
            Sprite panel = Resources.Load<Sprite>("RoundedPanel");
            if (panel != null)
                dim.sprite = panel;

            TextMeshProUGUI title = PixelLabel.Add(_overlay.transform, "Paused", 72f, new Color(0.96f, 0.86f, 0.42f));
            title.rectTransform.sizeDelta = new Vector2(700f, 100f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 160f);
            GameObject resume = MakeButton("ResumeButton", "Resume", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(360f, 90f), _overlay.transform);
            resume.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.ResumeGame();
            });
            GameObject menu = MakeButton("MenuButton", "Main Menu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(360f, 90f), _overlay.transform);
            menu.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.QuitToMenu();
            });
            _overlay.SetActive(false);
        }

        GameObject MakePauseButton()
        {
            GameObject go = new GameObject("PauseButton");
            go.transform.SetParent(transform, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-PauseFromRight, -PauseFromTop);
            rect.sizeDelta = PauseSize;

            Image hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            AddBar(go.transform, Frame(0), 0f);
            AddBar(go.transform, Frame(1), BarSize.x + BarGap);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            return go;
        }

        void AddBar(Transform parent, Sprite sprite, float x)
        {
            GameObject bar = new GameObject("Bar");
            bar.transform.SetParent(parent, false);
            RectTransform rect = bar.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = BarSize;

            Image image = bar.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        Sprite Frame(int index)
        {
            if (_frames == null || index < 0 || index >= _frames.Length)
                return null;
            return _frames[index];
        }

        GameObject MakeButton(string name, string caption, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.AddComponent<Image>();
            image.color = new Color(0.95f, 0.78f, 0.28f, 1f);
            Sprite sprite = Resources.Load<Sprite>("RoundedPanel");
            if (sprite != null)
                image.sprite = sprite;
            image.type = Image.Type.Sliced;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;

            TextMeshProUGUI label = PixelLabel.Add(go.transform, caption, 36f, new Color(0.15f, 0.1f, 0.05f));
            Stretch(label.rectTransform);
            return go;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
