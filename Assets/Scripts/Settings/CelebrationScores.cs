using Project.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project.Settings
{
    /// <summary>
    /// Fills the celebration score lines and keeps one high score for each difficulty.
    /// </summary>
    public static class CelebrationScores
    {
        const string SceneName = "CelebrationScene";
        const string ScorePrefix = "HighScore.";

        static TMP_Text _current;
        static TMP_Text _normal;
        static TMP_Text _hard;
        static TMP_Text _pro;
        static int _runScore;
        static bool _runReady;
        static bool _refreshQueued;

        public static DifficultyMode CurrentMode
        {
            get
            {
                int index = PlayerPrefs.GetInt(ModeDropdown.PrefKey, (int)DifficultyMode.Normal);
                if (index < (int)DifficultyMode.Normal || index > (int)DifficultyMode.Pro)
                    return DifficultyMode.Normal;
                return (DifficultyMode)index;
            }
        }

        public static int HighScore(DifficultyMode mode)
        {
            return PlayerPrefs.GetInt(ScorePrefix + mode, 0);
        }

        public static void Commit(int score)
        {
            _runScore = Mathf.Max(0, score);
            _runReady = true;
            DifficultyMode played = CurrentMode;
            if (_runScore > HighScore(played))
            {
                PlayerPrefs.SetInt(ScorePrefix + played, _runScore);
                PlayerPrefs.Save();
            }
        }

        public static void ResetHighScores()
        {
            PlayerPrefs.SetInt(ScorePrefix + DifficultyMode.Normal, 0);
            PlayerPrefs.SetInt(ScorePrefix + DifficultyMode.Hard, 0);
            PlayerPrefs.SetInt(ScorePrefix + DifficultyMode.Pro, 0);
            PlayerPrefs.Save();
            Write();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Show(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Show(scene);
        }

        static void Show(Scene scene)
        {
            if (scene.name != SceneName)
            {
                _refreshQueued = false;
                return;
            }

            if (!_runReady && GameManager.Instance != null)
                Commit(GameManager.Instance.Score);

            _current = null;
            _normal = null;
            _hard = null;
            _pro = null;

            TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (text == null || text.gameObject.scene != scene)
                    continue;

                string name = text.gameObject.name.Replace(" ", "").ToLowerInvariant();
                if (name.Contains("normal") && name.Contains("highscore"))
                    _normal = text;
                else if (name.Contains("hard") && name.Contains("highscore"))
                    _hard = text;
                else if (name.Contains("pro") && name.Contains("highscore"))
                    _pro = text;
                else if (name.Contains("score") && !name.Contains("high"))
                    _current = text;
            }

            Write();
            EnsureReset(scene);
            if (_refreshQueued)
                return;

            _refreshQueued = true;
            new GameObject(nameof(CelebrationScoreRefresh)).AddComponent<CelebrationScoreRefresh>();
        }

        internal static void ShowAgain()
        {
            Show(SceneManager.GetActiveScene());
        }

        static void Write()
        {
            if (_current != null)
                _current.text = ReplaceNumber(_current.text, _runReady ? _runScore : 0);

            if (_normal != null)
                _normal.text = ReplaceNumber(_normal.text, HighScore(DifficultyMode.Normal));
            if (_hard != null)
                _hard.text = ReplaceNumber(_hard.text, HighScore(DifficultyMode.Hard));
            if (_pro != null)
                _pro.text = ReplaceNumber(_pro.text, HighScore(DifficultyMode.Pro));
        }

        static void EnsureReset(Scene scene)
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || button.gameObject.scene != scene)
                    continue;
                if (!button.gameObject.name.Replace(" ", "").ToLowerInvariant().Contains("reset"))
                    continue;

                button.onClick.RemoveListener(ResetHighScores);
                button.onClick.AddListener(ResetHighScores);
                return;
            }

            if (_normal == null)
                return;

            RectTransform parent = _normal.rectTransform.parent as RectTransform;
            if (parent == null)
                return;

            GameObject buttonObject = new GameObject("Reset", typeof(RectTransform));
            buttonObject.layer = _normal.gameObject.layer;
            buttonObject.transform.SetParent(parent, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(220f, 80f);
            Vector2 at = _normal.rectTransform.anchoredPosition;
            at.x += 520f;
            if (_hard != null)
                at.y = _hard.rectTransform.anchoredPosition.y;
            rect.anchoredPosition = at;

            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.68f, 0.93f, 0.93f, 1f);
            image.sprite = WhiteSprite();

            Button created = buttonObject.AddComponent<Button>();
            created.targetGraphic = image;
            created.onClick.AddListener(ResetHighScores);

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = "Reset";
            label.font = _normal.font;
            label.fontSharedMaterial = _normal.fontSharedMaterial;
            label.fontSize = 48f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
        }

        static string ReplaceNumber(string current, int score)
        {
            if (string.IsNullOrEmpty(current))
                return score.ToString();

            int i = current.Length - 1;
            while (i >= 0 && char.IsWhiteSpace(current[i]))
                i--;

            int digits = i;
            while (digits >= 0 && char.IsDigit(current[digits]))
                digits--;

            if (digits == i)
                return current + " " + score;

            return current.Substring(0, digits + 1) + score;
        }

        static Sprite WhiteSprite()
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        }
    }

    sealed class CelebrationScoreRefresh : MonoBehaviour
    {
        void Start()
        {
            CelebrationScores.ShowAgain();
            Destroy(gameObject);
        }
    }
}
