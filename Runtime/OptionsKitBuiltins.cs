using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static class OptionsKitBuiltins
{
    static readonly int[] FrameRates = { 30, 60, 120, 144, 240, -1 };
    static readonly string[] FrameRateNames = { "30", "60", "120", "144", "240", "Unlimited" };

    static readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    static FullScreenMode[] modes = new FullScreenMode[0];
    static bool warnedMixer;

    // Audio mixers ignore values set before the first Start, OptionsKitRuntime sets this then
    public static bool MixerReady;

    public static List<OptionsKitSetting> Register(OptionsKitConfig config)
    {
        var list = new List<OptionsKitSetting>();
        Audio(config, list);
        DisplaySettings(list);
        Controls(config, list);
        foreach (var setting in list) setting.fromConfig = true;
        return list;
    }

    static void Audio(OptionsKitConfig config, List<OptionsKitSetting> list)
    {
        bool first = true;
        foreach (var volume in config.volumes)
        {
            if (volume == null || string.IsNullOrWhiteSpace(volume.label)) continue;
            var v = volume;
            bool isFirst = first;
            first = false;
            list.Add(new OptionsKitSetting("audio." + v.label.Trim().ToLowerInvariant().Replace(' ', '-'), OptionsKitKind.Slider, v.label, OptionsKit.AudioTab)
            {
                min = 0f,
                max = 1f,
                step = 0.05f,
                format = OptionsKitFormat.Percent,
                defaultValue = Mathf.Clamp01(v.defaultValue),
                apply = value => SetVolume(config, v, isFirst, value)
            });
        }
    }

    static void SetVolume(OptionsKitConfig config, OptionsKitVolume volume, bool first, float value)
    {
        if (config.mixer != null && !string.IsNullOrEmpty(volume.parameter))
        {
            float decibels = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
            if (!config.mixer.SetFloat(volume.parameter, decibels) && MixerReady && !warnedMixer)
            {
                warnedMixer = true;
                Debug.LogWarning($"Options Kit: the mixer {config.mixer.name} has no exposed parameter called {volume.parameter}");
            }
        }
        else if (first)
        {
            AudioListener.volume = value;
        }
    }

    static void DisplaySettings(List<OptionsKitSetting> list)
    {
        const string tab = OptionsKit.DisplayTab;
        bool web = Application.platform == RuntimePlatform.WebGLPlayer;
        bool desktop = !Application.isMobilePlatform && !web;

        if (web)
        {
            list.Add(new OptionsKitSetting("display.fullscreen", OptionsKitKind.Toggle, "Fullscreen", tab)
            {
                saved = false,
                resettable = false,
                read = () => Screen.fullScreen ? 1f : 0f,
                apply = v => Screen.fullScreen = v > 0.5f
            });
        }

        OptionsKitSetting vSync = null;
        if (desktop)
        {
            bool windows = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
            modes = windows
                ? new[] { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed }
                : new[] { FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
            list.Add(new OptionsKitSetting("display.mode", OptionsKitKind.Choice, "Window mode", tab)
            {
                choices = windows ? new[] { "Fullscreen", "Exclusive fullscreen", "Windowed" } : new[] { "Fullscreen", "Windowed" },
                saved = false,
                resettable = false,
                read = ModeIndex,
                apply = v => SetMode(Mathf.RoundToInt(v))
            });

            var resolution = new OptionsKitSetting("display.resolution", OptionsKitKind.Choice, "Resolution", tab)
            {
                saved = false,
                resettable = false,
                refreshChoices = RefreshResolutions,
                read = ResolutionIndex,
                apply = v => SetResolution(Mathf.RoundToInt(v))
            };
            resolution.RefreshChoices();
            list.Add(resolution);

            vSync = new OptionsKitSetting("display.vsync", OptionsKitKind.Toggle, "VSync", tab)
            {
                defaultValue = QualitySettings.vSyncCount > 0 ? 1f : 0f,
                apply = v => QualitySettings.vSyncCount = v > 0.5f ? 1 : 0
            };
        }

        if (QualitySettings.names.Length > 1)
        {
            var sync = vSync;
            list.Add(new OptionsKitSetting("display.quality", OptionsKitKind.Choice, "Quality", tab)
            {
                choices = QualitySettings.names,
                defaultValue = QualitySettings.GetQualityLevel(),
                apply = v =>
                {
                    QualitySettings.SetQualityLevel(Mathf.RoundToInt(v), true);
                    // every quality level has its own vsync, the player's choice wins
                    sync?.ApplyNow();
                }
            });
        }

        if (vSync != null)
        {
            var sync = vSync;
            list.Add(vSync);
            list.Add(new OptionsKitSetting("display.fps", OptionsKitKind.Choice, "Frame rate limit", tab)
            {
                choices = FrameRateNames,
                defaultValue = FrameRates.Length - 1,
                apply = v => Application.targetFrameRate = FrameRates[Mathf.Clamp(Mathf.RoundToInt(v), 0, FrameRates.Length - 1)],
                visible = () => !sync.Bool
            });
        }
    }

    static float ModeIndex()
    {
        var mode = Screen.fullScreenMode == FullScreenMode.MaximizedWindow ? FullScreenMode.Windowed : Screen.fullScreenMode;
        int index = Array.IndexOf(modes, mode);
        return index < 0 ? 0f : index;
    }

    static void SetMode(int index)
    {
        if (modes.Length == 0) return;
        var mode = modes[Mathf.Clamp(index, 0, modes.Length - 1)];
        int width = Screen.width;
        int height = Screen.height;
        var display = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
        if (mode == FullScreenMode.Windowed && width >= display.x && height >= display.y)
        {
            // a window as big as the screen hides its own title bar, so it starts a size smaller
            if (resolutions.Count == 0) RefreshResolutions();
            var smaller = resolutions.FirstOrDefault(r => r.x <= display.x * 0.85f && r.y <= display.y * 0.85f);
            if (smaller == default) smaller = new Vector2Int(display.x * 3 / 4, display.y * 3 / 4);
            width = smaller.x;
            height = smaller.y;
        }
        Screen.SetResolution(width, height, mode);
    }

    static string[] RefreshResolutions()
    {
        resolutions.Clear();
        foreach (var resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }
        // a window dragged to its own size still shows up in the list
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a, b) => a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
        return resolutions.Select(r => $"{r.x} x {r.y}").ToArray();
    }

    static float ResolutionIndex()
    {
        int index = resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
        return index < 0 ? 0f : index;
    }

    static void SetResolution(int index)
    {
        if (index < 0 || index >= resolutions.Count) return;
        Screen.SetResolution(resolutions[index].x, resolutions[index].y, Screen.fullScreenMode);
    }

    static void Controls(OptionsKitConfig config, List<OptionsKitSetting> list)
    {
        if (config.lookSensitivity)
        {
            list.Add(new OptionsKitSetting(OptionsKit.LookSensitivityKey, OptionsKitKind.Slider, "Look sensitivity", OptionsKit.ControlsTab)
            {
                min = 0.1f,
                max = 3f,
                step = 0.1f,
                format = OptionsKitFormat.OneDecimal,
                defaultValue = 1f
            });
        }
        if (config.invertLook)
            list.Add(new OptionsKitSetting(OptionsKit.InvertLookKey, OptionsKitKind.Toggle, "Invert look", OptionsKit.ControlsTab));
    }
}
