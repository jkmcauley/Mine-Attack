using DamageNumbersPro;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Project.Architecture;
using Project.UI;

namespace Project.Managers
{
    public enum GameState
    {
        MainMenu,
        OptionsMenu,
        Playing,
        Paused,
        GameOver
    }

    public class GameManager : PersistentSingleton<GameManager>
    {
        public GameState CurrentState { get; private set; }
        public int Score { get; private set; }
        public const int MaxLives = 4;
        public int Lives { get; private set; } = 3;
        public bool WaitingForStart { get; private set; }

        public static bool WaitingToStart => Instance != null && Instance.WaitingForStart;

        DamageNumber _scorePopup;
        GameObject _startPrompt;
        bool _startArmed;

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
                return;

            GameEvents.OnPlayerScoreChanged += UpdateScore;
            GameEvents.OnPlayerDeath += OnPlayerDeath;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            if (Instance != null && Instance != this)
                return;

            GameEvents.OnPlayerScoreChanged -= UpdateScore;
            GameEvents.OnPlayerDeath -= OnPlayerDeath;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SafeAreaPad.ApplyScene();
            SilenceDuplicateMenuMusic();
            if (IsPlayfield(scene.name))
            {
                HoldForStart();
                if (UIManager.Instance != null)
                    UIManager.Instance.UpdateLives(Lives);
            }
        }

        private void OnPlayerDeath(int livesRemaining)
        {
            SetLives(livesRemaining);
            if (Lives <= 0)
                ChangeState(GameState.GameOver);
        }

        private void Start()
        {
            if (Instance != this)
                return;

            ChangeState(GameState.MainMenu);
            GameEvents.TriggerPlayerScoreChanged(Score);
            SafeAreaPad.ApplyScene();
            SilenceDuplicateMenuMusic();
            if (IsPlayfield(SceneManager.GetActiveScene().name))
                HoldForStart();
        }

        private void Update()
        {
            if (WaitingForStart)
            {
                if (!_startArmed && StartPressed())
                    _startArmed = true;
                return;
            }

            if (PausePressed())
            {
                if (CurrentState == GameState.Paused)
                    ResumeGame();
                else
                    PauseGame();
            }
        }

        private void LateUpdate()
        {
            if (!WaitingForStart || !_startArmed)
                return;

            WaitingForStart = false;
            _startArmed = false;
            if (_startPrompt != null)
                _startPrompt.SetActive(false);

            if (CurrentState != GameState.Playing)
                ChangeState(GameState.Playing);
            else
                Time.timeScale = 1f;
        }

        public void HoldForStart()
        {
            WaitingForStart = true;
            _startArmed = false;
            Time.timeScale = 0f;
            ShowStartPrompt();
        }

        public void SetScorePopup(DamageNumber popup)
        {
            if (popup != null)
                _scorePopup = popup;
        }

        public void UpdateScore(int currentScore)
        {
            Score = Mathf.Max(0, currentScore);
        }

        public void AddScore(int points, Vector3 worldPosition, string oreName)
        {
            if (points <= 0)
                return;

            GameEvents.TriggerPlayerScoreChanged(Score + points);
            if (_scorePopup == null)
                return;

            DamageNumber popup = _scorePopup.Spawn(worldPosition + Vector3.up * 0.45f, points);
            if (popup == null)
                return;

            popup.enableRightText = true;
            popup.rightText = OreLabel(oreName);
            popup.UpdateText();
        }

        static string OreLabel(string oreName)
        {
            if (string.IsNullOrEmpty(oreName))
                return "";

            if (oreName.Length == 1)
                return oreName.ToUpperInvariant();

            return char.ToUpperInvariant(oreName[0]) + oreName.Substring(1);
        }

        public static int PointsFor(string ore)
        {
            switch (ore)
            {
                case "diamond": return 200;
                case "gold": return 150;
                case "silver": return 100;
                case "copper": return 75;
                case "iron": return 50;
                case "coal": return 25;
                default: return 0;
            }
        }

        public void ChangeState(GameState newState)
        {
            CurrentState = newState;

            if (WaitingForStart || CurrentState == GameState.Paused)
                Time.timeScale = 0f;
            else
                Time.timeScale = 1f;
        }

        public void PauseGame()
        {
            if (WaitingForStart || CurrentState != GameState.Playing)
                return;

            ChangeState(GameState.Paused);
            if (UIManager.Instance != null)
                UIManager.Instance.ShowPauseMenu();
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused)
                return;

            ChangeState(GameState.Playing);
            if (UIManager.Instance != null)
                UIManager.Instance.HidePauseMenu();
        }

        public void QuitToMenu()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.HidePauseMenu();
            LoadScene("MainMenuScene");
        }

        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void GrantLife()
        {
            SetLives(Lives + 1);
        }

        public void PlayGame()
        {
            SetLives(3);
            GameEvents.TriggerPlayerScoreChanged(0);
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateLives(Lives);
            LoadScene("GameScene");
        }

        public void ContinueAfterDeath()
        {
            if (Lives > 0)
            {
                PlayerController player = Object.FindAnyObjectByType<PlayerController>();
                if (player != null)
                    player.Respawn();
                HoldForStart();
                return;
            }

            ChangeState(GameState.GameOver);
            LoadScene("MainMenuScene");
        }

        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            if (sceneName == "OptionsScene")
                ChangeState(GameState.OptionsMenu);
            else if (IsPlayfield(sceneName))
                ChangeState(GameState.Playing);
            else if (sceneName == "MainMenuScene")
                ChangeState(GameState.MainMenu);

            SceneManager.LoadScene(sceneName);
        }

        void SetLives(int value)
        {
            Lives = Mathf.Clamp(value, 0, MaxLives);
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateLives(Lives);
        }

        static bool IsPlayfield(string sceneName)
        {
            return sceneName == "GameScene" || sceneName == "CaveScene";
        }

        static bool StartPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return true;

            Touchscreen screen = Touchscreen.current;
            if (screen != null)
            {
                for (int i = 0; i < screen.touches.Count; i++)
                {
                    if (screen.touches[i].press.wasPressedThisFrame)
                        return true;
                }
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null)
                    continue;

                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                    || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                    || pad.startButton.wasPressedThisFrame
                    || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
                    return true;
            }

            return false;
        }

        static bool PausePressed()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad != null && pad.startButton.wasPressedThisFrame)
                    return true;
            }

            return false;
        }

        static void SilenceDuplicateMenuMusic()
        {
            if (AudioManager.Instance == null)
                return;

            AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource source = sources[i];
                if (source == null || source.gameObject.name != "MenuMusic")
                    continue;

                source.Stop();
                source.playOnAwake = false;
                source.enabled = false;
            }
        }

        void ShowStartPrompt()
        {
            if (_startPrompt == null)
                _startPrompt = BuildStartPrompt();

            _startPrompt.SetActive(true);
        }

        GameObject BuildStartPrompt()
        {
            GameObject root = new GameObject("StartPrompt");
            root.transform.SetParent(transform, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            TextMeshProUGUI label = PixelLabel.Add(root.transform, "Tap to start", 48f, Color.white);
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color(0f, 0f, 0f, 0.9f);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.35f);
            rect.anchorMax = new Vector2(0.5f, 0.35f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(700f, 90f);
            rect.anchoredPosition = Vector2.zero;
            return root;
        }
    }
}
