using System;
using System.Globalization;
using UnityEngine;

public enum OptionsKitKind
{
    Slider,
    Toggle,
    Choice
}

public enum OptionsKitFormat
{
    Percent,
    Integer,
    OneDecimal,
    TwoDecimals
}

public class OptionsKitSetting
{
    public const string PrefsPrefix = "OptionsKit.";

    public readonly string key;
    public readonly OptionsKitKind kind;
    public string label;
    public string tab;

    public float min;
    public float max = 1f;
    public float step = 0.05f;
    public OptionsKitFormat format = OptionsKitFormat.Percent;
    public string[] choices = new string[0];
    public float defaultValue;

    // Saved in PlayerPrefs, off for values the engine already remembers like the resolution
    public bool saved = true;
    public bool resettable = true;
    // Reads the live value from the engine or the game instead of the stored one
    public Func<float> read;
    public Func<string[]> refreshChoices;
    public Action<float> apply;
    public Func<bool> visible;

    internal bool fromConfig;

    float value;
    bool loaded;
    float pendingUntil = -1f;

    public OptionsKitSetting(string key, OptionsKitKind kind, string label, string tab)
    {
        this.key = key;
        this.kind = kind;
        this.label = label;
        this.tab = tab;
    }

    public float Value
    {
        get
        {
            if (read != null && Time.realtimeSinceStartup >= pendingUntil) return read();
            Load();
            return value;
        }
    }

    public bool Bool => Value > 0.5f;
    public int Index => Mathf.RoundToInt(Value);
    public string Choice => choices.Length == 0 ? "" : choices[Mathf.Clamp(Index, 0, choices.Length - 1)];
    public float Normalized => max > min ? Mathf.InverseLerp(min, max, Value) : 0f;
    public bool Visible => visible == null || visible();

    public void Set(float next)
    {
        next = Clamp(next);
        Load();
        if (Mathf.Approximately(next, Value)) return;
        value = next;
        // the engine takes a frame to report a new resolution or window mode, until then the new value is shown
        if (read != null) pendingUntil = Time.realtimeSinceStartup + 0.5f;
        if (saved && read == null) PlayerPrefs.SetFloat(PrefsPrefix + key, next);
        apply?.Invoke(next);
        OptionsKit.RaiseChanged(this);
    }

    public void Set(bool on)
    {
        Set(on ? 1f : 0f);
    }

    public bool Step(int direction)
    {
        float before = Value;
        switch (kind)
        {
            case OptionsKitKind.Slider:
                Set(Value + (step > 0f ? step : (max - min) / 20f) * direction);
                break;
            case OptionsKitKind.Toggle:
                Set(!Bool);
                break;
            case OptionsKitKind.Choice:
                if (choices.Length > 0) Set(((Index + direction) % choices.Length + choices.Length) % choices.Length);
                break;
        }
        return !Mathf.Approximately(before, Value);
    }

    public void Reset()
    {
        if (resettable) Set(defaultValue);
    }

    public void ApplyNow()
    {
        if (apply != null && read == null) apply(Value);
    }

    public string Display()
    {
        switch (kind)
        {
            case OptionsKitKind.Slider:
                float v = Value;
                switch (format)
                {
                    case OptionsKitFormat.Percent: return $"{Mathf.RoundToInt(v * 100f)}%";
                    case OptionsKitFormat.Integer: return Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);
                    case OptionsKitFormat.TwoDecimals: return v.ToString("0.00", CultureInfo.InvariantCulture);
                    default: return v.ToString("0.0", CultureInfo.InvariantCulture);
                }
            case OptionsKitKind.Toggle:
                return Bool ? "On" : "Off";
            default:
                return Choice;
        }
    }

    internal void RefreshChoices()
    {
        if (refreshChoices != null) choices = refreshChoices() ?? new string[0];
    }

    float Clamp(float next)
    {
        switch (kind)
        {
            case OptionsKitKind.Slider:
                next = Mathf.Clamp(next, min, max);
                if (step > 0f) next = Mathf.Clamp(min + Mathf.Round((next - min) / step) * step, min, max);
                return (float)Math.Round(next, 4);
            case OptionsKitKind.Toggle:
                return next > 0.5f ? 1f : 0f;
            default:
                return Mathf.Clamp(Mathf.Round(next), 0f, Mathf.Max(0, choices.Length - 1));
        }
    }

    void Load()
    {
        if (loaded) return;
        loaded = true;
        string prefsKey = PrefsPrefix + key;
        value = Clamp(saved && read == null && PlayerPrefs.HasKey(prefsKey) ? PlayerPrefs.GetFloat(prefsKey) : defaultValue);
    }
}
