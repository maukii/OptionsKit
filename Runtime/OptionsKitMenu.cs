using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[AddComponentMenu("")]
public class OptionsKitMenu : MonoBehaviour
{
    internal const float ControlWidth = 420f;
    const float Padding = 56f;
    const float ListInset = 40f;
    const float FooterHeight = 100f;
    const float TabGap = 36f;
    const float RowGap = 4f;
    const int SortingOrder = 1000;

    static int lastTab;
    static OptionsKitTheme fallbackTheme;

    OptionsKitConfig config;
    OptionsKitTheme theme;
    Action onClose;

    CanvasGroup group;
    Image backdrop;
    // pixel mode: the menu draws into a small texture that a second canvas stretches over the screen
    Camera pixelCamera;
    RenderTexture pixels;
    GameObject screen;
    RawImage screenImage;
    Material screenMaterial;

    RectTransform card;
    RectTransform tabBar;
    RectTransform underline;
    RectTransform viewport;
    RectTransform content;
    RectTransform highlight;
    RectTransform cursor;
    RectTransform scrollTrack;
    RectTransform scrollThumb;
    TextMeshProUGUI hints;
    RectTransform back;
    Image backBox;
    TextMeshProUGUI backText;
    AudioSource sound;
    AudioSource changeSound;
    OptionsKitConfetti confetti;

    readonly List<string> tabs = new List<string>();
    readonly List<TextMeshProUGUI> tabLabels = new List<TextMeshProUGUI>();
    readonly List<OptionsKitRow> rows = new List<OptionsKitRow>();
    int tab;
    int selected = -1;
    float scroll;
    float scrollTarget;
    bool followSelection = true;
    OptionsKitSpring highlightY;
    OptionsKitSpring highlightHeight;
    OptionsKitSpring underlineX;
    OptionsKitSpring underlineWidth;
    OptionsKitSpring wobble;
    OptionsKitSpring pop;
    bool snapHighlight = true;
    float appear;
    float time;
    int heldX;
    int heldY;
    float repeatX;
    float repeatY;
    float ignoreUntil;
    bool waitForRelease = true;
    bool rebuildPending;
    OptionsKitRow dragging;
    string notice;
    float noticeUntil;
    float lastChangeSound;
    string footerState;
    string visibleKeys;
    bool finished;
    bool cursorVisible;
    CursorLockMode cursorLock;
    GameObject previousSelection;

    public bool Closing { get; private set; }
    public OptionsKitTheme Theme => theme;
    public string CurrentTab => tabs.Count > 0 ? tabs[Mathf.Clamp(tab, 0, tabs.Count - 1)] : "";
    public IReadOnlyList<string> Tabs => tabs;
    internal bool GamepadBindings { get; private set; }

#if OPTIONSKIT_INPUT_SYSTEM
    UnityEngine.InputSystem.InputActionRebindingExtensions.RebindingOperation rebinding;
    OptionsKitBindingRow pendingRebind;
    OptionsKitBindingRow listening;
#endif

    OptionsKitRow Current => selected >= 0 && selected < rows.Count ? rows[selected] : null;

    static OptionsKitTheme FallbackTheme
    {
        get
        {
            if (fallbackTheme == null)
            {
                fallbackTheme = OptionsKitTheme.Clean();
                fallbackTheme.hideFlags = HideFlags.DontSave;
            }
            return fallbackTheme;
        }
    }

    internal static OptionsKitMenu Create(OptionsKitConfig config, Action onClose)
    {
        var go = new GameObject("Options Kit Menu", typeof(RectTransform));
        int ui = LayerMask.NameToLayer("UI");
        if (ui >= 0) go.layer = ui;
        var menu = go.AddComponent<OptionsKitMenu>();
        menu.config = config;
        menu.theme = config.theme != null ? config.theme : FallbackTheme;
        menu.onClose = onClose;
        menu.Build();
        return menu;
    }

    // ------------------------------------------------------------------ building

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        group = gameObject.AddComponent<CanvasGroup>();
        var root = (RectTransform)transform;

        if (theme.pixelSize > 1)
        {
            BuildPixels(canvas);
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            gameObject.AddComponent<GraphicRaycaster>();
            backdrop = OptionsKitGraphics.Box(root, "Backdrop", theme.backdrop, 0f);
            OptionsKitGraphics.Stretch(backdrop.rectTransform);
            // catches clicks so they don't reach the game's own UI underneath
            backdrop.raycastTarget = true;
        }
        SetAlpha(0f);

        sound = gameObject.AddComponent<AudioSource>();
        changeSound = gameObject.AddComponent<AudioSource>();
        foreach (var source in new[] { sound, changeSound })
        {
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
            source.spatialBlend = 0f;
        }

