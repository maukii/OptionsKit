using UnityEngine;
using UnityEngine.UI;

// Loud and bouncy: scrolling stripes, rising bubbles and a jelly that squashes when it lands
public class OptionsKitDemoJuicy : OptionsKitDemoWorld
{
    const float Floor = -300f;
    const float Reach = 720f;
    static readonly Color Ink = new Color(0.16f, 0.06f, 0.31f);
    static readonly Color[] Tints =
    {
        new Color(1f, 0.42f, 0.66f),
        new Color(1f, 0.62f, 0.25f),
        new Color(0.55f, 0.9f, 0.3f),
        new Color(0.35f, 0.75f, 1f)
    };

    class Bubble
    {
        public RectTransform rect;
        public float x;
        public float y;
        public float speed;
        public float sway;
        public float phase;
    }

    OptionsKitDemo demo;
    RectTransform stage;
    RawImage stripes;
    readonly Bubble[] bubbles = new Bubble[16];
    RectTransform jelly;
    RectTransform body;
    Image skin;
    RectTransform shadow;
    RectTransform[] pupils;
    RectTransform[] eyes;
    RectTransform mouth;
    AudioClip boing;
    AudioClip bloop;
    float x;
    float height;
    float fall;
    float squash = 1f;
    float squashVelocity;
    float lean;
    float spin;
    float shake;
    float blink = 2f;
    float time;
    int tint;

    public override string Name => "Juicy";

    public override void Build(OptionsKitDemo owner)
    {
        demo = owner;
        root = new GameObject("Juicy World", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(owner.transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        stage = Rect("Stage", root.transform, Vector2.zero);
        stage.anchorMin = Vector2.zero;
        stage.anchorMax = Vector2.one;
        stage.sizeDelta = new Vector2(120f, 120f);

        stripes = new GameObject("Stripes", typeof(RectTransform)).AddComponent<RawImage>();
        stripes.transform.SetParent(stage, false);
        stripes.rectTransform.anchorMin = Vector2.zero;
        stripes.rectTransform.anchorMax = Vector2.one;
        stripes.rectTransform.sizeDelta = Vector2.zero;
        stripes.texture = StripeTexture();
        stripes.raycastTarget = false;

        var circle = CircleSprite();
        var bubble = BubbleSprite();
        var random = new System.Random(3);
        for (int i = 0; i < bubbles.Length; i++)
        {
            float size = 40f + (float)random.NextDouble() * 110f;
            var image = Image("Bubble", stage, bubble, new Color(1f, 1f, 1f, 0.55f), new Vector2(size, size));
            bubbles[i] = new Bubble
            {
                rect = image.rectTransform,
                x = ((float)random.NextDouble() - 0.5f) * 1900f,
                y = ((float)random.NextDouble() - 0.5f) * 1200f,
                speed = 50f + (float)random.NextDouble() * 90f,
                sway = 20f + (float)random.NextDouble() * 40f,
                phase = (float)random.NextDouble() * 6f
            };
        }

        shadow = Image("Shadow", stage, circle, new Color(Ink.r, Ink.g, Ink.b, 0.35f), new Vector2(300f, 56f)).rectTransform;
        jelly = Rect("Jelly", stage, Vector2.zero);
        body = Rect("Body", jelly, Vector2.zero);
        body.pivot = new Vector2(0.5f, 0f);
        Image("Outline", body, circle, Ink, new Vector2(272f, 236f)).rectTransform.anchoredPosition = new Vector2(0f, 110f);
        skin = Image("Skin", body, circle, Tints[0], new Vector2(250f, 214f));
        skin.rectTransform.anchoredPosition = new Vector2(0f, 110f);
        Image("Shine", body, circle, new Color(1f, 1f, 1f, 0.6f), new Vector2(64f, 36f)).rectTransform.anchoredPosition = new Vector2(-62f, 180f);
        eyes = new RectTransform[2];
        pupils = new RectTransform[2];
        for (int i = 0; i < 2; i++)
        {
            eyes[i] = Image("Eye", body, circle, Color.white, new Vector2(58f, 64f)).rectTransform;
            eyes[i].anchoredPosition = new Vector2(i == 0 ? -42f : 42f, 128f);
            pupils[i] = Image("Pupil", eyes[i], circle, Ink, new Vector2(28f, 32f)).rectTransform;
        }
        mouth = Image("Mouth", body, circle, Ink, new Vector2(34f, 16f)).rectTransform;
        mouth.anchoredPosition = new Vector2(0f, 76f);

        boing = OptionsKitDemo.Tone("Boing", 260f, 820f, 0.3f, false, 0.12f);
        bloop = OptionsKitDemo.Tone("Bloop", 320f, 110f, 0.16f, false, 0f);
    }

    public override void Poke()
    {
        // a little jiggle every time a setting changes
        squashVelocity += 3.5f;
        if (height <= 0f) fall = 4f;
    }

    public override void Tick(in OptionsKitDemoInput input, float dt)
    {
        time += dt;
        stripes.uvRect = new Rect(-time * 0.12f, time * 0.06f, 1920f / 160f, 1080f / 160f);
        foreach (var bubble in bubbles)
        {
            bubble.y += bubble.speed * dt;
            if (bubble.y > 640f) bubble.y = -640f;
            bubble.rect.anchoredPosition = new Vector2(bubble.x + Mathf.Sin(time * 1.3f + bubble.phase) * bubble.sway, bubble.y);
        }

        float speed = input.sprint ? 950f : 520f;
        x = Mathf.Clamp(x + input.move.x * speed * dt, -Reach, Reach);
        lean = Mathf.Lerp(lean, -input.move.x * 10f, 1f - Mathf.Exp(-10f * dt));

        if (input.jump && height <= 0f)
        {
            fall = 1500f;
            squashVelocity += 6f;
            demo.Play(boing);
            demo.Say("[ boing! ]");
        }
        if (input.attack && spin <= 0f) spin = 1f;
        if (input.interact)
        {
            tint = (tint + 1) % Tints.Length;
            squashVelocity -= 4f;
        }

        fall -= 4200f * dt;
        height += fall * dt;
        if (height <= 0f)
        {
            if (fall < -600f)
            {
                squashVelocity += fall * 0.006f;
                shake = 0.5f * demo.Shake;
                demo.Play(bloop);
            }
            height = 0f;
            fall = 0f;
        }
        // stretched while rising, squashed by landing
        float target = input.crouch ? 0.65f : 1f;
        if (height > 0f) target = 1f + Mathf.Clamp(fall / 3000f, -0.2f, 0.25f);
        OptionsKitDemo.Spring(ref squash, ref squashVelocity, target, 260f, 9f, dt);
        spin = Mathf.Max(0f, spin - dt * 2.5f);

        float stretch = Mathf.Clamp(squash, 0.45f, 1.7f);
        jelly.anchoredPosition = new Vector2(x, Floor + height);
        body.localScale = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f);
        body.localRotation = Quaternion.Euler(0f, 0f, lean + (spin > 0f ? (1f - spin) * 360f : 0f));
        skin.color = Color.Lerp(skin.color, Tints[tint], 1f - Mathf.Exp(-12f * dt));
        shadow.anchoredPosition = new Vector2(x, Floor + 4f);
        shadow.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(height / 500f));

        blink -= dt;
        if (blink < -0.12f) blink = 1.5f + Mathf.Repeat(time * 7.31f, 3f);
        foreach (var eye in eyes) eye.localScale = new Vector3(1f, blink < 0f ? 0.15f : 1f, 1f);
        var look = new Vector2(input.move.x * 12f, Mathf.Clamp(fall / 200f, -8f, 8f));
        foreach (var pupil in pupils) pupil.anchoredPosition = look;
        mouth.sizeDelta = height > 0f ? new Vector2(30f, 30f) : new Vector2(34f, 16f);

        shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
        stage.anchoredPosition = Random.insideUnitCircle * shake * 40f;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }

