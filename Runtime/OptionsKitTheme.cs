using TMPro;
using UnityEngine;

public enum OptionsKitSoundStyle
{
    None,
    Soft,
    Retro,
    Bubbly
}

public enum OptionsKitOpening
{
    Fade,
    Pop,
    Unfold
}

[CreateAssetMenu(menuName = "Options Kit/Theme", fileName = "Options Theme", order = 1)]
public class OptionsKitTheme : ScriptableObject
{
    [Header("Text")]
    [Tooltip("Empty uses TextMesh Pro's default font")]
    public TMP_FontAsset font;
    [Tooltip("A material preset of the font, for outlines and shadows under the text")]
    public Material textMaterial;
    public bool uppercase;
    public float letterSpacing;
    [Range(0.6f, 1.6f)] public float textScale = 1f;
    public bool centerTitle;

    [Header("Colours")]
    public Color backdrop = new Color(0.02f, 0.02f, 0.03f, 0.62f);
    public Color panel = new Color(0.086f, 0.094f, 0.114f, 0.97f);
    [Tooltip("The bottom of the panel, a different colour from Panel gives a gradient")]
    public Color panelBottom = new Color(0.086f, 0.094f, 0.114f, 0.97f);
    public Color border = new Color(1f, 1f, 1f, 0.08f);
    public Color text = new Color(0.86f, 0.88f, 0.9f);
    public Color textDim = new Color(0.52f, 0.55f, 0.6f);
    public Color selectedText = Color.white;
    public Color accent = new Color(0.43f, 0.88f, 0.78f);
    public Color highlight = new Color(1f, 1f, 1f, 0.06f);
    public Color track = new Color(1f, 1f, 1f, 0.12f);
    public Color knob = Color.white;

    [Header("Shape")]
    public Vector2 panelSize = new Vector2(1120f, 760f);
    public float rowHeight = 64f;
    [Tooltip("Corner radius, 0 gives square corners")]
    public float radius = 16f;
    public float borderWidth = 1f;
    public Color shadow = new Color(0f, 0f, 0f, 0.55f);
    public Vector2 shadowOffset = new Vector2(0f, -16f);
    [Tooltip("0 gives a hard shadow")]
    public float shadowSoftness = 48f;
    [Tooltip("Turns the panel by this many degrees")]
    public float tilt;
    [Tooltip("An arrow points at the selected row")]
    public bool cursor;

    [Header("Motion")]
    public OptionsKitOpening opening = OptionsKitOpening.Fade;
    [Range(0.25f, 3f)] public float speed = 1f;
    [Tooltip("How far things overshoot and wobble before they settle")]
    [Range(0f, 1f)] public float bounce;
    [Tooltip("The selected row's letters ride a wave")]
    [Range(0f, 1f)] public float wave;
    [Tooltip("Rows arrive one after another when a tab opens")]
    [Range(0f, 0.15f)] public float stagger;
    [Tooltip("Confetti pieces thrown when a value changes")]
    [Range(0, 30)] public int confetti;

    [Header("Retro")]
    [Tooltip("Draws the menu at a lower resolution, 1 is off")]
    [Range(1, 6)] public int pixelSize = 1;
    [Tooltip("Fewer colours with a dither pattern, like the PS1's 15 bit colour")]
    public bool dither;

    [Header("Sound")]
    [Tooltip("Sounds made in code, used for any clip below that's empty")]
    public OptionsKitSoundStyle sounds = OptionsKitSoundStyle.Soft;
    [Range(0f, 1f)] public float soundVolume = 0.5f;
    public AudioClip moveSound;
    public AudioClip changeSound;
    public AudioClip confirmSound;
    public AudioClip backSound;

    internal float TitleSize => 54f * textScale;
    internal float TabSize => 28f * textScale;
    internal float LabelSize => 28f * textScale;
    internal float HintSize => 20f * textScale;
    internal bool Round => radius > 0.5f;

    public static OptionsKitTheme Clean()
    {
        var theme = CreateInstance<OptionsKitTheme>();
        theme.name = "Clean";
        return theme;
    }
}
