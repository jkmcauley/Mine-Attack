using Project.Architecture;
using Project.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Shop : MonoBehaviour
{
    const int Sword = 0;
    const int Mining = 1;
    const int Health = 2;
    const int Points = 3;
    const int Life = 4;

    [SerializeField] private GameObject _panel;
    [SerializeField] private int _swordPrice = 500;
    [SerializeField] private int _miningBoostPrice = 400;
    [SerializeField] private int _healthBoostPrice = 100;
    [SerializeField] private int _addPointsPrice = 500;
    [SerializeField] private int _lifePrice;

    PlayerController _player;
    TextMeshProUGUI _pointsText;
    TextMeshProUGUI _messageText;
    int _selectedItem = -1;
    bool _open;
    bool _dismissed;
    bool _pointsPurchased;
    bool _lifePurchased;
    float _messageUntil;

    readonly struct Offer
    {
        public readonly string Name;
        public readonly int Price;
        public readonly bool Valid;

        public Offer(string name, int price)
        {
            Name = name;
            Price = price;
            Valid = true;
        }
    }

    void Awake()
    {
        if (_panel == null)
        {
            GameObject found = GameObject.Find("Shop Panel");
            if (found != null)
                _panel = found;
        }

        FindPointsText();
        FollowKeeper();
    }

    void OnEnable()
    {
        AdsManager.PointsRewarded += OnRewardedPoints;
        GameEvents.OnPlayerScoreChanged += ShowPoints;
        ShowPoints(CurrentScore());
    }

    void OnDisable()
    {
        AdsManager.PointsRewarded -= OnRewardedPoints;
        GameEvents.OnPlayerScoreChanged -= ShowPoints;
    }

    void Start()
    {
        WriteButtonTitles();
        WireExit();
    }

    void OnValidate()
    {
        WriteButtonTitles();
    }

    void Update()
    {
        if (_messageText != null && _messageText.gameObject.activeSelf && Time.unscaledTime >= _messageUntil)
            _messageText.gameObject.SetActive(false);
    }

    public void SelectItem(int item)
    {
        Offer offer = GetOffer(item);
        if (!offer.Valid)
        {
            _selectedItem = -1;
            return;
        }

        _selectedItem = item;
        ShowMessage("Selected " + offer.Name + ". Press Buy.");
    }

    public void BuyItem()
    {
        if (_player == null || GameManager.Instance == null)
            return;

        Offer offer = GetOffer(_selectedItem);
        if (!offer.Valid)
        {
            ShowMessage("Select an item first.");
            return;
        }

        if (AlreadyOwned(_selectedItem))
        {
            ShowMessage("Already purchased.");
            return;
        }

        if (_selectedItem == Points)
        {
            AdsManager ads = FindFirstObjectByType<AdsManager>();
            if (ads == null || !ads.ShowRewardedAd())
            {
                ShowMessage("Ad not ready.");
                return;
            }

            ShowMessage("Watch the ad for " + AdsManager.RewardPoints + " points.");
            return;
        }

        if (GameManager.Instance.Score < offer.Price)
        {
            ShowMessage("Not enough to purchase.");
            return;
        }

        GameEvents.TriggerPlayerScoreChanged(GameManager.Instance.Score - offer.Price);
        Grant(_selectedItem);
    }

    public void CloseShop()
    {
        HideShop(true);
    }

    void OnRewardedPoints()
    {
        _pointsPurchased = true;
        ShowMessage("Added " + AdsManager.RewardPoints + " points.");
    }

    Offer GetOffer(int item)
    {
        switch (item)
        {
            case Sword: return new Offer("Sword of Fire", _swordPrice);
            case Mining: return new Offer("Mining Boost", _miningBoostPrice);
            case Health: return new Offer("Health Boost", _healthBoostPrice);
            case Points: return new Offer("500 points", _addPointsPrice);
            case Life: return _lifePrice > 0 ? new Offer("Extra Life", _lifePrice) : default;
            default: return default;
        }
    }

    static int ItemMatching(string name)
    {
        if (name.Contains("Sword")) return Sword;
        if (name.Contains("Mining")) return Mining;
        if (name.Contains("Life")) return Life;
        if (name.Contains("Health")) return Health;
        if (name.Contains("Points")) return Points;
        return -1;
    }

    string ButtonTitle(int item)
    {
        Offer offer = GetOffer(item);
        if (!offer.Valid)
            return null;
        if (item == Points)
            return "Add " + offer.Price;
        return offer.Name + " " + offer.Price;
    }

    bool AlreadyOwned(int item)
    {
        switch (item)
        {
            case Sword: return _player.HasSword;
            case Mining: return _player.HasMiningBoost;
            case Health: return _player.HasHealthBoost;
            case Points: return _pointsPurchased;
            case Life: return _lifePurchased || LivesFull();
            default: return false;
        }
    }

    void Grant(int item)
    {
        switch (item)
        {
            case Sword:
                _player.HasSword = true;
                ShowMessage("Bought Sword of Fire.");
                break;
            case Mining:
                _player.HasMiningBoost = true;
                ShowMessage("Bought Mining Boost.");
                break;
            case Health:
                _player.HasHealthBoost = true;
                PlayerHealth health = _player.GetComponent<PlayerHealth>();
                if (health != null)
                    health.ApplyShopBoost();
                ShowMessage("Bought Health Boost.");
                break;
            case Life:
                _lifePurchased = true;
                if (GameManager.Instance != null)
                    GameManager.Instance.GrantLife();
                ShowMessage("Bought an extra life.");
                break;
        }
    }

    static bool LivesFull()
    {
        return GameManager.Instance != null && GameManager.Instance.Lives >= GameManager.MaxLives;
    }

    void WriteButtonTitles()
    {
        if (_panel == null)
            return;

        Button[] buttons = _panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            int item = ItemMatching(buttons[i].gameObject.name.Replace(" ", ""));
            if (item < 0)
                continue;

            TextMeshProUGUI label = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = ButtonTitle(item);
        }
    }

    void WireExit()
    {
        if (_panel == null)
            return;

        Button[] buttons = _panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name.IndexOf("exit", System.StringComparison.OrdinalIgnoreCase) >= 0)
                buttons[i].onClick.AddListener(CloseShop);
        }
    }

    void ShowMessage(string message)
    {
        EnsureMessage();
        if (_messageText == null)
            return;

        _messageText.text = message;
        _messageText.gameObject.SetActive(true);
        _messageText.transform.SetAsLastSibling();
        _messageUntil = Time.unscaledTime + 2.5f;
    }

    void EnsureMessage()
    {
        if (_messageText != null || _panel == null)
            return;

        Canvas canvas = _panel.GetComponentInParent<Canvas>();
        if (canvas == null)
            return;
        if (canvas.rootCanvas != null)
            canvas = canvas.rootCanvas;

        GameObject root = new GameObject("ShopMessage", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -40f);
        rect.sizeDelta = new Vector2(820f, 90f);

        Image background = root.AddComponent<Image>();
        background.sprite = WhiteSprite();
        background.color = new Color(0.05f, 0.03f, 0.02f, 0.92f);
        background.raycastTarget = false;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(root.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(20f, 8f);
        labelRect.offsetMax = new Vector2(-20f, -8f);

        _messageText = labelObject.AddComponent<TextMeshProUGUI>();
        _messageText.fontSize = 36f;
        _messageText.alignment = TextAlignmentOptions.Center;
        _messageText.color = Color.white;
        _messageText.raycastTarget = false;

        TextMeshProUGUI sample = _panel.GetComponentInChildren<TextMeshProUGUI>(true);
        if (sample != null)
            _messageText.font = sample.font;

        root.SetActive(false);
    }

    static Sprite WhiteSprite()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (_open || _dismissed || !IsPlayer(other))
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.IsGrounded())
            return;

        _player = player;
        _open = true;
        _selectedItem = -1;
        if (_panel != null)
            _panel.SetActive(true);
        if (_messageText != null)
            _messageText.gameObject.SetActive(false);
        _player.SetShopOpen(true);
        SetShopTime(true);
        ShowPoints(CurrentScore());
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        _dismissed = false;
        if (_open)
            HideShop(false);
    }

    void HideShop(bool dismissed)
    {
        _open = false;
        _dismissed = dismissed;
        _selectedItem = -1;
        if (_panel != null)
            _panel.SetActive(false);
        if (_messageText != null)
            _messageText.gameObject.SetActive(false);
        if (_player != null)
            _player.SetShopOpen(false);
        SetShopTime(false);
    }

    void SetShopTime(bool open)
    {
        if (open)
        {
            Time.timeScale = 0f;
            return;
        }

        bool held = GameManager.Instance != null &&
            (GameManager.WaitingToStart || GameManager.Instance.CurrentState == GameState.Paused);
        Time.timeScale = held ? 0f : 1f;
    }

    static bool IsPlayer(Collider2D other)
    {
        return other != null && other.GetComponentInParent<PlayerController>() != null;
    }

    static int CurrentScore()
    {
        return GameManager.Instance != null ? GameManager.Instance.Score : 0;
    }

    void ShowPoints(int score)
    {
        if (_pointsText == null)
            FindPointsText();
        if (_pointsText != null)
            _pointsText.text = "Points: " + score;
    }

    void FindPointsText()
    {
        if (_pointsText != null || _panel == null)
            return;

        TextMeshProUGUI[] texts = _panel.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI text = texts[i];
            if (text == null || text.GetComponentInParent<Button>(true) != null)
                continue;

            if (text.text.Replace(" ", "").ToLowerInvariant().StartsWith("points"))
            {
                _pointsText = text;
                return;
            }
        }
    }

    void FollowKeeper()
    {
        GameObject keeper = GameObject.Find("Shop_Keeper");
        if (keeper == null)
            return;

        Vector3 place = keeper.transform.position;
        place.z = 0f;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(place, Quaternion.identity);
        transform.localScale = Vector3.one;

        SpriteRenderer sprite = keeper.GetComponent<SpriteRenderer>();
        float feet = sprite != null ? sprite.bounds.min.y : place.y - 2f;
        const float height = 2.2f;

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null)
            box = gameObject.AddComponent<BoxCollider2D>();

        box.isTrigger = true;
        box.size = new Vector2(4.5f, height);
        box.offset = new Vector2(0f, feet + height * 0.5f - place.y);
    }
}
