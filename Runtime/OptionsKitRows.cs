using TMPro;
using UnityEngine;
using UnityEngine.UI;

abstract class OptionsKitRow
{
    protected OptionsKitMenu menu;
    protected OptionsKitTheme theme;
    protected RectTransform control;
    public RectTransform rect;
    public TextMeshProUGUI label;
    public float top;
    public float height;
    // below 0 while waiting its turn to arrive, 1 once it's in place
    public float appear = 1f;
    public int appearDirection;
    CanvasGroup group;
    Vector2 labelHome;
    float selectedAmount;
    OptionsKitSpring pop;
    OptionsKitSpring punch;
    bool waving;

    public virtual string Key => null;
    protected abstract string Label { get; }
    public virtual Vector3 BurstPoint => control.position;
    public virtual int BurstCount(int confetti) => Mathf.Max(1, confetti / 2);

    public void Build(OptionsKitMenu owner, RectTransform parent)
    {
        menu = owner;
        theme = owner.Theme;
        height = theme.rowHeight;
        rect = OptionsKitGraphics.Rect("Row", parent);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, height);
        group = rect.gameObject.AddComponent<CanvasGroup>();

        label = OptionsKitGraphics.Text(rect, "Label", theme, theme.LabelSize, theme.text, TextAlignmentOptions.Left);
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.offsetMin = new Vector2(24f + (theme.cursor ? 34f : 0f), 0f);
        labelRect.offsetMax = new Vector2(-(OptionsKitMenu.ControlWidth + 40f), 0f);
        labelHome = labelRect.anchoredPosition;
        label.text = Label;

        control = OptionsKitGraphics.Rect("Control", rect);
        control.anchorMin = new Vector2(1f, 0f);
        control.anchorMax = new Vector2(1f, 1f);
        control.pivot = new Vector2(1f, 0.5f);
        control.sizeDelta = new Vector2(OptionsKitMenu.ControlWidth, 0f);
        control.anchoredPosition = new Vector2(-24f, 0f);

        BuildControl();
        Refresh(true);
    }

    protected virtual void BuildControl() { }
    public virtual void Refresh(bool force) { }

    public void Animate(float dt, bool selected, float time)
    {
        float speed = theme.speed;
        if (appear < 1f) appear = Mathf.Min(1f, appear + dt * speed / 0.24f);
        float arrived = Mathf.Clamp01(appear);
        group.alpha = Mathf.Clamp01(arrived * 1.5f);
        float x = (1f - OptionsKitGraphics.EaseBack(arrived, theme.bounce)) * 48f * appearDirection;
        rect.anchoredPosition = new Vector2(x, -top);

        selectedAmount = OptionsKitGraphics.Damp(selectedAmount, selected ? 1f : 0f, 18f * speed, dt);
        var color = Color.Lerp(theme.text, theme.selectedText, selectedAmount);
        if (label.color != color) label.color = color;

        pop.Update(selected ? 1f : 0f, 3.5f * speed, theme.bounce, dt);
        label.rectTransform.anchoredPosition = labelHome + new Vector2(pop.value * (theme.cursor ? 10f : 0f), 0f);
        label.rectTransform.localScale = Vector3.one * (1f + pop.value * 0.08f * theme.bounce);

        // set after the colour, which would otherwise rebuild the text and undo the wave
        if (theme.wave > 0f && selected)
        {
            OptionsKitGraphics.Wave(label, theme.wave * theme.LabelSize * 0.16f, time);
            waving = true;
        }
        else if (waving)
        {
            waving = false;
            label.ForceMeshUpdate();
        }

        punch.Update(0f, 4f * speed, theme.bounce, dt);
        control.localScale = Vector3.one * (1f + punch.value);
        AnimateControl(dt, selectedAmount);
    }

    // A quick bump when the value changes
    public void Kick()
    {
        punch.velocity += 3f;
    }

    protected virtual void AnimateControl(float dt, float selected) { }
    public virtual bool Step(int direction) => false;
    public virtual bool Submit() => false;
    public virtual bool PointerDown(Vector2 screen) => Submit();
    public virtual bool PointerDrag(Vector2 screen) => false;
    public virtual void PointerUp() { }

    protected TextMeshProUGUI ValueText(string name, TextAlignmentOptions alignment)
    {
        var text = OptionsKitGraphics.Text(control, name, theme, theme.LabelSize * 0.9f, theme.textDim, alignment);
        text.richText = false;
        return text;
    }

    // Squashes along one axis and stretches along the other as it moves, more with more bounce
    protected Vector3 Squash(float velocity, float amount)
    {
        float s = Mathf.Clamp(Mathf.Abs(velocity) * amount * theme.bounce, 0f, 0.4f);
        return new Vector3(1f + s, 1f - s * 0.7f, 1f);
    }
}