        card = OptionsKitGraphics.Rect("Card", root);
        OptionsKitGraphics.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, theme.panelSize);
        if (theme.shadow.a > 0f) OptionsKitGraphics.Shadow(card, theme.shadow, theme.radius, theme.shadowSoftness, theme.shadowOffset);
        var panel = OptionsKitGraphics.Framed(card, "Panel", Color.white, theme.border, theme.radius, theme.borderWidth, out _);
        OptionsKitGraphics.Stretch((RectTransform)panel.transform.parent);
        var gradient = panel.gameObject.AddComponent<OptionsKitGradient>();
        gradient.top = theme.panel;
        gradient.bottom = theme.panelBottom;

        float y = 46f;
        var title = OptionsKitGraphics.Text(card, "Title", theme, theme.TitleSize, theme.text,
            theme.centerTitle ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
        title.fontStyle |= FontStyles.Bold;
        title.text = config.title;
        Strip(title.rectTransform, y, theme.TitleSize * 1.25f, Padding);
        y += theme.TitleSize * 1.25f + 14f;

        float tabHeight = theme.TabSize * 1.7f;
        tabBar = OptionsKitGraphics.Rect("Tabs", card);
        Strip(tabBar, y, tabHeight, Padding);
        underline = OptionsKitGraphics.Box(tabBar, "Underline", theme.accent, theme.Round ? 2f : 0f).rectTransform;
        underline.anchorMin = underline.anchorMax = Vector2.zero;
        underline.pivot = new Vector2(0.5f, 0f);
        underline.sizeDelta = new Vector2(0f, theme.Round ? 4f : 5f);
        y += tabHeight + 6f;

        var divider = OptionsKitGraphics.Box(card, "Divider", DividerColor, 0f).rectTransform;
        Strip(divider, y, LineWidth, Padding - 16f);
        y += 18f;

        viewport = OptionsKitGraphics.Rect("List", card);
        OptionsKitGraphics.Stretch(viewport, ListInset, ListInset, y, FooterHeight);
        // a stencil mask: unlike RectMask2D it still clips in the right place when the window tilts and wobbles
        viewport.gameObject.AddComponent<Image>().raycastTarget = false;
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        content = OptionsKitGraphics.Rect("Rows", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;

        highlight = OptionsKitGraphics.Box(content, "Highlight", theme.highlight, Mathf.Min(theme.radius, 12f)).rectTransform;
        highlight.anchorMin = new Vector2(0f, 1f);
        highlight.anchorMax = new Vector2(1f, 1f);
        highlight.pivot = new Vector2(0.5f, 0.5f);
        if (!theme.cursor)
        {
            var bar = OptionsKitGraphics.Box(highlight, "Accent", theme.accent, theme.Round ? 2f : 0f).rectTransform;
            bar.anchorMin = new Vector2(0f, 0.22f);
            bar.anchorMax = new Vector2(0f, 0.78f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.sizeDelta = new Vector2(4f, 0f);
            bar.anchoredPosition = Vector2.zero;
        }
        else
        {
            cursor = OptionsKitGraphics.Rect("Cursor", content);
            OptionsKitGraphics.Place(cursor, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(22f, 26f) * theme.textScale);
            var shade = OptionsKitGraphics.Box(cursor, "Shadow", new Color(0f, 0f, 0f, 0.6f), 0f);
            shade.sprite = OptionsKitGraphics.Arrow;
            OptionsKitGraphics.Stretch(shade.rectTransform, 3f, -3f, 3f, -3f);
            var arrow = OptionsKitGraphics.Box(cursor, "Arrow", theme.selectedText, 0f);
            arrow.sprite = OptionsKitGraphics.Arrow;
            OptionsKitGraphics.Stretch(arrow.rectTransform);
        }

        var dim = theme.textDim;
        scrollTrack = OptionsKitGraphics.Box(card, "Scrollbar", new Color(dim.r, dim.g, dim.b, 0.15f), theme.Round ? 2f : 0f).rectTransform;
        scrollTrack.anchorMin = new Vector2(1f, 0f);
        scrollTrack.anchorMax = new Vector2(1f, 1f);
        scrollTrack.pivot = new Vector2(1f, 0.5f);
        scrollTrack.offsetMin = new Vector2(-(ListInset - 18f) - 4f, FooterHeight);
        scrollTrack.offsetMax = new Vector2(-(ListInset - 18f), -y);
        scrollThumb = OptionsKitGraphics.Box(scrollTrack, "Thumb", new Color(dim.r, dim.g, dim.b, 0.6f), theme.Round ? 2f : 0f).rectTransform;
        scrollThumb.anchorMin = new Vector2(0f, 1f);
        scrollThumb.anchorMax = new Vector2(1f, 1f);
        scrollThumb.pivot = new Vector2(0.5f, 1f);

        var footerLine = OptionsKitGraphics.Box(card, "Footer Divider", DividerColor, 0f).rectTransform;
        footerLine.anchorMin = new Vector2(0f, 0f);
        footerLine.anchorMax = new Vector2(1f, 0f);
        footerLine.pivot = new Vector2(0.5f, 0f);
        footerLine.offsetMin = new Vector2(Padding - 16f, FooterHeight - 8f);
        footerLine.offsetMax = new Vector2(-(Padding - 16f), FooterHeight - 8f + LineWidth);

        var footer = OptionsKitGraphics.Rect("Footer", card);
        footer.anchorMin = new Vector2(0f, 0f);
        footer.anchorMax = new Vector2(1f, 0f);
        footer.pivot = new Vector2(0.5f, 0f);
        footer.offsetMin = new Vector2(Padding, 28f);
        footer.offsetMax = new Vector2(-Padding, 28f + 46f);
        hints = OptionsKitGraphics.Text(footer, "Hints", theme, theme.HintSize, theme.textDim, TextAlignmentOptions.Left);
        OptionsKitGraphics.Stretch(hints.rectTransform, 0f, 260f, 0f, 0f);
        back = OptionsKitGraphics.Rect("Back", footer);
        OptionsKitGraphics.Place(back, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(120f, 42f));
        backBox = OptionsKitGraphics.Box(back, "Box", theme.highlight, Mathf.Min(theme.radius, 8f));
        OptionsKitGraphics.Stretch(backBox.rectTransform);
        backText = OptionsKitGraphics.Text(back, "Text", theme, theme.HintSize, theme.textDim, TextAlignmentOptions.Center);
        OptionsKitGraphics.Stretch(backText.rectTransform);

        var effects = OptionsKitGraphics.Rect("Confetti", card);
        OptionsKitGraphics.Stretch(effects);
        confetti = new OptionsKitConfetti(effects, theme);

        pop.Snap(theme.opening == OptionsKitOpening.Pop ? 0.55f : 1f);
        wobble.velocity = theme.opening == OptionsKitOpening.Pop ? 70f * theme.bounce : 0f;
        card.localRotation = Quaternion.Euler(0f, 0f, theme.tilt);

        GamepadBindings = OptionsKitInput.UsingGamepad;
        BuildTabs();
        tab = Mathf.Clamp(lastTab, 0, Mathf.Max(0, tabs.Count - 1));
        ShowTab(tab, 0, true);
        UpdateFooter(true);

        cursorVisible = Cursor.visible;
        cursorLock = Cursor.lockState;
        var events = EventSystem.current;
        if (events != null)
        {
            previousSelection = events.currentSelectedGameObject;
            events.SetSelectedGameObject(null);
        }
        Play(OptionsKitCue.Confirm, null);
    }

    void BuildPixels(Canvas canvas)
    {
        var cameraObject = new GameObject("Options Kit Camera");
        // far from the game's own objects so nothing else lands in its view
        cameraObject.transform.position = new Vector3(0f, 2000f, 0f);
        pixelCamera = cameraObject.AddComponent<Camera>();
        pixelCamera.orthographic = true;
        pixelCamera.orthographicSize = 1f;
        pixelCamera.nearClipPlane = 0.01f;
        pixelCamera.farClipPlane = 4f;
        pixelCamera.clearFlags = CameraClearFlags.SolidColor;
        pixelCamera.backgroundColor = Color.clear;
        pixelCamera.cullingMask = 1 << gameObject.layer;
        pixelCamera.depth = -50f;
        pixelCamera.allowHDR = false;
        pixelCamera.allowMSAA = false;
        pixelCamera.useOcclusionCulling = false;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = pixelCamera;
        canvas.planeDistance = 1f;

        screen = new GameObject("Options Kit Screen", typeof(RectTransform));
        screen.layer = gameObject.layer;
        var screenCanvas = screen.AddComponent<Canvas>();
        screenCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        screenCanvas.sortingOrder = SortingOrder;
        screen.AddComponent<GraphicRaycaster>();
        var screenRect = (RectTransform)screen.transform;
        backdrop = OptionsKitGraphics.Box(screenRect, "Backdrop", theme.backdrop, 0f);
        OptionsKitGraphics.Stretch(backdrop.rectTransform);
        backdrop.raycastTarget = true;
        screenImage = OptionsKitGraphics.Rect("Pixels", screenRect).gameObject.AddComponent<RawImage>();
        OptionsKitGraphics.Stretch(screenImage.rectTransform);
        screenImage.raycastTarget = false;
        var shader = Resources.Load<Shader>("OptionsKitPixels");
        if (shader != null)
        {
            screenMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
            screenMaterial.SetFloat("_Dither", theme.dither ? 1f : 0f);
            screenImage.material = screenMaterial;
        }
        ResizePixels();
    }

    void ResizePixels()
    {
        if (pixelCamera == null) return;
        int width = Mathf.Max(1, Screen.width / theme.pixelSize);
        int height = Mathf.Max(1, Screen.height / theme.pixelSize);
        if (pixels != null && pixels.width == width && pixels.height == height) return;
        if (pixels != null)
        {
            pixelCamera.targetTexture = null;
            pixels.Release();
            Destroy(pixels);
        }
        pixels = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "Options Kit Pixels",
            filterMode = FilterMode.Point,
            hideFlags = HideFlags.DontSave
        };
        pixels.Create();
        pixelCamera.targetTexture = pixels;
        screenImage.texture = pixels;
    }

    void SetAlpha(float alpha)
    {
        if (screen != null)
        {
            screenImage.color = new Color(1f, 1f, 1f, alpha);
            backdrop.color = new Color(theme.backdrop.r, theme.backdrop.g, theme.backdrop.b, theme.backdrop.a * alpha);
        }
        else
        {
            group.alpha = alpha;
        }
    }

    // Screen points in the menu's own pixels, smaller than the screen's in pixel mode
    Vector2 ToCanvas(Vector2 point)
    {
        if (pixels == null) return point;
        return new Vector2(point.x * pixels.width / Screen.width, point.y * pixels.height / Screen.height);
    }

    internal bool Hit(RectTransform rect, Vector2 point)
    {
        return rect != null && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, ToCanvas(point), pixelCamera);
    }

    internal bool Local(RectTransform rect, Vector2 point, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, ToCanvas(point), pixelCamera, out local);
    }

    // thin lines break up on a tilted window, so they follow the border
    float LineWidth => Mathf.Max(1f, Mathf.Round(theme.borderWidth * 0.5f));

    Color DividerColor => new Color(theme.border.r, theme.border.g, theme.border.b, Mathf.Min(theme.border.a, 0.35f));

    static void Strip(RectTransform rect, float top, float height, float inset)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(inset, -(top + height));
        rect.offsetMax = new Vector2(-inset, -top);
    }

    void BuildTabs()
    {
        tabs.Clear();
        AddTab(OptionsKit.AudioTab);
        AddTab(OptionsKit.DisplayTab);
        AddTab(OptionsKit.ControlsTab);
        foreach (var setting in OptionsKit.Settings) AddTab(setting.tab);

        foreach (var label in tabLabels) Destroy(label.gameObject);
        tabLabels.Clear();
        float x = 0f;
        foreach (var name in tabs)
        {
            var label = OptionsKitGraphics.Text(tabBar, name, theme, theme.TabSize, theme.textDim, TextAlignmentOptions.Center);
            label.text = name;
            float width = label.GetPreferredValues(name).x + 12f;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = new Vector2(x, 0f);
            x += width + TabGap;
            tabLabels.Add(label);
        }
        if (theme.centerTitle && tabLabels.Count > 0)
        {
            float shift = (theme.panelSize.x - Padding * 2f - (x - TabGap)) * 0.5f;
            foreach (var label in tabLabels) label.rectTransform.anchoredPosition += new Vector2(shift, 0f);
        }
        if (tabLabels.Count > 0)
        {
            var first = tabLabels[Mathf.Clamp(tab, 0, tabLabels.Count - 1)].rectTransform;
            underlineX.Snap(first.anchoredPosition.x + first.sizeDelta.x * 0.5f);
            underlineWidth.Snap(first.sizeDelta.x - 12f);
        }
    }

    void AddTab(string name)
    {
        if (!string.IsNullOrWhiteSpace(name) && !tabs.Contains(name) && HasContent(name)) tabs.Add(name);
    }

    bool RebindingOn
    {
        get
        {
#if OPTIONSKIT_INPUT_SYSTEM
            return config.rebinding && OptionsKitBindings.Asset != null;
#else
            return false;
#endif
        }
    }

    bool HasContent(string name)
    {
        if (OptionsKit.Settings.Any(s => s.tab == name)) return true;
        return name == OptionsKit.ControlsTab && RebindingOn;
    }

    void ShowTab(int index, int direction, bool arrive)
    {
        CancelRebind();
        tab = tabs.Count == 0 ? 0 : (index % tabs.Count + tabs.Count) % tabs.Count;
        lastTab = tab;
        BuildRows(null, arrive, direction);
        scroll = 0f;
        scrollTarget = 0f;
        followSelection = true;
    }

    // Shows a tab by name, for opening straight to the controls from a pause menu for example
    public void ShowTab(string name)
    {
        int index = tabs.IndexOf(name);
        if (index >= 0 && index != tab) ShowTab(index, index > tab ? 1 : -1, true);
    }

    public void Rebuild()
    {
        if (finished) return;
        string current = CurrentTab;
        string key = Current?.Key;
        BuildTabs();
        int index = tabs.IndexOf(current);
        tab = index >= 0 ? index : Mathf.Clamp(tab, 0, Mathf.Max(0, tabs.Count - 1));
        BuildRows(key, false, 0);
    }

    void BuildRows(string keep, bool arrive, int direction)
    {
        foreach (var row in rows) Destroy(row.rect.gameObject);
        rows.Clear();
        dragging = null;
        string name = CurrentTab;

        foreach (var setting in OptionsKit.Settings)
        {
            if (setting.tab != name || !setting.Visible) continue;
            setting.RefreshChoices();
            switch (setting.kind)
            {
                case OptionsKitKind.Slider: rows.Add(new OptionsKitSliderRow(setting)); break;
                case OptionsKitKind.Toggle: rows.Add(new OptionsKitToggleRow(setting)); break;
                default: rows.Add(new OptionsKitChoiceRow(setting)); break;
            }
        }
#if OPTIONSKIT_INPUT_SYSTEM
        if (name == OptionsKit.ControlsTab && RebindingOn)
            foreach (var binding in OptionsKitBindings.List(GamepadBindings)) rows.Add(new OptionsKitBindingRow(binding));
#endif

        float y = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            row.Build(this, content);
            row.top = y;
            row.rect.anchoredPosition = new Vector2(0f, -y);
            y += row.height + RowGap;
            if (arrive && (direction != 0 || theme.stagger > 0f))
            {
                row.appear = -i * theme.stagger / 0.24f * theme.speed;
                row.appearDirection = direction != 0 ? direction : 1;
            }
        }
        content.sizeDelta = new Vector2(0f, Mathf.Max(0f, y - RowGap));
        highlight.SetAsFirstSibling();
        if (cursor != null) cursor.SetAsLastSibling();

        selected = -1;
        if (keep != null) selected = rows.FindIndex(r => r.Key == keep);
        if (selected < 0 && rows.Count > 0) selected = 0;
        snapHighlight = true;
        visibleKeys = VisibleKeys();
    }

    string VisibleKeys()
    {
        string name = CurrentTab;
        return string.Join("|", OptionsKit.Settings.Where(s => s.tab == name && s.Visible).Select(s => s.key));
    }

    // ------------------------------------------------------------------ every frame

    void Update()
    {
        if (finished) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        time += dt;

        float duration = theme.opening == OptionsKitOpening.Unfold ? 0.32f : 0.22f;
        appear = Mathf.MoveTowards(appear, Closing ? 0f : 1f, dt * theme.speed / duration);
        Open(dt);
        if (Closing && appear <= 0f)
        {
            Finish();
            return;
        }

        if (!Closing) HandleInput(dt);
        if (rebuildPending)
        {
            rebuildPending = false;
            BuildRows(Current?.Key, false, 0);
        }
        Animate(dt);
        confetti.Update(dt);
        UpdateFooter(false);
    }

    void Open(float dt)
    {
        float eased = OptionsKitGraphics.Ease(appear);
        switch (theme.opening)
        {
            case OptionsKitOpening.Pop:
                SetAlpha(Mathf.Clamp01(appear * 3f));
                pop.Update(Closing ? 0.6f : 1f, 3f * theme.speed, theme.bounce, dt);
                card.localScale = Vector3.one * pop.value;
                break;
            case OptionsKitOpening.Unfold:
                // a line opens out sideways, then the window opens downwards from it
                SetAlpha(Mathf.Clamp01(appear * 4f));
                float wide = OptionsKitGraphics.Ease(Mathf.Clamp01(appear * 2f));
                float tall = OptionsKitGraphics.Ease(Mathf.Clamp01(appear * 2f - 1f));
                card.localScale = new Vector3(Mathf.Max(0.02f, wide), Mathf.Max(0.02f, tall), 1f);
                break;
            default:
                SetAlpha(eased);
                card.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, eased);
                break;
        }
        wobble.Update(0f, 2.2f * theme.speed, theme.bounce, dt);
        card.localRotation = Quaternion.Euler(0f, 0f, theme.tilt + wobble.value);
    }

    void LateUpdate()
    {
        if (finished) return;
        ResizePixels();
        if (Closing) return;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        // the game's own UI keeps no selection while the menu is up, so Enter can't press a button behind it
        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
    }

    void HandleInput(float dt)
    {
        var input = OptionsKitInput.Read();
#if OPTIONSKIT_INPUT_SYSTEM
        if (pendingRebind != null)
        {
            if (!OptionsKitInput.AnythingHeld()) StartRebind();
            return;
        }
        if (listening != null)
        {
            if (OptionsKitInput.GamepadCancel()) rebinding?.Cancel();
            return;
        }
        // the list follows whichever device was used last
        if (CurrentTab == OptionsKit.ControlsTab && RebindingOn && OptionsKitInput.UsingGamepad != GamepadBindings)
        {
            GamepadBindings = OptionsKitInput.UsingGamepad;
            rebuildPending = true;
        }
#endif
        if (waitForRelease)
        {
            if (OptionsKitInput.AnythingHeld()) return;
            waitForRelease = false;
        }
        if (Time.unscaledTime < ignoreUntil) return;

        Pointer(input);
        if (finished || Closing) return;
        Keys(input, dt);
    }

    void Keys(in OptionsKitInputState input, float dt)
    {
        int y = Repeat(input.y, ref heldY, ref repeatY, dt);
        int x = Repeat(input.x, ref heldX, ref repeatX, dt);
        if (y != 0) Move(-y);
        var row = Current;
        if (x != 0 && row != null && row.Step(x)) Changed(row);
        if (input.submit && row != null && row.Submit())
        {
            if (row is OptionsKitSettingRow) Changed(row);
            else Play(OptionsKitCue.Confirm, null);
        }
        if (input.previousTab) SwitchTab(-1);
        if (input.nextTab) SwitchTab(1);
        if (input.cancel) Close();
    }

    static int Repeat(int direction, ref int held, ref float timer, float dt)
    {
        if (direction == 0)
        {
            held = 0;
            return 0;
        }
        if (direction != held)
        {
            held = direction;
            timer = 0.35f;
            return direction;
        }
        timer -= dt;
        if (timer > 0f) return 0;
        timer = 0.06f;
        return direction;
    }

    void Move(int direction)
    {
        if (rows.Count == 0) return;
        followSelection = true;
        int next = ((selected + direction) % rows.Count + rows.Count) % rows.Count;
        if (next == selected) return;
        selected = next;
        Play(OptionsKitCue.Move, null);
    }

    void SwitchTab(int direction)
    {
        if (tabs.Count < 2) return;
        ShowTab(tab + direction, direction, true);
        wobble.velocity -= direction * 45f * theme.bounce;
        Play(OptionsKitCue.Move, null);
    }

    void Changed(OptionsKitRow row)
    {
        Play(OptionsKitCue.Change, row);
        row.Kick();
        if (theme.confetti > 0) confetti.Burst(row.BurstPoint, row.BurstCount(theme.confetti));
        if (VisibleKeys() != visibleKeys) rebuildPending = true;
    }

    void Pointer(in OptionsKitInputState input)
    {
        var point = input.pointer;
        bool overList = Hit(viewport, point);
        if ((input.pointerMoved || input.pointerDown) && overList && dragging == null)
        {
            int hovered = RowAt(point);
            if (hovered >= 0) selected = hovered;
        }

        if (input.pointerDown)
        {
            for (int i = 0; i < tabLabels.Count; i++)
            {
                if (!Hit(tabLabels[i].rectTransform, point)) continue;
                if (i != tab)
                {
                    ShowTab(i, i > tab ? 1 : -1, true);
                    wobble.velocity -= (i > tab ? 1 : -1) * 45f * theme.bounce;
                    Play(OptionsKitCue.Move, null);
                }
                return;
            }
            if (Hit(back, point))
            {
                Close();
                return;
            }
            if (overList)
            {
                int at = RowAt(point);
                if (at >= 0)
                {
                    dragging = rows[at];
                    if (dragging.PointerDown(point))
                    {
                        if (dragging is OptionsKitSettingRow) Changed(dragging);
                        else Play(OptionsKitCue.Confirm, null);
                    }
                }
            }
        }
        else if (input.pointerHeld && dragging != null)
        {
            if (dragging.PointerDrag(point)) Changed(dragging);
        }

        if (input.pointerUp && dragging != null)
        {
            dragging.PointerUp();
            dragging = null;
        }

        if (Mathf.Abs(input.scroll) > 0.01f && overList)
        {
            followSelection = false;
            scrollTarget -= Mathf.Sign(input.scroll) * (theme.rowHeight + RowGap) * 1.5f;
        }
    }

    int RowAt(Vector2 point)
    {
        for (int i = 0; i < rows.Count; i++)
            if (Hit(rows[i].rect, point)) return i;
        return -1;
    }

    void ShowNotice(string message)
    {
        notice = message;
        noticeUntil = Time.unscaledTime + 2.2f;
    }

    void Animate(float dt)
    {
        float speed = theme.speed;
        float fast = 1f - Mathf.Exp(-20f * speed * dt);
        for (int i = 0; i < tabLabels.Count; i++)
            tabLabels[i].color = Color.Lerp(tabLabels[i].color, i == tab ? theme.selectedText : theme.textDim, fast);
        underline.gameObject.SetActive(tabLabels.Count > 0);
        if (tabLabels.Count > 0)
        {
            var target = tabLabels[tab].rectTransform;
            underlineX.Update(target.anchoredPosition.x + target.sizeDelta.x * 0.5f, 4.5f * speed, theme.bounce, dt);
            underlineWidth.Update(target.sizeDelta.x - 12f, 4.5f * speed, theme.bounce, dt);
            // stretches as it travels
            float stretch = Mathf.Abs(underlineX.velocity) * 0.08f * theme.bounce;
            underline.anchoredPosition = new Vector2(underlineX.value, 0f);
            underline.sizeDelta = new Vector2(Mathf.Max(8f, underlineWidth.value + stretch), underline.sizeDelta.y);
        }

        float view = viewport.rect.height;
        float maxScroll = Mathf.Max(0f, content.sizeDelta.y - view);
        var current = Current;
        if (followSelection && current != null)
        {
            float margin = theme.rowHeight * 0.5f;
            if (current.top - margin < scrollTarget) scrollTarget = current.top - margin;
            if (current.top + current.height + margin > scrollTarget + view) scrollTarget = current.top + current.height + margin - view;
        }
        scrollTarget = Mathf.Clamp(scrollTarget, 0f, maxScroll);
        scroll = OptionsKitGraphics.Damp(scroll, scrollTarget, 18f * speed, dt);
        content.anchoredPosition = new Vector2(0f, scroll);

        bool scrollable = maxScroll > 1f;
        if (scrollTrack.gameObject.activeSelf != scrollable) scrollTrack.gameObject.SetActive(scrollable);
        if (scrollable)
        {
            float track = scrollTrack.rect.height;
            float thumb = Mathf.Max(30f, track * view / content.sizeDelta.y);
            scrollThumb.sizeDelta = new Vector2(0f, thumb);
            scrollThumb.anchoredPosition = new Vector2(0f, -(track - thumb) * (scroll / maxScroll));
        }

        if (highlight.gameObject.activeSelf != (current != null)) highlight.gameObject.SetActive(current != null);
        if (cursor != null && cursor.gameObject.activeSelf != (current != null)) cursor.gameObject.SetActive(current != null);
        if (current != null)
        {
            if (snapHighlight)
            {
                highlightY.Snap(current.top);
                highlightHeight.Snap(current.height);
                snapHighlight = false;
            }
            highlightY.Update(current.top, 5f * speed, theme.bounce, dt);
            highlightHeight.Update(current.height, 5f * speed, theme.bounce, dt);
            float middle = highlightY.value + highlightHeight.value * 0.5f;
            highlight.anchoredPosition = new Vector2(0f, -middle);
            highlight.sizeDelta = new Vector2(0f, highlightHeight.value);
            // like jelly, longer the way it moves and thinner the other way
            float stretch = Mathf.Clamp(Mathf.Abs(highlightY.velocity) * 0.0004f * theme.bounce, 0f, 0.35f);
            highlight.localScale = new Vector3(1f - stretch * 0.25f, 1f + stretch, 1f);
            if (cursor != null) cursor.anchoredPosition = new Vector2(4f + Mathf.Sin(time * 7f) * 4f, -middle);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].Refresh(false);
            rows[i].Animate(dt, i == selected, time);
        }

        var pointer = OptionsKitInput.UsingGamepad ? new Vector2(-1f, -1f) : PointerPosition();
        bool hovered = Hit(back, pointer);
        var box = hovered ? theme.highlight : new Color(theme.highlight.r, theme.highlight.g, theme.highlight.b, 0f);
        backBox.color = Color.Lerp(backBox.color, box, fast);
        backText.color = Color.Lerp(backText.color, hovered ? theme.text : theme.textDim, fast);
    }

    static Vector2 PointerPosition()
    {
#if OPTIONSKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#else
        return new Vector2(-1f, -1f);
#endif
    }

    void UpdateFooter(bool force)
    {
        bool pad = OptionsKitInput.UsingGamepad;
        bool showNotice = Time.unscaledTime < noticeUntil;
        string listeningFor = null;
#if OPTIONSKIT_INPUT_SYSTEM
        var waiting = listening ?? pendingRebind;
        if (waiting != null) listeningFor = waiting.binding.label;
#endif
        string state = $"{pad}|{showNotice}|{notice}|{listeningFor}|{GamepadBindings}|{tabs.Count}";
        if (!force && state == footerState) return;
        footerState = state;

        string Key(string key) => $"<color={OptionsKitGraphics.Hex(theme.text)}>{key}</color>";
        if (listeningFor != null)
            hints.text = GamepadBindings ? $"Press a button for {listeningFor}   {Key("Start")} Cancel" : $"Press a key for {listeningFor}   {Key("Esc")} Cancel";
        else if (showNotice)
            hints.text = $"<color={OptionsKitGraphics.Hex(theme.accent)}>{notice}</color>";
        else if (pad)
            hints.text = tabs.Count > 1 ? $"{Key("LB")} {Key("RB")} Tabs   {Key("A")} Select" : $"{Key("A")} Select";
        else
            hints.text = tabs.Count > 1 ? $"{Key("Q")} {Key("E")} Tabs   {Key("Enter")} Select" : $"{Key("Enter")} Select";

        string text = $"<color={OptionsKitGraphics.Hex(theme.textDim)}>{(pad ? "B" : "Esc")}</color>  Back";
        backText.text = text;
        back.sizeDelta = new Vector2(backText.GetPreferredValues(text).x + 32f, 42f);
    }

    void Play(OptionsKitCue cue, OptionsKitRow row)
    {
        var clip = OptionsKitSounds.Get(theme, cue);
        if (clip == null) return;
        if (cue != OptionsKitCue.Change)
        {
            sound.PlayOneShot(clip, theme.soundVolume);
            return;
        }
        if (Time.unscaledTime - lastChangeSound < 0.04f) return;
        lastChangeSound = Time.unscaledTime;
        // a slider's sound climbs with its value
        changeSound.pitch = row is OptionsKitSliderRow slider ? Mathf.Lerp(0.8f, 1.35f, slider.setting.Normalized) : 1f;
        changeSound.PlayOneShot(clip, theme.soundVolume);
    }

    // ------------------------------------------------------------------ rebinding

