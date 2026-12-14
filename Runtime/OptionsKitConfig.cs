using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
#if OPTIONSKIT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[Serializable]
public class OptionsKitVolume
{
    public string label = "Master";
    [Tooltip("An exposed parameter on the mixer. Without a mixer the first volume sets AudioListener.volume")]
    public string parameter = "";
    [Range(0f, 1f)] public float defaultValue = 1f;

    public OptionsKitVolume(string label, string parameter, float defaultValue)
    {
        this.label = label;
        this.parameter = parameter;
        this.defaultValue = defaultValue;
    }
}

[CreateAssetMenu(menuName = "Options Kit/Config", fileName = "OptionsKitConfig", order = 0)]
public class OptionsKitConfig : ScriptableObject
{
    [Tooltip("The look, empty uses the clean default")]
    public OptionsKitTheme theme;
    public string title = "Options";

    [Header("Audio")]
    [Tooltip("Optional, each volume then sets the exposed parameter named next to it")]
    public AudioMixer mixer;
    public List<OptionsKitVolume> volumes = new List<OptionsKitVolume>
    {
        new OptionsKitVolume("Master", "MasterVolume", 1f),
        new OptionsKitVolume("Music", "MusicVolume", 0.8f),
        new OptionsKitVolume("Effects", "EffectsVolume", 1f)
    };

    [Header("Controls")]
    public bool lookSensitivity = true;
    public bool invertLook = true;
#if OPTIONSKIT_INPUT_SYSTEM
    [Tooltip("Lists the game's actions so players can change their keys and buttons")]
    public bool rebinding = true;
    [Tooltip("Empty uses the project-wide actions. Every action map is listed except one called UI")]
    public InputActionAsset actions;
#endif
}
