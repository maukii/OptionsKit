using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Rounded boxes, soft shadows, arrows and text, all made in code so the package needs no textures
static class OptionsKitGraphics
{
    const int Radius = 32;
    const int Feather = 32;

    static Sprite rounded;
    static Sprite soft;
    static Sprite arrow;

    public static Sprite Rounded
    {
        get
        {
            if (rounded == null) rounded = MakeBox(Radius, 0);
            return rounded;
        }
    }

    static Sprite Soft
    {
        get
        {
            if (soft == null) soft = MakeBox(Radius, Feather);
            return soft;
        }
    }

    // A triangle pointing right
    public static Sprite Arrow
    {
        get
        {
            if (arrow == null) arrow = MakeArrow(32);
            return arrow;
        }
    }

    static Texture2D NewTexture(int size, string name)
    {
        return new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }

    static Sprite MakeBox(int radius, int feather)
    {
        int edge = radius + feather;
        int size = edge * 2 + 2;
        var texture = NewTexture(size, feather > 0 ? "Options Kit Shadow" : "Options Kit Rounded");
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float cx = Mathf.Clamp(px, edge, size - edge);
                float cy = Mathf.Clamp(py, edge, size - edge);
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float alpha;
                if (feather > 0)
                {
                    // half strength on the box's own edge, fading out over the feather on both sides of it
                    float t = Mathf.Clamp01((edge - d) / (feather * 2f));
                    alpha = t * t * (3f - 2f * t);
                }
                else
                {
                    alpha = Mathf.Clamp01(radius - d + 0.5f);
                }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        return Finish(texture, pixels, new Vector4(edge, edge, edge, edge));
    }

    static Sprite MakeArrow(int size)
    {
        var texture = NewTexture(size, "Options Kit Arrow");
        var pixels = new Color32[size * size];
        var a = new Vector2(3f, 2f);
        var b = new Vector2(3f, size - 2f);
        var c = new Vector2(size - 3f, size * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                // distance inside all three edges, so the edges come out smooth
                float d = Mathf.Min(Edge(a, c, p), Mathf.Min(Edge(c, b, p), Edge(b, a, p)));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d + 0.5f) * 255f));
            }
        }
        return Finish(texture, pixels, Vector4.zero);
    }

    static float Edge(Vector2 from, Vector2 to, Vector2 p)
    {
        var direction = (to - from).normalized;
        return direction.x * (p.y - from.y) - direction.y * (p.x - from.x);
    }

    static Sprite Finish(Texture2D texture, Color32[] pixels, Vector4 border)
    {
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static Image Box(Transform parent, string name, Color color, float radius)
    {
        var image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        SetRadius(image, radius);
        return image;
    }

    public static void SetRadius(Image image, float radius)
    {
        if (radius < 0.5f)
        {
            image.sprite = null;
            image.type = Image.Type.Simple;
            return;
        }
        image.sprite = Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = Radius / radius;
    }

    // A box with a border: the border colour behind, the fill inset on top
    public static Image Framed(Transform parent, string name, Color fill, Color border, float radius, float width, out Image frame)
    {
        var root = Rect(name, parent);
        frame = null;
        if (width > 0f && border.a > 0f)
        {
            frame = Box(root, "Border", border, radius);
            Stretch(frame.rectTransform);
        }
        var inner = Box(root, "Fill", fill, Mathf.Max(0f, radius - width));
        float inset = frame != null ? width : 0f;
        Stretch(inner.rectTransform, inset, inset, inset, inset);
        return inner;
    }

    public static Image Shadow(Transform parent, Color color, float radius, float softness, Vector2 offset)
    {
        Image image;
        if (softness > 0.5f)
        {
            image = Rect("Shadow", parent).gameObject.AddComponent<Image>();
            image.sprite = Soft;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = (Radius + Feather) / Mathf.Max(1f, radius + softness);
            image.raycastTarget = false;
            image.color = color;
        }
        else
        {
            image = Box(parent, "Shadow", color, radius);
            softness = 0f;
        }
        var rect = image.rectTransform;
        Stretch(rect);
        rect.offsetMin = new Vector2(-softness + offset.x, -softness + offset.y);
        rect.offsetMax = new Vector2(softness + offset.x, softness + offset.y);
        return image;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, OptionsKitTheme theme, float size, Color color, TextAlignmentOptions alignment)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (theme.font != null) text.font = theme.font;
        // a material made for another font would draw the wrong letters
        if (theme.textMaterial != null && text.font != null && theme.textMaterial.mainTexture == text.font.atlasTexture)
            text.fontSharedMaterial = theme.textMaterial;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.characterSpacing = theme.letterSpacing;
        if (theme.uppercase) text.fontStyle |= FontStyles.UpperCase;
        text.raycastTarget = false;
        return text;
    }

    // Moves each letter up and down along a sine wave
    public static void Wave(TMP_Text text, float height, float time)
    {
        text.ForceMeshUpdate();
        var info = text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            var character = info.characterInfo[i];
            if (!character.isVisible) continue;
            var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
            float offset = Mathf.Sin(time * 9f - i * 0.6f) * height;
            for (int v = 0; v < 4; v++) vertices[character.vertexIndex + v].y += offset;
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    public static string Hex(Color color)
    {
        return "#" + ColorUtility.ToHtmlStringRGBA(color);
    }

    public static float Ease(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }

    // Eases out past the end and back, by more with more bounce
    public static float EaseBack(float t, float bounce)
    {
        t = Mathf.Clamp01(t);
        if (bounce <= 0f) return Ease(t);
        float s = 2.6f * bounce;
        float u = t - 1f;
        return 1f + (s + 1f) * u * u * u + s * u * u;
    }

    public static float Damp(float current, float target, float speed, float dt)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
    }
}

// A value that chases its target like a spring, overshooting more the more bounce it has
struct OptionsKitSpring
{
    public float value;
    public float velocity;

    public void Snap(float to)
    {
        value = to;
        velocity = 0f;
    }

    public void Update(float target, float frequency, float bounce, float dt)
    {
        float omega = frequency * 2f * Mathf.PI;
        float damping = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(bounce));
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 12);
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            float accel = -2f * damping * omega * velocity - omega * omega * (value - target);
            velocity += accel * h;
            value += velocity * h;
        }
    }
}
