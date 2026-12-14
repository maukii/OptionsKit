using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Escape or Start opens the options, T or Select switches between the PSX and the juicy style
// WASD or the stick moves, Space or A jumps, then rebind them in Controls and try again
public class OptionsKitDemo : MonoBehaviour
{
    const string Controls = @"{
        ""name"": ""Demo Controls"",
        ""maps"": [{
            ""name"": ""Player"",
            ""actions"": [
                { ""name"": ""Move"", ""type"": ""Value"", ""expectedControlType"": ""Vector2"" },
                { ""name"": ""Jump"", ""type"": ""Button"" },
                { ""name"": ""Interact"", ""type"": ""Button"" },
                { ""name"": ""Sprint"", ""type"": ""Button"" },
                { ""name"": ""Crouch"", ""type"": ""Button"" },
                { ""name"": ""Attack"", ""type"": ""Button"" }
            ],
            ""bindings"": [
                { ""name"": ""WASD"", ""path"": ""2DVector"", ""action"": ""Move"", ""isComposite"": true },
                { ""name"": ""up"", ""path"": ""<Keyboard>/w"", ""action"": ""Move"", ""isPartOfComposite"": true },
                { ""name"": ""down"", ""path"": ""<Keyboard>/s"", ""action"": ""Move"", ""isPartOfComposite"": true },
                { ""name"": ""left"", ""path"": ""<Keyboard>/a"", ""action"": ""Move"", ""isPartOfComposite"": true },
                { ""name"": ""right"", ""path"": ""<Keyboard>/d"", ""action"": ""Move"", ""isPartOfComposite"": true },
                { ""path"": ""<Gamepad>/leftStick"", ""action"": ""Move"" },
                { ""path"": ""<Keyboard>/space"", ""action"": ""Jump"" },
                { ""path"": ""<Gamepad>/buttonSouth"", ""action"": ""Jump"" },
                { ""path"": ""<Keyboard>/e"", ""action"": ""Interact"" },
                { ""path"": ""<Gamepad>/buttonWest"", ""action"": ""Interact"" },
                { ""path"": ""<Keyboard>/leftShift"", ""action"": ""Sprint"" },
                { ""path"": ""<Gamepad>/leftStickPress"", ""action"": ""Sprint"" },
                { ""path"": ""<Keyboard>/c"", ""action"": ""Crouch"" },
                { ""path"": ""<Gamepad>/buttonEast"", ""action"": ""Crouch"" },
                { ""path"": ""<Mouse>/leftButton"", ""action"": ""Attack"" },
                { ""path"": ""<Gamepad>/rightTrigger"", ""action"": ""Attack"" }
            ]
        }]
    }";

    [SerializeField] OptionsKitTheme psxTheme;
    [SerializeField] OptionsKitTheme juicyTheme;
    [SerializeField] Shader psxShader;

    OptionsKitDemoWorld[] worlds;
    OptionsKitTheme fallback;
    int style;
    TextMeshProUGUI title;
    TextMeshProUGUI hints;
    TextMeshProUGUI readout;
    TextMeshProUGUI subtitle;
    float subtitleUntil;
    string accent;
    string dim;
    AudioSource effects;
    readonly StringBuilder text = new StringBuilder();
#if ENABLE_INPUT_SYSTEM
    InputActionAsset actions;
    InputAction move;
    InputAction jump;
    InputAction interact;
    InputAction sprint;
    InputAction crouch;
    InputAction attack;