#if OPTIONSKIT_INPUT_SYSTEM
    internal void BeginRebind(OptionsKitBindingRow row)
    {
        CancelRebind();
        // waits until the key or click that picked the row is let go, so it isn't caught as the new key
        pendingRebind = row;
        row.listening = true;
        row.Refresh(true);
    }

    void StartRebind()
    {
        var row = pendingRebind;
        pendingRebind = null;
        listening = row;
        rebinding = OptionsKitBindings.Rebind(row.binding, GamepadBindings, (ok, swapped) => RebindDone(row, ok, swapped));
    }

    void RebindDone(OptionsKitBindingRow row, bool ok, string swapped)
    {
        row.listening = false;
        rebinding = null;
        if (listening == row) listening = null;
        waitForRelease = true;
        ignoreUntil = Time.unscaledTime + 0.15f;
        if (finished) return;
        if (ok && swapped != null) ShowNotice($"Swapped with {swapped}");
        if (ok)
        {
            Play(OptionsKitCue.Confirm, null);
            row.Kick();
            if (theme.confetti > 0 && row.rect != null) confetti.Burst(row.BurstPoint, row.BurstCount(theme.confetti));
        }
        else
        {
            Play(OptionsKitCue.Back, null);
        }
        foreach (var other in rows) other.Refresh(true);
    }

    void CancelRebind()
    {
        if (pendingRebind != null)
        {
            pendingRebind.listening = false;
            if (pendingRebind.rect != null) pendingRebind.Refresh(true);
            pendingRebind = null;
        }
        if (rebinding != null)
        {
            var operation = rebinding;
            rebinding = null;
            operation.Cancel();
        }
    }
#else
    void CancelRebind() { }
#endif

    // ------------------------------------------------------------------ closing

    public void Close()
    {
        if (Closing || finished) return;
        CancelRebind();
        Closing = true;
        group.blocksRaycasts = false;
        if (backdrop != null) backdrop.raycastTarget = false;
        Play(OptionsKitCue.Back, null);
    }

    internal void Finish()
    {
        if (finished) return;
        Restore();
        var callback = onClose;
        onClose = null;
        Destroy(gameObject);
        callback?.Invoke();
    }

    void Restore()
    {
        finished = true;
        CancelRebind();
        Cursor.visible = cursorVisible;
        Cursor.lockState = cursorLock;
        var events = EventSystem.current;
        if (events != null && previousSelection != null && previousSelection.activeInHierarchy) events.SetSelectedGameObject(previousSelection);
        if (pixelCamera != null) Destroy(pixelCamera.gameObject);
        if (screen != null) Destroy(screen);
        if (pixels != null)
        {
            pixels.Release();
            Destroy(pixels);
        }
        if (screenMaterial != null) Destroy(screenMaterial);
        PlayerPrefs.Save();
        OptionsKit.MenuClosed(this);
    }

    void OnDestroy()
    {
        if (!finished) Restore();
    }
}
