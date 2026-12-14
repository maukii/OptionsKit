using UnityEngine;
#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

struct OptionsKitInputState
{
    public int x;
    public int y;
    public bool submit;
    public bool cancel;
    public bool previousTab;
    public bool nextTab;
    public Vector2 pointer;
    public bool pointerMoved;
    public bool pointerDown;
    public bool pointerHeld;
    public bool pointerUp;
    public float scroll;
}

// Reads keyboard, gamepad and mouse straight from the devices, so the menu works whatever actions the game has
static class OptionsKitInput
{
    static Vector2 lastPointer = new Vector2(float.NaN, float.NaN);

    public static bool UsingGamepad { get; private set; }

    public static OptionsKitInputState Read()
    {
        var state = new OptionsKitInputState();
#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed) state.y += 1;
            if (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed) state.y -= 1;
            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) state.x += 1;
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) state.x -= 1;
            state.submit = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame;
            state.cancel = keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame;
            state.previousTab = keyboard.qKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame;
            state.nextTab = keyboard.eKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame;
            if (keyboard.anyKey.wasPressedThisFrame) UsingGamepad = false;
        }

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            var stick = gamepad.leftStick.ReadValue();
            int y = (gamepad.dpad.up.isPressed || stick.y > 0.5f ? 1 : 0) - (gamepad.dpad.down.isPressed || stick.y < -0.5f ? 1 : 0);
            int x = (gamepad.dpad.right.isPressed || stick.x > 0.5f ? 1 : 0) - (gamepad.dpad.left.isPressed || stick.x < -0.5f ? 1 : 0);
            if (y != 0) state.y = y;
            if (x != 0) state.x = x;
            state.submit |= gamepad.buttonSouth.wasPressedThisFrame;
            state.cancel |= gamepad.buttonEast.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame;
            state.previousTab |= gamepad.leftShoulder.wasPressedThisFrame;
            state.nextTab |= gamepad.rightShoulder.wasPressedThisFrame;
            if (AnyPressedThisFrame(gamepad) || stick.sqrMagnitude > 0.25f) UsingGamepad = true;
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            state.pointer = mouse.position.ReadValue();
            state.pointerDown = mouse.leftButton.wasPressedThisFrame;
            state.pointerHeld = mouse.leftButton.isPressed;
            state.pointerUp = mouse.leftButton.wasReleasedThisFrame;
            state.scroll = mouse.scroll.ReadValue().y;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) state.y += 1;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) state.y -= 1;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) state.x += 1;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) state.x -= 1;
        state.submit = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        state.cancel = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
        state.previousTab = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.PageUp);
        state.nextTab = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.PageDown) || Input.GetKeyDown(KeyCode.Tab);
        bool pad = false;
        if (Input.GetKeyDown(KeyCode.JoystickButton0)) { state.submit = true; pad = true; }
        if (Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetKeyDown(KeyCode.JoystickButton7)) { state.cancel = true; pad = true; }
        if (Input.GetKeyDown(KeyCode.JoystickButton4)) { state.previousTab = true; pad = true; }
        if (Input.GetKeyDown(KeyCode.JoystickButton5)) { state.nextTab = true; pad = true; }
        if (pad) UsingGamepad = true;
        else if (Input.anyKeyDown) UsingGamepad = false;
        state.pointer = Input.mousePosition;
        state.pointerDown = Input.GetMouseButtonDown(0);
        state.pointerHeld = Input.GetMouseButton(0);
        state.pointerUp = Input.GetMouseButtonUp(0);
        state.scroll = Input.mouseScrollDelta.y;
#endif
        if (float.IsNaN(lastPointer.x)) lastPointer = state.pointer;
        state.pointerMoved = (state.pointer - lastPointer).sqrMagnitude > 4f;
        lastPointer = state.pointer;
        if (state.pointerMoved || state.pointerDown || Mathf.Abs(state.scroll) > 0.01f) UsingGamepad = false;
        return state;
    }

    // True while any key or button is down, so a rebind doesn't catch the key that started it
    public static bool AnythingHeld()
    {
#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) return true;
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return true;
        var gamepad = Gamepad.current;
        if (gamepad != null)
            foreach (var control in gamepad.allControls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && !button.synthetic && button.isPressed) return true;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.anyKey;
#else
        return false;
#endif
    }

    public static bool GamepadCancel()
    {
#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        var gamepad = Gamepad.current;
        return gamepad != null && (gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame);
#else
        return false;
#endif
    }

#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
    static bool AnyPressedThisFrame(Gamepad gamepad)
    {
        return gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame ||
               gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame ||
               gamepad.leftShoulder.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame ||
               gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame ||
               gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame ||
               gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame;
    }
#endif
}
