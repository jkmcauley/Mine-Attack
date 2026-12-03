using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Project.Managers;
using Project.Settings;
using Project.UI;
using TMPro;

public class CelebrationDoor : MonoBehaviour
{
    const string Celebration = "CelebrationScene";
    const string NextCave = "CaveScene";
    const string LockedHint = "Door Locked, Kill Moss Giant to open";

    static bool _open;
    static CelebrationDoor _door;
    bool _used;
    int _inside;
    GameObject _hintRoot;

    void Awake()
    {
        _open = false;
        _door = this;
    }

    void OnDestroy()
    {
        if (_door == this)
            _door = null;
        if (_hintRoot != null)
            Destroy(_hintRoot);
    }

    public static void Unlock()
    {
        _open = true;
        GameObject closed = GameObject.Find("closeddoor");
        if (closed != null)
            closed.SetActive(false);
        if (_door != null)
            _door.HideHint();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        _inside++;
        Enter();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        Enter();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        _inside = Mathf.Max(0, _inside - 1);
        if (_inside == 0)
            HideHint();
    }

    void Enter()
    {
        if (_used)
            return;

        if (!_open)
        {
            ShowHint();
            return;
        }

        HideHint();
        string next = SceneManager.GetActiveScene().name == "GameScene" ? NextCave : Celebration;
        if (!Application.CanStreamedLevelBeLoaded(next))
            return;

        _used = true;
        if (next == Celebration)
        {
            int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
            CelebrationScores.Commit(score);
        }

        if (next == NextCave)
        {
            AdsManager ads = FindFirstObjectByType<AdsManager>();
            if (ads != null && ads.ShowInterstitialThen(() => GoTo(next)))
                return;
        }

        GoTo(next);
    }

    static void GoTo(string sceneName)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    void ShowHint()
    {
        if (_hintRoot == null)
            BuildHint();
        if (_hintRoot != null)
            _hintRoot.SetActive(true);
    }

    void HideHint()
    {
        if (_hintRoot != null)
            _hintRoot.SetActive(false);
    }

    void BuildHint()
    {
        _hintRoot = new GameObject("DoorLockedHint");
        Canvas canvas = _hintRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = _hintRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;

        TextMeshProUGUI label = PixelLabel.Add(_hintRoot.transform, LockedHint, 42f, Color.white);
        label.outlineWidth = 0.18f;
        label.outlineColor = new Color(0f, 0f, 0f, 0.9f);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 160f);
        rect.sizeDelta = new Vector2(1400f, 120f);
    }

    static bool IsPlayer(Collider2D other)
    {
        return other != null && other.GetComponentInParent<PlayerController>() != null;
    }
}
