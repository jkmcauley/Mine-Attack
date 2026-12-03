using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class ProfessionalPlayerController : PlayerController
{
    private Transform _visual;
    private Vector3 _spriteHome;
    private InputAction _move;
    private InputAction _jump;
    private InputAction _mine;
    private InputAction _mineHigh;
    private InputAction _attack;
    private InputAction _sprint;
    private InputAction _dash;
    private float _facingLockedUntil;

    protected override void Awake()
    {
        var player = InputSystem.actions.FindActionMap("Player", true);
        _move = player.FindAction("Move", true);
        _jump = player.FindAction("Jump", true);
        _mine = player.FindAction("Mine", true);
        _mineHigh = player.FindAction("MineHigh", true);
        _attack = player.FindAction("Attack", true);
        _sprint = player.FindAction("Sprint", true);
        _dash = player.FindAction("Dash", true);

        base.Awake();
        _visual = Anim != null ? Anim.transform : null;
        if (_visual != null)
            _spriteHome = _visual.localPosition;
    }

    private void OnEnable()
    {
        _move.Enable();
        _jump.Enable();
        _mine.Enable();
        _mineHigh.Enable();
        _attack.Enable();
        _sprint.Enable();
        _dash.Enable();
    }

    private void OnDisable()
    {
        _move.Disable();
        _jump.Disable();
        _mine.Disable();
        _mineHigh.Disable();
        _attack.Disable();
        _sprint.Disable();
        _dash.Disable();
    }

    protected override void ReadInput()
    {
        Vector2 move = _move.ReadValue<Vector2>();
        Vector2 stick = TouchStick();
        InputX = move.x;
        InputY = move.y;
        JumpInput = _jump.WasPressedThisFrame();
        AttackInput = _attack.WasPressedThisFrame();
        bool stickHigh = stick.y >= 0.5f;
        bool stickFront = stick.y <= -0.5f;
        MineHighInput = _mineHigh.IsPressed() || stickHigh;
        MineInput = _mine.IsPressed() || stickFront || MineHighInput;
        SprintInput = _sprint.IsPressed();
        DashInput = _dash.WasPressedThisFrame();

        if (Mathf.Abs(InputX) > 0.1f && Time.time >= _facingLockedUntil)
            Facing = Mathf.Sign(InputX);
    }

    static Vector2 TouchStick()
    {
        Gamepad pad = OnScreenPad();
        return pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
    }

    static Gamepad OnScreenPad()
    {
        InternedString onScreen = new InternedString("OnScreen");
        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Gamepad pad = Gamepad.all[i];
            if (pad != null && pad.usages.Contains(onScreen))
                return pad;
        }

        return null;
    }

    public override void CheckIfShouldFlip(float direction)
    {
        base.CheckIfShouldFlip(direction);
        _facingLockedUntil = Time.time + 0.2f;
        ApplyFacing(Facing);
    }

    private void LateUpdate()
    {
        FaceMovement();
    }

    private void FaceMovement()
    {
        if (_visual == null)
            return;

        float facing = _visual.localScale.x < 0f ? -1f : 1f;
        if (Time.time < _facingLockedUntil)
            facing = Facing;
        else if (Mathf.Abs(InputX) > 0.1f)
            facing = Mathf.Sign(InputX);

        Facing = facing;
        ApplyFacing(facing);
    }

    private void ApplyFacing(float facing)
    {
        if (_visual == null)
            return;

        Vector3 scale = _visual.localScale;
        scale.x = facing * Mathf.Abs(scale.x);
        _visual.localScale = scale;

        // The sprite is placed for facing right. Mirror that offset so the body stays on the capsule.
        Vector3 position = _spriteHome;
        position.x = -Mathf.Abs(_spriteHome.x) * facing;
        _visual.localPosition = position;
    }
}
