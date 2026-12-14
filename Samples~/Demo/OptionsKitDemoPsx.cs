using UnityEngine;
using UnityEngine.UI;

// A small PS1 scene: drawn at 240 lines with wobbly vertices, warped textures and fog
public class OptionsKitDemoPsx : OptionsKitDemoWorld
{
    const int Lines = 240;
    const float Room = 8.5f;
    static readonly Color FogColor = new Color(0.16f, 0.12f, 0.26f);
    static readonly Color[] Tints =
    {
        Color.white,
        new Color(1f, 0.6f, 0.55f),
        new Color(0.6f, 0.85f, 1f),
        new Color(0.7f, 1f, 0.6f)
    };

    OptionsKitDemo demo;
    Shader shader;
    Camera camera;
    RenderTexture target;
    RawImage screen;
    Transform player;
    Transform body;
    Transform shadow;
    Material crate;
    AudioClip hop;
    AudioClip land;
    Vector3 position;
    float facing;
    float height;
    float fall;
    float squash = 1f;
    float squashVelocity;
    float spin;
    float orbit = 30f;
    float shake;
    int tint;

    public override string Name => "PSX";

    public override void Build(OptionsKitDemo owner)
    {
        demo = owner;
        shader = owner.PsxShader;
        root = new GameObject("PSX World");
        root.transform.SetParent(owner.transform, false);

        camera = new GameObject("PSX Camera").AddComponent<Camera>();
        camera.transform.SetParent(root.transform, false);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = FogColor;
        camera.fieldOfView = 55f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 60f;
        camera.cullingMask = ~(1 << 5);
        camera.allowMSAA = false;
        camera.allowHDR = false;

        // the low resolution picture, stretched over the screen behind everything else
        var canvas = new GameObject("PSX Screen", typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(root.transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;
        screen = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
        screen.transform.SetParent(canvas.transform, false);
        screen.rectTransform.anchorMin = Vector2.zero;
        screen.rectTransform.anchorMax = Vector2.one;
        screen.rectTransform.sizeDelta = Vector2.zero;
        screen.raycastTarget = false;
        Resize();

        var grass = Texture("Grass", (x, y) =>
        {
            float n = Hash(x, y);
            var color = Color.Lerp(new Color(0.24f, 0.4f, 0.22f), new Color(0.34f, 0.52f, 0.28f), n);
            return n > 0.93f ? new Color(0.5f, 0.6f, 0.3f) : color;
        });
        var stone = Texture("Stone", (x, y) =>
        {
            int row = y / 8;
            int column = (x + (row % 2) * 8) / 16;
            bool mortar = y % 8 == 0 || (x + (row % 2) * 8) % 16 == 0;
            float n = Hash(column, row) * 0.15f + Hash(x, y) * 0.08f;
            return mortar ? new Color(0.22f, 0.2f, 0.28f) : new Color(0.5f + n, 0.48f + n, 0.56f + n);
        });
        var wood = Texture("Crate", (x, y) =>
        {
            bool frame = x < 4 || x > 27 || y < 4 || y > 27 || Mathf.Abs(x - y) < 3;
            bool gap = y % 8 == 0;
            float n = Hash(x / 2, y) * 0.1f;
            if (frame) return new Color(0.45f + n, 0.28f + n, 0.14f);
            return gap ? new Color(0.22f, 0.13f, 0.07f) : new Color(0.66f + n, 0.46f + n, 0.25f + n);
        });
        var leaves = Texture("Leaves", (x, y) =>
        {
            float n = Hash(x / 2, y / 2);
            return Color.Lerp(new Color(0.12f, 0.3f, 0.2f), new Color(0.2f, 0.45f, 0.25f), n);
        });
        var blob = Texture("Shadow", (x, y) =>
        {
            float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
            return d < 13f ? new Color(0f, 0f, 0f, 1f) : Color.clear;
        });

        var ground = Shape(PrimitiveType.Plane, Material(grass, Color.white, new Vector2(24f, 24f)));
        ground.localScale = new Vector3(8f, 1f, 8f);

        var stoneMaterial = Material(stone, Color.white, new Vector2(1f, 3f));
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f * Mathf.Deg2Rad;
            var pillar = Shape(PrimitiveType.Cube, stoneMaterial);
            pillar.localPosition = new Vector3(Mathf.Sin(angle) * 11f, 2.5f, Mathf.Cos(angle) * 11f);
            pillar.localScale = new Vector3(1.4f, 5f, 1.4f);
            pillar.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
        }

        var random = new System.Random(7);
        var crateMaterial = Material(wood, Color.white, Vector2.one);
        for (int i = 0; i < 7; i++)
        {
            float angle = (float)random.NextDouble() * 360f * Mathf.Deg2Rad;
            float distance = 4f + (float)random.NextDouble() * 4.5f;
            float size = 0.9f + (float)random.NextDouble() * 0.7f;
            var box = Shape(PrimitiveType.Cube, crateMaterial);
            box.localPosition = new Vector3(Mathf.Sin(angle) * distance, size * 0.5f, Mathf.Cos(angle) * distance);
            box.localScale = Vector3.one * size;
            box.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 90f, 0f);
        }

        var bark = Material(wood, new Color(0.55f, 0.45f, 0.4f), new Vector2(1f, 2f));
        var crown = Material(leaves, Color.white, new Vector2(2f, 2f));
        for (int i = 0; i < 9; i++)
        {
            float angle = (i * 40f + 20f) * Mathf.Deg2Rad;
            float distance = 15f + (float)random.NextDouble() * 5f;
            var spot = new Vector3(Mathf.Sin(angle) * distance, 0f, Mathf.Cos(angle) * distance);
            var trunk = Shape(PrimitiveType.Cylinder, bark);
            trunk.localPosition = spot + Vector3.up * 1.2f;
            trunk.localScale = new Vector3(0.5f, 1.2f, 0.5f);
            var top = Shape(PrimitiveType.Sphere, crown);
            top.localPosition = spot + Vector3.up * 3.6f;
            top.localScale = new Vector3(2.8f, 3.4f, 2.8f);
        }

        player = new GameObject("Player").transform;
        player.SetParent(root.transform, false);
        crate = Material(wood, Color.white, Vector2.one);
        body = Shape(PrimitiveType.Cube, crate);
        body.SetParent(player, false);
        var eyes = Material(Texture2D.whiteTexture, new Color(0.08f, 0.06f, 0.1f), Vector2.one);
        foreach (float side in new[] { -0.2f, 0.2f })
        {
            var eye = Shape(PrimitiveType.Cube, eyes);
            eye.SetParent(body, false);
            eye.localPosition = new Vector3(side, 0.12f, 0.51f);
            eye.localScale = new Vector3(0.12f, 0.22f, 0.04f);
        }
        shadow = Shape(PrimitiveType.Quad, Material(blob, new Color(0f, 0f, 0f, 1f), Vector2.one));
        shadow.localRotation = Quaternion.Euler(90f, 0f, 0f);

        hop = OptionsKitDemo.Tone("Hop", 220f, 660f, 0.14f, true, 0f);
        land = OptionsKitDemo.Tone("Land", 140f, 60f, 0.12f, true, 0f);
    }

