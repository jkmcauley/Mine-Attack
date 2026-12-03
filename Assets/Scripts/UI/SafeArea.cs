using UnityEngine;

namespace Project.UI
{
    /// <summary>
    /// Pushes edge-anchored HUD widgets inside Screen.safeArea.
    /// </summary>
    public class SafeAreaPad : MonoBehaviour
    {
        Vector2 _base;
        Rect _last;
        float _scale = -1f;
        bool _ready;

        public static void Ensure(RectTransform rect)
        {
            if (rect == null || rect.GetComponent<SafeAreaPad>() != null)
                return;

            SafeAreaPad pad = rect.gameObject.AddComponent<SafeAreaPad>();
            pad._base = rect.anchoredPosition;
            pad._ready = true;
            pad.Apply();
        }

        public static void ApplyScene()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
                ApplyKnown(canvases[i]);
        }

        public static void ApplyKnown(Canvas canvas)
        {
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                return;

            string[] names =
            {
                "JoyStick", "AttackButton", "JumpButton", "ScoreText.Text",
                "StartButton", "MenuButton", "QuitButton"
            };

            for (int i = 0; i < names.Length; i++)
            {
                Transform found = FindDeep(canvas.transform, names[i]);
                if (found is RectTransform rect)
                    Ensure(rect);
            }
        }

        public static void Insets(Canvas canvas, out float left, out float right, out float bottom, out float top)
        {
            Rect safe = Screen.safeArea;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            if (scale < 0.01f)
                scale = 1f;

            left = safe.xMin / scale;
            bottom = safe.yMin / scale;
            right = Mathf.Max(0f, Screen.width - safe.xMax) / scale;
            top = Mathf.Max(0f, Screen.height - safe.yMax) / scale;
        }

        void Awake()
        {
            if (_ready)
                return;

            RectTransform rect = transform as RectTransform;
            if (rect != null)
                _base = rect.anchoredPosition;
            _ready = true;
        }

        void OnEnable()
        {
            Apply();
        }

        void Update()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            if (_last != Screen.safeArea || !Mathf.Approximately(_scale, scale))
                Apply();
        }

        void Apply()
        {
            _last = Screen.safeArea;
            Canvas canvas = GetComponentInParent<Canvas>();
            _scale = canvas != null ? canvas.scaleFactor : 1f;
            RectTransform rect = transform as RectTransform;
            if (rect == null)
                return;

            Insets(canvas, out float left, out float right, out float bottom, out float top);

            float dx = 0f;
            float dy = 0f;
            if (rect.anchorMax.x <= 0.05f || _base.x < -80f)
                dx = left;
            else if (rect.anchorMin.x >= 0.95f || _base.x > 80f)
                dx = -right;
            if (rect.anchorMax.y <= 0.05f || _base.y < -80f)
                dy = bottom;
            else if (rect.anchorMin.y >= 0.95f || _base.y > 80f)
                dy = -top;

            rect.anchoredPosition = _base + new Vector2(dx, dy);
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
