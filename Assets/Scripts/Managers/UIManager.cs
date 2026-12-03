using UnityEngine;
using Project.Architecture;
using Project.UI;
using TMPro;
using UnityEngine.UI;

namespace Project.Managers
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        PauseMenu _pause;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Canvas canvas = GetComponent<Canvas>();
            SafeAreaPad.ApplyKnown(canvas);
            if (_sprites != null)
            {
                for (int i = 0; i < _sprites.Length; i++)
                {
                    if (_sprites[i] != null)
                        SafeAreaPad.Ensure(_sprites[i].rectTransform);
                }
            }

            _pause = PauseMenu.Create(transform, _pauseFrames);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        [Header("UI Panels")]
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _gameplayHUD;
        [SerializeField] private GameObject _pauseMenuPanel;
        [SerializeField] private TextMeshProUGUI _ScoreText;
        [SerializeField] private Image[] _sprites;
        [SerializeField] private Sprite[] _pauseFrames;
        [SerializeField, Range(0f, 1f)] private float _lostHeartAlpha = 0.25f;

        private void OnEnable()
        {
            GameEvents.OnPlayerScoreChanged += UpdateScore;
            GameEvents.OnPlayerDeath += UpdateLives;
            int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
            int lives = GameManager.Instance != null ? GameManager.Instance.Lives : 3;
            UpdateScore(score);
            UpdateLives(lives);
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerScoreChanged -= UpdateScore;
            GameEvents.OnPlayerDeath -= UpdateLives;
        }

        public void UpdateScore(int currentScore)
        {
            if (_ScoreText != null)
                _ScoreText.text = "Score: " + currentScore;
        }

        public void UpdateLives(int livesRemaining)
        {
            if (_sprites == null)
                return;

            for (int i = 0; i < _sprites.Length; i++)
            {
                Image sprite = _sprites[i];
                if (sprite == null)
                    continue;

                Color color = sprite.color;
                color.a = i < livesRemaining ? 1f : _lostHeartAlpha;
                sprite.color = color;
            }
        }

        public void ShowGameplayHUD()
        {
            HideAllPanels();
            if (_gameplayHUD != null) _gameplayHUD.SetActive(true);
        }

        public void ShowPauseMenu()
        {
            if (_pause != null)
                _pause.Show();
            else if (_pauseMenuPanel != null)
                _pauseMenuPanel.SetActive(true);
        }

        public void HidePauseMenu()
        {
            if (_pause != null)
                _pause.Hide();
            else if (_pauseMenuPanel != null)
                _pauseMenuPanel.SetActive(false);
        }

        public void ShowMainMenu()
        {
            HideAllPanels();
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(true);
        }

        private void HideAllPanels()
        {
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(false);
            if (_gameplayHUD != null) _gameplayHUD.SetActive(false);
            if (_pauseMenuPanel != null) _pauseMenuPanel.SetActive(false);
        }
    }
}