    public override void Release()
    {
        if (target != null) target.Release();
    }

    void Resize()
    {
        int width = Mathf.Max(1, Mathf.RoundToInt(Lines * (float)Screen.width / Mathf.Max(1, Screen.height)));
        if (target != null && target.width == width) return;
        if (target != null)
        {
            camera.targetTexture = null;
            target.Release();
        }
        target = new RenderTexture(width, Lines, 16) { name = "PSX Picture", filterMode = FilterMode.Point };
        camera.targetTexture = target;
        screen.texture = target;
    }

    public override void Tick(in OptionsKitDemoInput input, float dt)
    {
        Resize();

        // moves the way the camera faces
        var forward = camera.transform.forward;
        forward.y = 0f;
        forward.Normalize();
        var right = new Vector3(forward.z, 0f, -forward.x);
        var direction = Vector3.ClampMagnitude(forward * input.move.y + right * input.move.x, 1f);
        float speed = input.sprint ? 7f : 4f;
        position += direction * speed * dt;
        position = Vector3.ClampMagnitude(position, Room);
        if (direction.sqrMagnitude > 0.01f) facing = Mathf.MoveTowardsAngle(facing, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 720f * dt);

        if (input.jump && height <= 0f)
        {
            fall = 7f;
            squashVelocity -= 6f;
            demo.Play(hop);
            demo.Say("[ crate hops ]");
        }
        if (input.attack && spin <= 0f) spin = 1f;
        if (input.interact) tint = (tint + 1) % Tints.Length;

        fall -= 20f * dt;
        height += fall * dt;
        if (height <= 0f)
        {
            if (fall < -4f)
            {
                squashVelocity -= fall * 0.9f;
                shake = 0.35f * demo.Shake;
                demo.Play(land);
            }
            height = 0f;
            fall = 0f;
        }
        OptionsKitDemo.Spring(ref squash, ref squashVelocity, input.crouch ? 0.6f : 1f, 300f, 14f, dt);
        spin = Mathf.Max(0f, spin - dt * 3f);

        float stretch = Mathf.Clamp(squash, 0.4f, 1.6f);
        player.localPosition = position + Vector3.up * height;
        player.localRotation = Quaternion.Euler(0f, facing + (1f - spin) * (spin > 0f ? 360f : 0f), 0f);
        body.localPosition = Vector3.up * 0.5f * stretch;
        body.localScale = new Vector3(1f / Mathf.Sqrt(stretch), stretch, 1f / Mathf.Sqrt(stretch));
        crate.SetColor("_Color", Tints[tint]);
        shadow.localPosition = position + Vector3.up * 0.05f;
        shadow.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.5f, Mathf.Clamp01(height / 3f));

        // a slow turn around the player, its speed and direction from the look settings
        orbit += dt * 10f * OptionsKit.LookSensitivity * (OptionsKit.InvertLook ? -1f : 1f);
        shake = Mathf.MoveTowards(shake, 0f, dt);
        var rotation = Quaternion.Euler(18f, orbit, 0f);
        var focus = position + Vector3.up * 0.9f;
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * 7.5f + Random.insideUnitSphere * shake, rotation);
    }

    Transform Shape(PrimitiveType type, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        go.transform.SetParent(root.transform, false);
        return go.transform;
    }

    Material Material(Texture texture, Color color, Vector2 tiling)
    {
        var material = new Material(shader != null ? shader : Shader.Find("Unlit/Texture"));
        material.mainTexture = texture;
        material.mainTextureScale = tiling;
        material.SetColor("_Color", color);
        material.SetVector("_Snap", new Vector4(target.width * 0.5f, target.height * 0.5f, 0f, 0f));
        material.SetColor("_FogColor", FogColor);
        return material;
    }

    static Texture2D Texture(string name, System.Func<int, int, Color> pixel)
    {
        var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        var pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                pixels[y * 32 + x] = pixel(x, y);
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    static float Hash(int x, int y)
    {
        return Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f);
    }
}