abstract class OptionsKitSettingRow : OptionsKitRow
{
    public readonly OptionsKitSetting setting;
    protected OptionsKitSettingRow(OptionsKitSetting setting) { this.setting = setting; }
    public override string Key => setting.key;
    protected override string Label => setting.label;
}

class OptionsKitSliderRow : OptionsKitSettingRow
{
    const float ValueWidth = 96f;
    RectTransform track;
    RectTransform fill;
    RectTransform knob;
    TextMeshProUGUI value;
    OptionsKitSpring shown;
    bool dragging;

    public OptionsKitSliderRow(OptionsKitSetting setting) : base(setting) { }

    public override Vector3 BurstPoint => knob.position;
    public override int BurstCount(int confetti) => Mathf.Max(1, confetti / 2);

    protected override void BuildControl()
    {
        bool round = theme.Round;
        float thickness = round ? 8f : 10f;
        track = OptionsKitGraphics.Box(control, "Track", theme.track, round ? thickness * 0.5f : 0f).rectTransform;
        track.anchorMin = new Vector2(0f, 0.5f);
        track.anchorMax = new Vector2(1f, 0.5f);
        track.pivot = new Vector2(0f, 0.5f);
        track.offsetMin = new Vector2(14f, -thickness * 0.5f);
        track.offsetMax = new Vector2(-(ValueWidth + 22f), thickness * 0.5f);

        fill = OptionsKitGraphics.Box(track, "Fill", theme.accent, round ? thickness * 0.5f : 0f).rectTransform;
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.sizeDelta = Vector2.zero;

        knob = OptionsKitGraphics.Box(track, "Knob", theme.knob, round ? 11f : 0f).rectTransform;
        OptionsKitGraphics.Place(knob, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, round ? new Vector2(22f, 22f) : new Vector2(14f, 28f));

        value = ValueText("Value", TextAlignmentOptions.Right);
        value.rectTransform.anchorMin = new Vector2(1f, 0f);
        value.rectTransform.anchorMax = new Vector2(1f, 1f);
        value.rectTransform.pivot = new Vector2(1f, 0.5f);
        value.rectTransform.sizeDelta = new Vector2(ValueWidth, 0f);
        value.rectTransform.anchoredPosition = Vector2.zero;
    }

    public override void Refresh(bool force)
    {
        var text = setting.Display();
        if (force || value.text != text) value.text = text;
        if (force) shown.Snap(setting.Normalized);
    }

    protected override void AnimateControl(float dt, float selected)
    {
        shown.Update(setting.Normalized, 5f * theme.speed, theme.bounce * 0.8f, dt);
        float width = track.rect.width;
        float at = Mathf.Clamp01(shown.value);
        fill.sizeDelta = new Vector2(width * at, 0f);
        knob.anchoredPosition = new Vector2(width * shown.value, 0f);
        float grow = 1f + 0.15f * selected + (dragging ? 0.1f : 0f);
        knob.localScale = Squash(shown.velocity, 0.12f) * grow;
        value.color = Color.Lerp(theme.textDim, theme.text, selected);
    }

    public override bool Step(int direction) => setting.Step(direction);

    public override bool PointerDown(Vector2 screen)
    {
        if (!menu.Hit(control, screen)) return false;
        dragging = true;
        return SetFromPointer(screen);
    }

    public override bool PointerDrag(Vector2 screen) => dragging && SetFromPointer(screen);

    public override void PointerUp()
    {
        dragging = false;
    }

