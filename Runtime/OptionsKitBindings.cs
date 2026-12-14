#if OPTIONSKIT_INPUT_SYSTEM
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

public class OptionsKitBinding
{
    public InputAction action;
    public int index;
    public string label;

    public string Display()
    {
        if (index < 0 || index >= action.bindings.Count) return "-";
        var text = action.GetBindingDisplayString(index);
        return string.IsNullOrEmpty(text) ? "-" : text;
    }
}

public static class OptionsKitBindings
{
    const string PrefsKey = OptionsKitSetting.PrefsPrefix + "bindings";

    static readonly string[] Excluded =
    {
        "<Mouse>/position", "<Mouse>/delta", "<Mouse>/scroll", "<Pointer>/position", "<Pointer>/delta",
        "<Gamepad>/leftStick", "<Gamepad>/rightStick", "<Gamepad>/start", "<Gamepad>/select",
        "<Gamepad>/leftStick/up", "<Gamepad>/leftStick/down", "<Gamepad>/leftStick/left", "<Gamepad>/leftStick/right",
        "<Gamepad>/rightStick/up", "<Gamepad>/rightStick/down", "<Gamepad>/rightStick/left", "<Gamepad>/rightStick/right"
    };

    static InputActionAsset asset;
    static bool resolved;

    public static InputActionAsset Asset
    {
        get
        {
            if (!resolved)
            {
                resolved = true;
                asset = OptionsKit.Config.actions;
#if OPTIONSKIT_PROJECT_ACTIONS
                if (asset == null) asset = InputSystem.actions;
#endif
                ApplySaved(asset);
            }
            return asset;
        }
    }

    internal static void ResetStatics()
    {
        asset = null;
        resolved = false;
    }

    internal static void Startup()
    {
        var _ = Asset;
    }

    public static void Use(InputActionAsset actions)
    {
        resolved = true;
        asset = actions;
        ApplySaved(asset);
    }

    [Serializable]
    class SavedBinding
    {
        public string action;
        public string id;
        public int index;
        public string original;
        public string path;
    }

    [Serializable]
    class SavedBindings
    {
        public List<SavedBinding> bindings = new List<SavedBinding>();
    }

