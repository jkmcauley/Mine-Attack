using Project.Settings;
using Project.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project.Managers
{
    /// <summary>
    /// Scene buttons call this. It forwards to the GameManager that survives the load.
    /// </summary>
    public class MenuNavigation : MonoBehaviour
    {
        void Start()
        {
            SafeAreaPad.ApplyScene();
            WireQuit();
            if (gameObject.scene.name == "MainMenuScene" || gameObject.scene.name == "OptionsScene")
                BuildPrivacyButton();
        }

        public void PlayGame()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.PlayGame();
        }

        public void OpenOptions()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.LoadScene("OptionsScene");
        }

        public void BackToMenu()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.LoadScene("MainMenuScene");
        }

        public void Quit()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.QuitApplication();
            else
                Application.Quit();
        }

        public void OpenPrivacy()
        {
            PrivacyPolicy.Show();
        }

        void WireQuit()
        {
            GameObject quit = GameObject.Find("QuitButton");
            if (quit == null)
                return;

            Button button = quit.GetComponent<Button>();
            if (button == null)
                return;

            button.onClick.AddListener(Quit);
        }

        void BuildPrivacyButton()
        {
            if (transform.Find("PrivacyButton") != null)
                return;

            GameObject go = new GameObject("PrivacyButton");
            go.transform.SetParent(transform, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 36f);
            rect.sizeDelta = new Vector2(280f, 64f);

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
            button.onClick.AddListener(OpenPrivacy);

            TextMeshProUGUI label = PixelLabel.Add(go.transform, "Privacy", 28f, new Color(0.15f, 0.1f, 0.05f));
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            SafeAreaPad.Ensure(rect);
            go.transform.SetAsLastSibling();
        }
    }
}
