using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

/// <summary>
/// Shows the TouchControls group only while the player is using a touchscreen.
/// Keyboard, mouse, and a physical gamepad hide it. The on-screen stick is ignored
/// so using those buttons does not count as a gamepad.
/// </summary>
public class TouchControlsGate : MonoBehaviour
{
    static readonly InternedString OnScreen = new InternedString("OnScreen");

    GameObject _controls;
    Vector2 _lastStick;
    bool _usingTouch;
    bool _searched;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<TouchControlsGate>() != null)
            return;

        GameObject gate = new GameObject(nameof(TouchControlsGate));
        DontDestroyOnLoad(gate);
        gate.AddComponent<TouchControlsGate>();
    }

    void Awake()
    {
        _usingTouch = Application.isMobilePlatform;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _controls = null;
        _searched = false;
        Apply();
    }

    void Update()
    {
        if (TouchUsed())
            _usingTouch = true;
        else if (DesktopUsed())
            _usingTouch = false;

        Apply();
    }

    void Apply()
    {
        GameObject controls = Controls();
        if (controls != null && controls.activeSelf != _usingTouch)
            controls.SetActive(_usingTouch);
    }

    GameObject Controls()
    {
        if (_controls == null && !_searched)
        {
            _controls = FindControls();
            _searched = true;
        }
        return _controls;
    }

    static GameObject FindControls()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform transform = transforms[i];
            if (transform != null && IsTouchControls(transform.name))
                return transform.gameObject;
        }

        return null;
    }

    static bool IsTouchControls(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        return string.Equals(name.Replace(" ", ""), "TouchControls", System.StringComparison.OrdinalIgnoreCase);
    }

    static bool TouchUsed()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null)
            return false;

        for (int i = 0; i < screen.touches.Count; i++)
        {
            if (screen.touches[i].press.wasPressedThisFrame)
                return true;
        }

        return false;
    }

    bool DesktopUsed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        if (MouseUsed())
            return true;

        return PhysicalGamepadUsed();
    }

    static bool MouseUsed()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return false;

        return mouse.leftButton.wasPressedThisFrame
            || mouse.rightButton.wasPressedThisFrame
            || mouse.middleButton.wasPressedThisFrame;
    }

    bool PhysicalGamepadUsed()
    {
        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Gamepad pad = Gamepad.all[i];
            if (pad == null || pad.usages.Contains(OnScreen))
                continue;

            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
                || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
                || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame
                || pad.dpad.ReadValue().sqrMagnitude > 0.2f)
                return true;

            Vector2 stick = pad.leftStick.ReadValue();
            bool moved = stick.sqrMagnitude > 0.2f && (stick - _lastStick).sqrMagnitude > 0.0004f;
            _lastStick = stick;
            if (moved)
                return true;
        }

        return false;
    }
}
