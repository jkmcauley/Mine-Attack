using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Project.Architecture;
using Project.Managers;

public class MossGiant : MonoBehaviour, IDamageable
{
    const int RecoverHealth = 20;
    const float SwingStart = 0.4f;
    const float SwingEnd = 0.7f;
    const float AttackLength = 1.07f;
    const float FinisherWindow = 4f;
    const float MoveSpeed = 1.3f;
    const float DetectRange = 8f;
    const float AttackRange = 2.5f;
    enum Mode { Sleep, Chase, Attack, Finisher, Dead }
    enum Scheme { Keyboard, Mouse, Gamepad, Touch }

    [SerializeField] private BoxCollider2D _swing;

    SpriteRenderer _sprite;
    Animator _anim;
    Rigidbody2D _body;
    BoxCollider2D _bodyCollider;
    InputAction _attack;
    InputAction _finisher;
    LayerMask _groundMask;
    Mode _mode;
    int _health;
    int _finisherStep;
    float _attackUntil;
    float _finisherUntil;
    bool _windowOpen;
    bool _acceptFinisher;
    bool _woken;
    bool _deathHeld;
    string _clip;
    GameObject _finishRoot;
    GameObject _finishButton;
    Text _prompt;
    Scheme _scheme = Scheme.Keyboard;
    static bool _uiFinisher;

    void Awake()
    {
        _sprite = GetComponent<SpriteRenderer>();
        _anim = GetComponent<Animator>();
        _body = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<BoxCollider2D>();
        if (_bodyCollider == null)
            _bodyCollider = gameObject.AddComponent<BoxCollider2D>();

        CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
        if (capsule != null)
        {
            capsule.enabled = false;
            Destroy(capsule);
        }
        _health = Project.Settings.LevelDifficulty.MossHealth();
        int ground = LayerMask.NameToLayer("Ground");
        _groundMask = ground >= 0 ? 1 << ground : Physics2D.DefaultRaycastLayers;

        if (_swing == null)
            _swing = GetComponentInChildren<MossSwing>(true)?.GetComponent<BoxCollider2D>();
        if (_swing != null)
            _swing.enabled = false;

        FitBody();

        InputActionMap player = InputSystem.actions.FindActionMap("Player", false);
        if (player != null)
        {
            _attack = player.FindAction("Attack", false);
            _finisher = player.FindAction("Finisher", false);
        }
    }

    void Start()
    {
        IgnorePlayerBody();
        Play("MossIdle");
        GameObject open = GameObject.Find("opendoor");
        if (open != null && open.GetComponent<CelebrationDoor>() == null)
            open.AddComponent<CelebrationDoor>();
    }

    void OnEnable()
    {
        _attack?.Enable();
        _finisher?.Enable();
    }

    void OnDisable()
    {
        _attack?.Disable();
        _finisher?.Disable();
        ShowFinishHelp(false);
    }

    void Update()
    {
        if (GameManager.WaitingToStart)
            return;

        NoteScheme();

        if (_mode == Mode.Dead)
        {
            HoldDeathFrame();
            return;
        }

        if (_mode == Mode.Finisher)
        {
            ReadFinisher();
            return;
        }

        if (_mode == Mode.Attack)
        {
            if (Time.time >= _attackUntil)
                _mode = SeesPlayer() ? Mode.Chase : Mode.Sleep;
            return;
        }

        if (!_woken)
        {
            if (!SeesPlayer())
            {
                Play("MossIdle");
                return;
            }

            _woken = true;
        }

        if (!SeesPlayer())
        {
            _mode = Mode.Sleep;
            Play("MossIdle");
            return;
        }

        FacePlayer();
        if (PlayerDistance() <= AttackRange)
            BeginAttack();
        else
        {
            _mode = Mode.Chase;
            Play("MossWalk");
        }
    }

