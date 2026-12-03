using DamageNumbersPro;
using UnityEngine;
using Project.Managers;
using Project.Settings;

namespace Project.Core
{
    /// <summary>
    /// Ensures the essential scene architecture is organized and present.
    /// This script demonstrates professional naming and namespace usage.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Ensures this runs before other game scripts
    public class LevelBootstrapper : MonoBehaviour
    {
        [Header("Scene Requirements")]
        [SerializeField] private GameObject _uiSystemPrefab;
        [SerializeField] private GameObject _gameManagerPrefab;
        [SerializeField] private DamageNumber _scorePopup;
        [SerializeField] private LevelDifficulty _level;
        [SerializeField] private LevelDifficulty[] _modes;

        private void Awake()
        {
            LevelDifficulty chosen = _level;
            if (_modes != null && _modes.Length > 0 && PlayerPrefs.HasKey(ModeDropdown.PrefKey))
            {
                int index = Mathf.Clamp(PlayerPrefs.GetInt(ModeDropdown.PrefKey), 0, _modes.Length - 1);
                if (_modes[index] != null)
                    chosen = _modes[index];
            }

            LevelDifficulty.Use(chosen);
            OrganizeHierarchy();
            InitializeSystems();
        }

        private void OrganizeHierarchy()
        {
            // Professional workflow: Finding or creating "Logical Folders"
            if (GameObject.Find("--- SYSTEMS ---") == null)
            {
                new GameObject("--- SYSTEMS ---");
            }

            GameObject environment = GameObject.Find("--- ENVIRONMENT ---");
            if (environment == null)
                environment = new GameObject("--- ENVIRONMENT ---");

            foreach (var grid in FindObjectsByType<Grid>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (grid.transform.parent != environment.transform)
                    grid.transform.SetParent(environment.transform, true);
            }
        }

        private void InitializeSystems()
        {
            // Check if vital managers exist; if not, spawn them.
            // This prevents "NullReferenceExceptions" when testing individual scenes.
            if (FindAnyObjectByType<GameManager>() == null)
            {
                GameObject systemsFolder = GameObject.Find("--- SYSTEMS ---");
                GameObject gm = _gameManagerPrefab != null
                    ? Instantiate(_gameManagerPrefab)
                    : new GameObject();
                if (gm.GetComponent<GameManager>() == null)
                    gm.AddComponent<GameManager>();
                gm.name = "P_GameManager"; // Enforcing naming prefix
                if (systemsFolder != null)
                    gm.transform.SetParent(systemsFolder.transform);
            }

            if (GameManager.Instance != null)
                GameManager.Instance.SetScorePopup(_scorePopup);
        }
    }
}