    bool SetFromPointer(Vector2 screen)
    {
        if (!menu.Local(track, screen, out var local)) return false;
        float before = setting.Value;
        setting.Set(Mathf.Lerp(setting.min, setting.max, Mathf.InverseLerp(track.rect.xMin, track.rect.xMax, local.x)));
        return !Mathf.Approximately(before, setting.Value);
    }
}

class OptionsKitToggleRow : OptionsKitSettingRow
{
    static readonly Vector2 SwitchSize = new Vector2(60f, 32f);
    Image track;
    RectTransform knob;
    TextMeshProUGUI state;
    OptionsKitSpring shown;

    public OptionsKitToggleRow(OptionsKitSetting setting) : base(setting) { }

    public override Vector3 BurstPoint => knob.position;
    public override int BurstCount(int confetti) => setting.Bool ? confetti : Mathf.Max(1, confetti / 4);

    protected override void BuildControl()
    {
        bool round = theme.Round;
        track = OptionsKitGraphics.Box(control, "Switch", theme.track, round ? SwitchSize.y * 0.5f : 0f);
        OptionsKitGraphics.Place(track.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, SwitchSize);
        knob = OptionsKitGraphics.Box(track.rectTransform, "Knob", theme.knob, round ? 12f : 0f).rectTransform;
        OptionsKitGraphics.Place(knob, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16f, 0f), new Vector2(24f, 24f));

        state = ValueText("State", TextAlignmentOptions.Right);
        state.rectTransform.anchorMin = new Vector2(1f, 0f);
        state.rectTransform.anchorMax = new Vector2(1f, 1f);
        state.rectTransform.pivot = new Vector2(1f, 0.5f);
        state.rectTransform.sizeDelta = new Vector2(160f, 0f);
        state.rectTransform.anchoredPosition = new Vector2(-(SwitchSize.x + 18f), 0f);
    }

    public override void Refresh(bool force)
    {
        var text = setting.Display();
        if (force || state.text != text) state.text = text;
        if (force) shown.Snap(setting.Bool ? 1f : 0f);
    }

    protected override void AnimateControl(float dt, float selected)
    {
        shown.Update(setting.Bool ? 1f : 0f, 4.5f * theme.speed, theme.bounce, dt);
        knob.anchoredPosition = new Vector2(Mathf.LerpUnclamped(16f, SwitchSize.x - 16f, shown.value), 0f);
        knob.localScale = Squash(shown.velocity, 0.06f);
        track.color = Color.Lerp(theme.track, theme.accent, Mathf.Clamp01(shown.value));
        state.color = Color.Lerp(theme.textDim, theme.text, selected);
    }

    // right turns it on, left turns it off
    public override bool Step(int direction)
    {
        bool before = setting.Bool;
        setting.Set(direction > 0);
        return before != setting.Bool;
    }

    public override bool Submit() => setting.Step(1);
}

class OptionsKitChoiceRow : OptionsKitSettingRow
{
    TextMeshProUGUI value;
    TextMeshProUGUI left;
    TextMeshProUGUI right;
    OptionsKitSpring nudge;
    int direction;

    public OptionsKitChoiceRow(OptionsKitSetting setting) : base(setting) { }

    public override Vector3 BurstPoint => value.rectTransform.position;

    protected override void BuildControl()
    {
        left = ValueText("Previous", TextAlignmentOptions.Left);
        left.text = "<";
        Side(left.rectTransform, 0f);

        right = ValueText("Next", TextAlignmentOptions.Right);
        right.text = ">";
        Side(right.rectTransform, 1f);

        value = ValueText("Value", TextAlignmentOptions.Center);
        value.enableAutoSizing = true;
        value.fontSizeMax = theme.LabelSize * 0.9f;
        value.fontSizeMin = theme.LabelSize * 0.55f;
        OptionsKitGraphics.Stretch(value.rectTransform, 48f, 48f, 0f, 0f);
    }