    void FixedUpdate()
    {
        if (_body == null || GameManager.WaitingToStart)
        {
            if (_body != null)
                _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
            return;
        }

        if (_mode != Mode.Chase && _mode != Mode.Sleep)
        {
            _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
            return;
        }

        if (_mode == Mode.Sleep || !Grounded() || WallAhead())
        {
            _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
            return;
        }

        _body.linearVelocity = new Vector2(FacingSign() * MoveSpeed, _body.linearVelocity.y);
    }

    void LateUpdate()
    {
        if (_swing == null)
            return;

        PlaceSwing();
        bool attacking = _mode == Mode.Attack && _anim != null && _anim.GetCurrentAnimatorStateInfo(0).IsName("MossAttack");
        float time = 0f;
        if (attacking)
            time = _anim.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f;

        bool open = attacking && time >= SwingStart && time < SwingEnd;
        if (open && !_windowOpen)
        {
            _swing.GetComponent<MossSwing>()?.Arm();
            if (Project.Managers.AudioManager.Instance != null)
                Project.Managers.AudioManager.Instance.PlayWhoosh();
        }

        _windowOpen = open;
        _swing.enabled = open;
    }

    public void TakeDamage(int damageAmount)
    {
        if (_mode == Mode.Dead || _mode == Mode.Finisher || damageAmount <= 0)
            return;

        _health = Mathf.Max(0, _health - damageAmount);
        if (_health == 0)
            BeginFinisher();
    }

    public static void PressFinisher()
    {
        _uiFinisher = true;
    }

    void BeginAttack()
    {
        _mode = Mode.Attack;
        _attackUntil = Time.time + AttackLength;
        StopBody();
        Play("MossAttack");
    }

    void BeginFinisher()
    {
        _mode = Mode.Finisher;
        _finisherStep = 0;
        _finisherUntil = Time.time + FinisherWindow;
        _acceptFinisher = false;
        StopBody();
        if (_swing != null)
            _swing.enabled = false;
        Play("MossHit");
        ShowFinishHelp(true);
    }

    void ReadFinisher()
    {
        if (!_acceptFinisher)
        {
            _acceptFinisher = true;
            _uiFinisher = false;
            RefreshPrompt();
            return;
        }

        bool attack = _attack != null && _attack.WasPressedThisFrame();
        bool finisher = ConsumeFinisher();
        if (attack && finisher)
            attack = false;

        int expected = _finisherStep % 2;
        bool wantFinisher = expected == 1;
        if (wantFinisher && finisher)
            _finisherStep++;
        else if (!wantFinisher && attack)
            _finisherStep++;
        else if (attack || finisher)
        {
            Recover();
            return;
        }

        RefreshPrompt();

        if (_finisherStep >= 3)
        {
            BeginDeath();
            return;
        }

        if (Time.time >= _finisherUntil)
            Recover();
    }

    void BeginDeath()
    {
        _mode = Mode.Dead;
        ShowFinishHelp(false);
        StopBody();
        if (_swing != null)
            _swing.enabled = false;
        if (_body != null)
            _body.simulated = false;
        _deathHeld = false;
        Play("MossDeath");
        CelebrationDoor.Unlock();
    }

    void Recover()
    {
        _health = RecoverHealth;
        _mode = SeesPlayer() ? Mode.Chase : Mode.Sleep;
        ShowFinishHelp(false);
        Play("MossIdle");
    }

    void HoldDeathFrame()
    {
        if (_deathHeld || _anim == null)
            return;

        AnimatorStateInfo state = _anim.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("MossDeath") || state.normalizedTime < 0.94f)
            return;