#endif

    public Shader PsxShader => psxShader != null ? psxShader : Shader.Find("Options Kit Demo/PSX");
    public int Style => style;
    public int StyleCount => worlds.Length;
    public float Shake => OptionsKit.GetFloat("game.shake", 1f);

    void Awake()
    {
        // a game keeps this as an asset in Resources instead, Tools > Options Kit > Create Config makes one
        var config = ScriptableObject.CreateInstance<OptionsKitConfig>();
        // there's no AudioMixer here: Master sets AudioListener.volume and the demo reads Effects for its own sounds
        config.volumes.RemoveAll(v => v.label == "Music");
        OptionsKit.Config = config;

        OptionsKit.AddSlider("game.shake", "Screen shake", 0f, 1f, 1f, format: OptionsKitFormat.Percent);
        OptionsKit.AddToggle("game.subtitles", "Subtitles", true);
        OptionsKit.AddChoice("game.difficulty", "Difficulty", new[] { "Easy", "Normal", "Hard" }, 1);
        OptionsKit.Changed += OnChanged;

#if ENABLE_INPUT_SYSTEM
        actions = InputActionAsset.FromJson(Controls);
        OptionsKit.Actions = actions;
        move = actions.FindAction("Player/Move");
        jump = actions.FindAction("Player/Jump");
        interact = actions.FindAction("Player/Interact");
        sprint = actions.FindAction("Player/Sprint");
        crouch = actions.FindAction("Player/Crouch");
        attack = actions.FindAction("Player/Attack");
        actions.Enable();
#endif

        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        var camera = Camera.main;
        if (camera != null)
        {
            // each style draws its own background
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        worlds = new OptionsKitDemoWorld[] { new OptionsKitDemoPsx(), new OptionsKitDemoJuicy() };
        foreach (var world in worlds) world.Build(this);
        BuildHud();
        SetStyle(0);
    }

    void OnDestroy()
    {
        OptionsKit.Changed -= OnChanged;
        if (worlds != null)
            foreach (var world in worlds) world.Release();
#if ENABLE_INPUT_SYSTEM
        if (actions != null) actions.Disable();
#endif
    }

    public void SetStyle(int index)
    {
        style = index;
        for (int i = 0; i < worlds.Length; i++) worlds[i].root.SetActive(i == style);
        var theme = style == 0 ? psxTheme : juicyTheme;
        OptionsKit.Config.theme = theme;
        if (theme == null)
        {
            if (fallback == null) fallback = OptionsKitTheme.Clean();
            theme = fallback;
        }
        StyleHud(theme);
        // the menu takes its look when it opens
        if (OptionsKit.IsOpen)
        {
            OptionsKit.Close();
            OptionsKit.Open();
        }
    }

    void Update()
    {
        var input = new OptionsKitDemoInput();
        bool open;
        bool next;
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        open = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        next = (keyboard != null && keyboard.tKey.wasPressedThisFrame) || (gamepad != null && gamepad.selectButton.wasPressedThisFrame);
        // the game ignores its own input while the menu is open
        if (!OptionsKit.IsOpen)
        {
            input.move = move.ReadValue<Vector2>();
            input.jump = jump.WasPressedThisFrame();
            input.interact = interact.WasPressedThisFrame();
            input.attack = attack.WasPressedThisFrame();
            input.sprint = sprint.IsPressed();
            input.crouch = crouch.IsPressed();
        }
#else
        open = Input.GetKeyDown(KeyCode.Escape);
        next = Input.GetKeyDown(KeyCode.T);
        if (!OptionsKit.IsOpen)
        {
            input.move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input.jump = Input.GetKeyDown(KeyCode.Space);
            input.interact = Input.GetKeyDown(KeyCode.E);
            input.attack = Input.GetMouseButtonDown(0);
            input.sprint = Input.GetKey(KeyCode.LeftShift);
            input.crouch = Input.GetKey(KeyCode.C);
        }
#endif
        if (open && !OptionsKit.IsOpen) OptionsKit.Open();
        if (next && !OptionsKit.IsOpen) SetStyle((style + 1) % worlds.Length);

        worlds[style].Tick(input, Time.deltaTime);
        subtitle.enabled = Time.time < subtitleUntil;
        hints.text = Hints();
        readout.text = Readout();
    }

    void OnChanged(OptionsKitSetting setting)
    {
        worlds[style].Poke();
    }

    public void Play(AudioClip clip)
    {
        effects.pitch = Random.Range(0.92f, 1.08f);
        effects.PlayOneShot(clip, OptionsKit.GetFloat("audio.effects", 1f));
    }

    // Shows a line at the bottom when subtitles are on
    public void Say(string line)
    {
        if (!OptionsKit.GetBool("game.subtitles")) return;
        subtitle.text = line;
        subtitleUntil = Time.time + 1.6f;
    }

    // ------------------------------------------------------------------ the text over the scene

    void BuildHud()
    {
        var canvas = new GameObject("Demo HUD", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        title = Label(canvas.transform, "Title", 64f, new Vector2(0f, 1f), new Vector2(64f, -44f));
        hints = Label(canvas.transform, "Hints", 24f, new Vector2(0f, 1f), new Vector2(64f, -176f));
        readout = Label(canvas.transform, "Readout", 24f, new Vector2(0f, 1f), new Vector2(64f, -232f));
        readout.lineSpacing = 18f;
        subtitle = Label(canvas.transform, "Subtitle", 36f, new Vector2(0.5f, 0f), new Vector2(0f, 70f));
        subtitle.alignment = TextAlignmentOptions.Bottom;
        subtitle.enabled = false;
    }

    static TextMeshProUGUI Label(Transform parent, string name, float size, Vector2 anchor, Vector2 position)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1400f, 700f);
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    void StyleHud(OptionsKitTheme theme)
    {
        foreach (var label in new[] { title, hints, readout, subtitle })
        {
            if (theme.font != null) label.font = theme.font;
            bool matches = theme.textMaterial != null && theme.textMaterial.mainTexture == label.font.atlasTexture;
            label.fontSharedMaterial = matches ? theme.textMaterial : label.font.material;
            label.fontStyle = theme.uppercase ? FontStyles.UpperCase : FontStyles.Normal;
            label.characterSpacing = theme.letterSpacing;
            label.color = theme.text;
        }
        title.fontStyle |= FontStyles.Bold;
        subtitle.color = theme.selectedText;
        accent = ColorUtility.ToHtmlStringRGB(theme.accent);
        dim = ColorUtility.ToHtmlStringRGB(theme.textDim);
        title.text = $"Options Kit\n<size=50%><color=#{accent}>{worlds[style].Name} style</color></size>";
    }

    string Hints()
    {
        text.Clear();
        Hint("Esc", "Options");
        Hint("T", "Next style");
#if ENABLE_INPUT_SYSTEM
        Hint(KeyFor(jump), "Jump");
        Hint(KeyFor(attack), "Spin");
        Hint(KeyFor(interact), "Colour");
#else
        Hint("Space", "Jump");
#endif
        return text.ToString();
    }

    void Hint(string key, string action)
    {
        text.Append("<color=#").Append(accent).Append('>').Append(key).Append("</color> ").Append(action).Append("     ");
    }

    string Readout()
    {
        text.Clear();
        text.Append("<color=#").Append(dim).Append(">What the game reads</color>\n");
        foreach (var setting in OptionsKit.Settings)
        {
            if (setting.tab == OptionsKit.DisplayTab) continue;
            text.Append(setting.label).Append("<pos=330><color=#").Append(accent).Append('>').Append(setting.Display()).Append("</color>\n");
        }
        return text.ToString();
    }

#if ENABLE_INPUT_SYSTEM
    static string KeyFor(InputAction action)
    {
        var bindings = action.bindings;
        for (int i = 0; i < bindings.Count; i++)
        {
            var path = bindings[i].effectivePath;
            if (!bindings[i].isComposite && (path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>")))
                return action.GetBindingDisplayString(i);
        }
        return "-";
    }
#endif

    // ------------------------------------------------------------------ shared by the styles

    public static AudioClip Tone(string name, float from, float to, float length, bool square, float vibrato)
    {
        const int rate = 44100;
        var data = new float[(int)(rate * length)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / data.Length;
            float frequency = Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t)) * (1f + Mathf.Sin(t * 40f) * vibrato);
            phase += frequency / rate;
            float wave = square ? (Mathf.Repeat(phase, 1f) < 0.5f ? 0.5f : -0.5f) : Mathf.Sin(phase * 2f * Mathf.PI);
            data[i] = wave * (1f - t) * 0.35f;
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Spring(ref float value, ref float velocity, float target, float stiffness, float damping, float dt)
    {
        // small steps keep a stiff spring steady when a frame takes long
        for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.008f)
        {
            float step = Mathf.Min(left, 0.008f);
            velocity += ((target - value) * stiffness - velocity * damping) * step;
            value += velocity * step;
        }
    }
}

public struct OptionsKitDemoInput
{
    public Vector2 move;
    public bool jump;
    public bool interact;
    public bool attack;
    public bool sprint;
    public bool crouch;
}

public abstract class OptionsKitDemoWorld
{
    public GameObject root;
    public abstract string Name { get; }
    public abstract void Build(OptionsKitDemo demo);
    public abstract void Tick(in OptionsKitDemoInput input, float dt);
    // a setting changed in the menu
    public virtual void Poke() { }
    public virtual void Release() { }
}