    static Image Image(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.rectTransform.sizeDelta = size;
        image.raycastTarget = false;
        return image;
    }

    static Texture2D StripeTexture()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Stripes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var pixels = new Color[size * size];
        var light = new Color(0.2f, 0.84f, 0.84f);
        var dark = new Color(0.12f, 0.72f, 0.78f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // four samples a pixel keep the diagonal edges smooth
                float on = 0f;
                for (int s = 0; s < 4; s++)
                    on += Mathf.Repeat((x + (s % 2) * 0.5f + y + (s / 2) * 0.5f) / size, 1f) < 0.5f ? 0.25f : 0f;
                pixels[y * size + x] = Color.Lerp(dark, light, on);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    static Sprite CircleSprite()
    {
        return Sprite(64, (dx, dy, r) => new Color(1f, 1f, 1f, Mathf.Clamp01(r - new Vector2(dx, dy).magnitude)));
    }

    static Sprite BubbleSprite()
    {
        return Sprite(64, (dx, dy, r) =>
        {
            float d = new Vector2(dx, dy).magnitude;
            float edge = Mathf.Clamp01(r - d);
            float rim = Mathf.Lerp(0.15f, 0.9f, Mathf.Pow(Mathf.Clamp01(d / r), 6f));
            float shine = Mathf.Clamp01(1f - new Vector2(dx + r * 0.38f, dy - r * 0.38f).magnitude / (r * 0.22f)) * 2f;
            return new Color(1f, 1f, 1f, edge * Mathf.Clamp01(rim + shine));
        });
    }

    static Sprite Sprite(int size, System.Func<float, float, float, Color> pixel)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = pixel(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f, r);
        texture.SetPixels(pixels);
        texture.Apply();
        return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }
}