    static void Side(RectTransform rect, float anchor)
    {
        rect.anchorMin = new Vector2(anchor, 0f);
        rect.anchorMax = new Vector2(anchor, 1f);
        rect.pivot = new Vector2(anchor, 0.5f);
        rect.sizeDelta = new Vector2(44f, 0f);
        rect.anchoredPosition = Vector2.zero;
    }

    public override void Refresh(bool force)
    {
        var text = setting.Display();
        if (force || value.text != text) value.text = text;
    }

    protected override void AnimateControl(float dt, float selected)
    {
        nudge.Update(0f, 4f * theme.speed, theme.bounce, dt);
        value.rectTransform.anchoredPosition = new Vector2(nudge.value * 14f * direction, 0f);
        value.color = Color.Lerp(theme.textDim, theme.text, selected);
        var arrow = new Color(theme.accent.r, theme.accent.g, theme.accent.b, Mathf.Lerp(0.25f, 1f, selected));
        left.color = arrow;
        right.color = arrow;
        left.rectTransform.anchoredPosition = new Vector2(direction < 0 ? -nudge.value * 8f : 0f, 0f);
        right.rectTransform.anchoredPosition = new Vector2(direction > 0 ? nudge.value * 8f : 0f, 0f);
    }

    public override bool Step(int step)
    {
        if (!setting.Step(step)) return false;
        nudge.Snap(1f);
        direction = step;
        return true;
    }

    public override bool Submit() => Step(1);

    public override bool PointerDown(Vector2 screen)
    {
        if (!menu.Local(control, screen, out var local)) return Step(1);
        return Step(local.x < control.rect.xMin + control.rect.width * 0.3f ? -1 : 1);
    }
}

#if OPTIONSKIT_INPUT_SYSTEM
class OptionsKitBindingRow : OptionsKitRow
{
    public readonly OptionsKitBinding binding;
    public bool listening;
    RectTransform key;
    Image frame;
    TextMeshProUGUI value;
    string shownText;
    float time;

    public OptionsKitBindingRow(OptionsKitBinding binding)
    {
        this.binding = binding;
    }

    public override string Key => binding.action.id + ":" + binding.index;
    protected override string Label => binding.label;
    public override Vector3 BurstPoint => key.position;
    public override int BurstCount(int confetti) => confetti;

    protected override void BuildControl()
    {
        // the frame sits behind the fill, so the fill is made solid or the frame colour would show through it
        var cap = Color.Lerp(theme.panelBottom, theme.track, theme.track.a);
        cap.a = 1f;
        var fill = OptionsKitGraphics.Framed(control, "Key", cap, theme.textDim, Mathf.Min(theme.radius, 8f), 2f, out frame);
        key = (RectTransform)fill.transform.parent;
        OptionsKitGraphics.Place(key, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(140f, 44f));
        value = OptionsKitGraphics.Text(key, "Text", theme, theme.LabelSize * 0.8f, theme.text, TextAlignmentOptions.Center);
        value.richText = false;
        OptionsKitGraphics.Stretch(value.rectTransform, 14f, 14f, 0f, 0f);
    }

    public override void Refresh(bool force)
    {
        var text = listening ? (menu.GamepadBindings ? "Press a button" : "Press a key") : binding.Display();
        if (!force && text == shownText) return;
        shownText = text;
        value.text = text;
        float width = Mathf.Clamp(value.GetPreferredValues(text).x + 40f, 120f, OptionsKitMenu.ControlWidth - 10f);
        key.sizeDelta = new Vector2(width, 44f);
    }

    protected override void AnimateControl(float dt, float selected)
    {
        time += dt;
        if (frame == null) return;
        if (listening)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 9f);
            frame.color = Color.Lerp(theme.accent, theme.textDim, pulse * 0.6f);
            value.color = Color.Lerp(theme.text, theme.accent, pulse);
            key.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 30f) * 3f * theme.bounce);
        }
        else
        {
            var dim = new Color(theme.textDim.r, theme.textDim.g, theme.textDim.b, 0.6f);
            frame.color = Color.Lerp(dim, theme.accent, selected);
            value.color = theme.text;
            key.localRotation = Quaternion.identity;
        }
    }

    public override bool Submit()
    {
        menu.BeginRebind(this);
        return true;
    }
}
#endif