    // Matches by binding id first, then by position and original path, so actions made in code with new ids every run still load
    public static void ApplySaved(InputActionAsset actions)
    {
        if (actions == null) return;
        actions.RemoveAllBindingOverrides();
        var json = PlayerPrefs.GetString(PrefsKey, "");
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            var saved = JsonUtility.FromJson<SavedBindings>(json);
            if (saved?.bindings == null) return;
            foreach (var entry in saved.bindings)
            {
                var action = actions.FindAction(entry.action);
                if (action == null) continue;
                int index = -1;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].id.ToString() != entry.id) continue;
                    index = i;
                    break;
                }
                if (index < 0 && entry.index >= 0 && entry.index < action.bindings.Count && action.bindings[entry.index].path == entry.original) index = entry.index;
                if (index >= 0) action.ApplyBindingOverride(index, entry.path);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Options Kit: couldn't load the saved bindings, {e.Message}");
        }
    }

    public static void Save()
    {
        if (Asset == null) return;
        var saved = new SavedBindings();
        foreach (var map in Asset.actionMaps)
        {
            foreach (var action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.overridePath == null) continue;
                    saved.bindings.Add(new SavedBinding
                    {
                        action = $"{map.name}/{action.name}",
                        id = binding.id.ToString(),
                        index = i,
                        original = binding.path,
                        path = binding.overridePath
                    });
                }
            }
        }
        if (saved.bindings.Count == 0) PlayerPrefs.DeleteKey(PrefsKey);
        else PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(saved));
        PlayerPrefs.Save();
        OptionsKit.RaiseBindingsChanged();
    }

    public static void ResetAll()
    {
        if (Asset == null) return;
        Asset.RemoveAllBindingOverrides();
        Save();
    }

    // One row per action for the device, and one per part for keyboard composites like WASD, the UI map is left out
    public static List<OptionsKitBinding> List(bool gamepad)
    {
        var rows = new List<OptionsKitBinding>();
        if (Asset == null) return rows;
        foreach (var map in Asset.actionMaps)
        {
            if (string.Equals(map.name, "UI", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var action in map.actions)
            {
                bool vector = action.expectedControlType == "Vector2" || action.expectedControlType == "Vector3" ||
                              action.expectedControlType == "Stick" || action.expectedControlType == "Delta";
                var bindings = action.bindings;
                var parts = new List<string>();
                bool single = false;
                for (int i = 0; i < bindings.Count; i++)
                {
                    var binding = bindings[i];
                    if (binding.isComposite || !Matches(binding, gamepad)) continue;
                    if (binding.isPartOfComposite)
                    {
                        // a pad moves with its sticks and d-pad, those stay as they are
                        if (gamepad || parts.Contains(binding.name)) continue;
                        parts.Add(binding.name);
                        rows.Add(new OptionsKitBinding { action = action, index = i, label = $"{Nice(action.name)} {Nice(binding.name)}" });
                    }
                    else if (!single && !vector)
                    {
                        single = true;
                        rows.Add(new OptionsKitBinding { action = action, index = i, label = Nice(action.name) });
                    }
                }
            }
        }
        return rows;
    }

    static bool Matches(InputBinding binding, bool gamepad)
    {
        var path = string.IsNullOrEmpty(binding.effectivePath) ? binding.path : binding.effectivePath;
        if (string.IsNullOrEmpty(path)) return false;
        var lower = path.ToLowerInvariant();
        if (lower.Contains("/delta") || lower.Contains("/position") || lower.Contains("/scroll") || lower.EndsWith("stick") ||
            lower.Contains("stick/") || lower.EndsWith("/dpad") || lower.Contains("/anykey")) return false;
        var layout = InputControlPath.TryGetDeviceLayout(path);
        if (string.IsNullOrEmpty(layout)) return false;
        if (gamepad) return Is(layout, "Gamepad");
        return Is(layout, "Keyboard") || Is(layout, "Mouse");
    }

    static bool Is(string layout, string baseLayout)
    {
        if (string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase)) return true;
        try
        {
            return InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static InputActionRebindingExtensions.RebindingOperation Rebind(OptionsKitBinding binding, bool gamepad, Action<bool, string> done)
    {
        var action = binding.action;
        int index = binding.index;
        string oldPath = action.bindings[index].effectivePath;
        bool wasEnabled = action.enabled;
        if (wasEnabled) action.Disable();

        var operation = action.PerformInteractiveRebinding(index)
            .WithCancelingThrough("<Keyboard>/escape")
            .WithTimeout(10f)
            .OnMatchWaitForAnother(0.1f);
        foreach (var excluded in Excluded) operation.WithControlsExcluding(excluded);
        if (gamepad) operation.WithControlsHavingToMatchPath("<Gamepad>");
        else operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");

        operation.OnComplete(o =>
        {
            string newPath = action.bindings[index].effectivePath;
            string swapped = Swap(action, index, oldPath, newPath);
            o.Dispose();
            if (wasEnabled) action.Enable();
            Save();
            done(true, swapped);
        });
        operation.OnCancel(o =>
        {
            o.Dispose();
            if (wasEnabled) action.Enable();
            done(false, null);
        });
        operation.Start();
        return operation;
    }

    // The new key was already taken: the action that had it gets the old one, so nothing is left without a key
    static string Swap(InputAction changed, int index, string oldPath, string newPath)
    {
        if (string.IsNullOrEmpty(newPath) || newPath == oldPath || changed.actionMap == null) return null;
        foreach (var action in changed.actionMap.actions)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (action == changed && i == index) continue;
                var other = bindings[i];
                if (other.isComposite || other.effectivePath != newPath) continue;
                bool wasEnabled = action.enabled;
                if (wasEnabled) action.Disable();
                action.ApplyBindingOverride(i, oldPath);
                if (wasEnabled) action.Enable();
                return other.isPartOfComposite ? $"{Nice(action.name)} {Nice(other.name)}" : Nice(action.name);
            }
        }
        return null;
    }

    public static string Nice(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        var builder = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == '_' || c == '-')
            {
                builder.Append(' ');
                continue;
            }
            if (i > 0 && char.IsUpper(c) && char.IsLower(name[i - 1])) builder.Append(' ');
            builder.Append(i == 0 ? char.ToUpperInvariant(c) : c);
        }
        return builder.ToString();
    }
}
#endif