        _anim.Play("MossDeath", 0, 0.97f);
        _anim.Update(0f);
        _anim.speed = 0f;
        _deathHeld = true;
    }

    bool ConsumeFinisher()
    {
        bool pressed = _uiFinisher || (_finisher != null && _finisher.WasPressedThisFrame());
        _uiFinisher = false;
        return pressed;
    }

    bool SeesPlayer()
    {
        PlayerController player = Player();
        if (player == null)
            return false;

        Vector2 from = Chest();
        Vector2 to = player.transform.position;
        Vector2 delta = to - from;
        if (Mathf.Abs(delta.x) > DetectRange || Mathf.Abs(delta.y) > 4f)
            return false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(from, delta.normalized, delta.magnitude, _groundMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;
            if (hit == null || hit.isTrigger || hit.transform.IsChildOf(transform))
                continue;
            return false;
        }

        return true;
    }

    float PlayerDistance()
    {
        PlayerController player = Player();
        if (player == null)
            return float.MaxValue;

        return Vector2.Distance(player.transform.position, Chest());
    }

    void FacePlayer()
    {
        PlayerController player = Player();
        if (player == null)
            return;

        float sign = player.transform.position.x >= transform.position.x ? 1f : -1f;
        Face(sign);
    }

    void Face(float sign)
    {
        if (_sprite != null)
            _sprite.flipX = sign < 0f;
    }

    float FacingSign()
    {
        return _sprite != null && _sprite.flipX ? -1f : 1f;
    }

    bool Grounded()
    {
        Bounds bounds = BodyBounds();
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.05f);
        return Physics2D.Raycast(origin, Vector2.down, 0.2f, _groundMask).collider != null;
    }

    bool WallAhead()
    {
        Bounds bounds = BodyBounds();
        float dir = FacingSign();
        Vector2 origin = new Vector2(bounds.center.x, bounds.center.y);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.right * dir, bounds.extents.x + 0.2f, _groundMask);
        return hit.collider != null;
    }

    void FitBody()
    {
        if (_bodyCollider == null)
            return;

        float sx = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
        float sy = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
        _bodyCollider.offset = new Vector2(0f, -0.34f / sy);
        _bodyCollider.size = new Vector2(3.6f / sx, 2.78f / sy);
    }

    Bounds BodyBounds()
    {
        if (_bodyCollider != null)
            return _bodyCollider.bounds;

        return new Bounds(transform.position, new Vector3(3.6f, 2.9f, 0f));
    }

    Vector2 Chest()
    {
        Bounds bounds = BodyBounds();
        return new Vector2(bounds.center.x, bounds.center.y);
    }

    void StopBody()
    {
        if (_body != null)
            _body.linearVelocity = new Vector2(0f, _body.linearVelocity.y);
    }

    void Play(string clip)
    {
        if (_anim == null || _clip == clip)
            return;

        _clip = clip;
        _anim.speed = 1f;
        _anim.Play(clip, 0, 0f);
    }

    void PlaceSwing()
    {
        float sign = FacingSign();
        _swing.transform.localPosition = new Vector3(sign * 0.34f, 0.02f, 0f);
    }

    void IgnorePlayerBody()
    {
        PlayerController player = Player();
        if (player == null || _bodyCollider == null)
            return;

        Collider2D[] theirs = player.GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < theirs.Length; i++)
        {
            if (theirs[i] != null && !theirs[i].isTrigger)
                Physics2D.IgnoreCollision(_bodyCollider, theirs[i], true);
        }
    }

    void NoteScheme()
    {
        if (Pressed(Touchscreen.current))
            _scheme = Scheme.Touch;
        else if (Pressed(Gamepad.current))
            _scheme = Scheme.Gamepad;
        else if (Pressed(Keyboard.current))
            _scheme = Scheme.Keyboard;
        else if (Pressed(Mouse.current))
            _scheme = Scheme.Mouse;
    }

    static bool Pressed(InputDevice device)
    {
        if (device == null || !device.added)
            return false;

        if (device is Touchscreen touch)
            return touch.primaryTouch.press.wasPressedThisFrame;
        if (device is Gamepad pad)
            return pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame;
        if (device is Keyboard keys)
            return keys.anyKey.wasPressedThisFrame;
        if (device is Mouse mouse)
            return mouse.leftButton.wasPressedThisFrame;

        return false;
    }

    void ShowFinishHelp(bool show)
    {
        if (!show)
        {
            if (_finishRoot != null)
                _finishRoot.SetActive(false);
            return;
        }

        if (_finishRoot == null)
            BuildFinishHelp();

        if (_finishRoot != null)
            _finishRoot.SetActive(true);

        RefreshPrompt();
    }

    void RefreshPrompt()
    {
        if (_prompt == null)
            return;

        bool touch = _scheme == Scheme.Touch;
        if (_finishButton != null)
            _finishButton.SetActive(touch);

        string attack = touch ? "Tap" : ControlName(_attack, _scheme);
        string finisher = touch ? "Finish" : ControlName(_finisher, _scheme);
        if (string.IsNullOrEmpty(finisher) || finisher == "?")
            finisher = "Command";

        string[] steps = { attack, finisher, attack };
        int step = Mathf.Clamp(_finisherStep, 0, 2);
        _prompt.text = "Press " + steps[step] + "\n" + steps[0] + "    " + steps[1] + "    " + steps[2];
    }

    string ControlName(InputAction action, Scheme scheme)
    {
        string prefix = scheme == Scheme.Gamepad ? "<Gamepad>"
            : scheme == Scheme.Mouse ? "<Mouse>"
            : "<Keyboard>";
        string name = BindingName(action, prefix);
        if (string.IsNullOrEmpty(name) && scheme == Scheme.Mouse)
            name = BindingName(action, "<Keyboard>");
        if (string.IsNullOrEmpty(name))
            return "?";
        if (name.IndexOf("Command", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return "Command";
        return name;
    }

    static string BindingName(InputAction action, string prefix)
    {
        if (action == null)
            return "";

        for (int i = 0; i < action.bindings.Count; i++)
        {
            string path = action.bindings[i].effectivePath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix))
                continue;

            return action.GetBindingDisplayString(i);
        }

        return "";
    }

    void BuildFinishHelp()
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }

        _finishRoot = new GameObject("FinisherCanvas");
        Canvas canvas = _finishRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = _finishRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;
        _finishRoot.AddComponent<GraphicRaycaster>();

        GameObject promptObject = new GameObject("Prompt");
        promptObject.transform.SetParent(_finishRoot.transform, false);
        _prompt = promptObject.AddComponent<Text>();
        _prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _prompt.alignment = TextAnchor.MiddleCenter;
        _prompt.color = Color.white;
        _prompt.fontSize = 36;
        _prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform promptRect = promptObject.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.5f, 1f);
        promptRect.anchorMax = new Vector2(0.5f, 1f);
        promptRect.pivot = new Vector2(0.5f, 1f);
        promptRect.anchoredPosition = new Vector2(0f, -36f);
        promptRect.sizeDelta = new Vector2(900f, 120f);

        _finishButton = new GameObject("Finish");
        _finishButton.transform.SetParent(_finishRoot.transform, false);
        Image image = _finishButton.AddComponent<Image>();
        image.sprite = Resources.Load<Sprite>("F_Button");
        image.color = Color.white;
        image.preserveAspect = true;
        Button button = _finishButton.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(PressFinisher);

        RectTransform rect = _finishButton.GetComponent<RectTransform>();
        PlaceFinishButton(rect);
    }

    static void PlaceFinishButton(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 200f);

        RectTransform attack = GameObject.Find("AttackButton")?.GetComponent<RectTransform>();
        if (attack == null)
        {
            rect.anchoredPosition = new Vector2(562f, -27f);
            return;
        }

        rect.sizeDelta = attack.sizeDelta;

        float lift = attack.sizeDelta.y * 0.5f + rect.sizeDelta.y * 0.5f + 16f;
        rect.anchoredPosition = attack.anchoredPosition + new Vector2(0f, lift);
    }

    static PlayerController Player()
    {
        return Object.FindAnyObjectByType<PlayerController>();
    }
}
