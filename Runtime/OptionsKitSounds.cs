using System;
using UnityEngine;

public enum OptionsKitCue
{
    Move,
    Change,
    Confirm,
    Back
}

// Short UI sounds made in code, so the menu has sound without any audio files
static class OptionsKitSounds
{
    static readonly AudioClip[][] made = new AudioClip[4][];

    public static AudioClip Get(OptionsKitTheme theme, OptionsKitCue cue)
    {
        AudioClip own = null;
        switch (cue)
        {
            case OptionsKitCue.Move: own = theme.moveSound; break;
            case OptionsKitCue.Change: own = theme.changeSound; break;
            case OptionsKitCue.Confirm: own = theme.confirmSound; break;
            case OptionsKitCue.Back: own = theme.backSound; break;
        }
        if (own != null) return own;
        var style = theme.sounds;
        if (style == OptionsKitSoundStyle.None) return null;
        ref var set = ref made[(int)style];
        if (set == null || set[0] == null) set = Make(style);
        return set[(int)cue];
    }

    static AudioClip[] Make(OptionsKitSoundStyle style)
    {
        if (style == OptionsKitSoundStyle.Bubbly)
        {
            return new[]
            {
                Tone("Move", 420f, 760f, 0.06f, style),
                Tone("Change", 520f, 980f, 0.07f, style),
                Tone("Confirm", 380f, 1400f, 0.14f, style),
                Tone("Back", 900f, 300f, 0.12f, style)
            };
        }
        return new[]
        {
            Tone("Move", 1320f, 1320f, 0.03f, style),
            Tone("Change", 990f, 1250f, 0.045f, style),
            Tone("Confirm", 880f, 1760f, 0.09f, style),
            Tone("Back", 1100f, 620f, 0.08f, style)
        };
    }

    static AudioClip Tone(string name, float from, float to, float length, OptionsKitSoundStyle style)
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            // the bubbly pitch rises fast and settles, like a drop landing in water
            float bend = style == OptionsKitSoundStyle.Bubbly ? 1f - (1f - t) * (1f - t) * (1f - t) : t;
            phase += Mathf.Lerp(from, to, bend) / rate;
            float angle = (float)(phase * 2.0 * Math.PI);
            float wave;
            switch (style)
            {
                case OptionsKitSoundStyle.Retro: wave = phase % 1.0 < 0.5 ? 0.45f : -0.45f; break;
                case OptionsKitSoundStyle.Bubbly: wave = Mathf.Sin(angle) * 0.8f + Mathf.Sin(angle * 2f) * 0.2f; break;
                default: wave = Mathf.Sin(angle); break;
            }
            float attack = Mathf.Clamp01(i / (rate * 0.002f));
            float decay = (1f - t) * (1f - t);
            data[i] = wave * attack * decay * 0.6f;
        }
        var clip = AudioClip.Create("Options Kit " + name, count, 1, rate, false);
        clip.SetData(data, 0);
        clip.hideFlags = HideFlags.DontSave;
        return clip;
    }
}
