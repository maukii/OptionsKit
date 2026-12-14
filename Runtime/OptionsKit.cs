using System;
using System.Collections.Generic;
using UnityEngine;
#if OPTIONSKIT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public static class OptionsKit
{
    public const string AudioTab = "Audio";
    public const string DisplayTab = "Display";
    public const string ControlsTab = "Controls";
    public const string GameTab = "Game";
    public const string LookSensitivityKey = "controls.sensitivity";
    public const string InvertLookKey = "controls.invert";

    static readonly List<OptionsKitSetting> settings = new List<OptionsKitSetting>();
    static OptionsKitConfig config;
    static bool started;
    static OptionsKitMenu menu;

    public static event Action<OptionsKitSetting> Changed;
    public static event Action Opened;
    public static event Action Closed;

    public static bool IsOpen => menu != null;
    public static OptionsKitMenu Menu => menu;

    public static IReadOnlyList<OptionsKitSetting> Settings
    {
        get
        {
            Start();
            return settings;
        }
    }

    // Loaded from Resources/OptionsKitConfig, or set it from code before opening the menu
    public static OptionsKitConfig Config
    {
        get
        {
            if (config == null) config = LoadConfig();
            return config;
        }
        set
        {
            config = value;
            if (!started) return;
            settings.RemoveAll(s => s.fromConfig);
            Register();
        }
    }

    public static float LookSensitivity => GetFloat(LookSensitivityKey, 1f);
    public static bool InvertLook => GetBool(InvertLookKey);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        settings.Clear();
        config = null;
        started = false;
        menu = null;
        Changed = null;
        Opened = null;
        Closed = null;
#if OPTIONSKIT_INPUT_SYSTEM
        BindingsChanged = null;
        OptionsKitBindings.ResetStatics();
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Startup()
    {
        Start();
    }

    static void Start()
    {
        if (started) return;
        started = true;
        Register();
#if OPTIONSKIT_INPUT_SYSTEM
        if (Application.isPlaying) OptionsKitBindings.Startup();
#endif
        if (Application.isPlaying) OptionsKitRuntime.Ensure();
    }

    static void Register()
    {
        var builtins = OptionsKitBuiltins.Register(Config);
        settings.InsertRange(0, builtins);
        if (Application.isPlaying)
            foreach (var setting in builtins) setting.ApplyNow();
        if (menu != null) menu.Rebuild();
    }

    static OptionsKitConfig LoadConfig()
    {
        var found = Resources.Load<OptionsKitConfig>("OptionsKitConfig");
        if (found != null) return found;
        var fallback = ScriptableObject.CreateInstance<OptionsKitConfig>();
        fallback.name = "Options Kit Defaults";
        fallback.hideFlags = HideFlags.DontSave;
        // without a mixer only the master volume does anything
        fallback.volumes.RemoveRange(1, fallback.volumes.Count - 1);
        return fallback;
    }

    public static OptionsKitMenu Open(Action onClose = null)
    {
        Start();
        if (menu != null)
        {
            if (!menu.Closing) return menu;
            menu.Finish();
        }
        menu = OptionsKitMenu.Create(Config, onClose);
        Opened?.Invoke();
        return menu;
    }

    public static void Close()
    {
        if (menu != null) menu.Close();
    }

    public static float GetFloat(string key, float fallback = 0f)
    {
        var setting = Find(key);
        return setting != null ? setting.Value : fallback;
    }

    public static bool GetBool(string key, bool fallback = false)
    {
        var setting = Find(key);
        return setting != null ? setting.Bool : fallback;
    }

    public static int GetInt(string key, int fallback = 0)
    {
        var setting = Find(key);
        return setting != null ? setting.Index : fallback;
    }

    public static void Set(string key, float value)
    {
        Find(key)?.Set(value);
    }

    public static void Set(string key, bool value)
    {
        Find(key)?.Set(value);
    }

    public static OptionsKitSetting AddSlider(string key, string label, float min, float max, float value, string tab = GameTab,
        OptionsKitFormat format = OptionsKitFormat.OneDecimal, float step = 0.1f, Action<float> apply = null)
    {
        return Add(new OptionsKitSetting(key, OptionsKitKind.Slider, label, tab)
        {
            min = min,
            max = max,
            step = step,
            format = format,
            defaultValue = value,
            apply = apply
        });
    }

    public static OptionsKitSetting AddToggle(string key, string label, bool value, string tab = GameTab, Action<bool> apply = null)
    {
        return Add(new OptionsKitSetting(key, OptionsKitKind.Toggle, label, tab)
        {
            defaultValue = value ? 1f : 0f,
            apply = apply == null ? null : (Action<float>)(v => apply(v > 0.5f))
        });
    }

    public static OptionsKitSetting AddChoice(string key, string label, string[] choices, int value, string tab = GameTab, Action<int> apply = null)
    {
        return Add(new OptionsKitSetting(key, OptionsKitKind.Choice, label, tab)
        {
            choices = choices ?? new string[0],
            defaultValue = value,
            apply = apply == null ? null : (Action<float>)(v => apply(Mathf.RoundToInt(v)))
        });
    }

    public static void Remove(string key)
    {
        Start();
        if (settings.RemoveAll(s => s.key == key) > 0 && menu != null) menu.Rebuild();
    }

    // Every setting back to its default, rebinds included
    public static void ResetToDefaults()
    {
        Start();
        foreach (var setting in settings.ToArray()) setting.Reset();
#if OPTIONSKIT_INPUT_SYSTEM
        OptionsKitBindings.ResetAll();
#endif
        PlayerPrefs.Save();
        if (menu != null) menu.Rebuild();
    }

    internal static OptionsKitSetting Find(string key)
    {
        Start();
        return settings.Find(s => s.key == key);
    }

    static OptionsKitSetting Add(OptionsKitSetting setting)
    {
        Start();
        int existing = settings.FindIndex(s => s.key == setting.key);
        if (existing >= 0) settings[existing] = setting;
        else settings.Add(setting);
        if (Application.isPlaying) setting.ApplyNow();
        if (menu != null) menu.Rebuild();
        return setting;
    }

    internal static void ApplyAudio()
    {
        foreach (var setting in settings)
            if (setting.fromConfig && setting.tab == AudioTab) setting.ApplyNow();
    }

    internal static void RaiseChanged(OptionsKitSetting setting)
    {
        Changed?.Invoke(setting);
    }

    internal static void MenuClosed(OptionsKitMenu closed)
    {
        if (menu != closed) return;
        menu = null;
        PlayerPrefs.Save();
        Closed?.Invoke();
    }

#if OPTIONSKIT_INPUT_SYSTEM
    public static event Action BindingsChanged;

    // The actions the Controls tab rebinds: the config's, or the project-wide actions when it has none
    public static InputActionAsset Actions
    {
        get => OptionsKitBindings.Asset;
        set => OptionsKitBindings.Use(value);
    }

    // Copies the player's rebinds onto another copy of the actions, like the asset of a generated C# class or a PlayerInput
    public static void ApplyBindings(InputActionAsset actions)
    {
        OptionsKitBindings.ApplySaved(actions);
    }

    internal static void RaiseBindingsChanged()
    {
        BindingsChanged?.Invoke();
    }
#endif
}
