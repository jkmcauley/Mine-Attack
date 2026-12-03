using Project.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project.Settings
{
    /// <summary>
    /// Shows one of the two stacked options icons. The speaker is the sound-on
    /// button. The other icon is the sound-off button.
    /// </summary>
    public class SoundButtons : MonoBehaviour
    {
        GameObject _on;
        GameObject _off;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<SoundButtons>() != null)
                return;

            GameObject gate = new GameObject(nameof(SoundButtons));
            DontDestroyOnLoad(gate);
            gate.AddComponent<SoundButtons>();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            AudioManager.SetSoundMuted(AudioManager.SoundMuted);
            Wire(SceneManager.GetActiveScene());
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Wire(scene);
        }

        void Wire(Scene scene)
        {
            if (scene.name != "OptionsScene")
                return;

            _on = null;
            _off = null;
            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || button.gameObject.scene != scene)
                    continue;

                string name = Normalized(button.gameObject.name);
                if (!name.Contains("sound"))
                    continue;

                if (IsOff(name))
                    _off = button.gameObject;
                else
                    _on = button.gameObject;
            }

            if (_on == null || _off == null)
            {
                Debug.LogWarning("Options sound buttons need one object named Sound and one named Sound Off.");
                return;
            }

            Bind(_on);
            Bind(_off);
            Separate();
            Show();
        }

        void Separate()
        {
            if (_off.transform.IsChildOf(_on.transform))
                _off.transform.SetParent(_on.transform.parent, true);
            else if (_on.transform.IsChildOf(_off.transform))
                _on.transform.SetParent(_off.transform.parent, true);
        }

        void Bind(GameObject buttonObject)
        {
            Button button = buttonObject.GetComponent<Button>();
            if (button == null)
                return;

            button.onClick.RemoveListener(Toggle);
            button.onClick.AddListener(Toggle);
        }

        void Toggle()
        {
            AudioManager.SetSoundMuted(!AudioManager.SoundMuted);
            Show();
        }

        void Show()
        {
            bool muted = AudioManager.SoundMuted;
            if (_on != null)
                _on.SetActive(!muted);
            if (_off != null)
                _off.SetActive(muted);
        }

        static bool IsOff(string name)
        {
            return name.Contains("off") || name.Contains("mute") || name.Contains("nosound");
        }

        static string Normalized(string name)
        {
            return string.IsNullOrEmpty(name) ? "" : name.Replace(" ", "").ToLowerInvariant();
        }
    }
}
