using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Little pieces thrown up out of a control when its value changes
class OptionsKitConfetti
{
    const int MaxPieces = 96;

    class Piece
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float spin;
        public float age;
        public float life;
        public float size;
    }

    readonly RectTransform parent;
    readonly Color[] colors;
    readonly List<Piece> pieces = new List<Piece>();

    public OptionsKitConfetti(RectTransform parent, OptionsKitTheme theme)
    {
        this.parent = parent;
        // the accent and three colours spread around the wheel from it
        Color.RGBToHSV(theme.accent, out float h, out float s, out float v);
        s = Mathf.Max(s, 0.6f);
        v = Mathf.Max(v, 0.9f);
        colors = new[]
        {
            theme.accent,
            Color.HSVToRGB((h + 0.3f) % 1f, s, v),
            Color.HSVToRGB((h + 0.55f) % 1f, s, v),
            Color.HSVToRGB((h + 0.8f) % 1f, s, v),
            theme.knob
        };
    }

    public void Burst(Vector3 world, int count)
    {
        if (count <= 0) return;
        Vector2 origin = parent.InverseTransformPoint(world);
        for (int i = 0; i < count; i++)
        {
            var piece = Free();
            if (piece == null) return;
            float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
            float speed = Random.Range(280f, 700f);
            piece.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            piece.spin = Random.Range(-720f, 720f);
            piece.age = 0f;
            piece.life = Random.Range(0.55f, 0.95f);
            piece.size = Random.Range(12f, 24f);
            bool round = Random.value < 0.5f;
            piece.image.sprite = round ? OptionsKitGraphics.Rounded : null;
            piece.image.color = colors[Random.Range(0, colors.Length)];
            piece.rect.sizeDelta = round ? new Vector2(piece.size, piece.size) : new Vector2(piece.size, piece.size * 0.55f);
            piece.rect.anchoredPosition = origin;
            piece.rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            piece.rect.gameObject.SetActive(true);
        }
    }

    Piece Free()
    {
        foreach (var piece in pieces)
            if (!piece.rect.gameObject.activeSelf) return piece;
        if (pieces.Count >= MaxPieces) return null;
        var image = OptionsKitGraphics.Box(parent, "Confetti", Color.white, 0f);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        var created = new Piece { rect = image.rectTransform, image = image };
        pieces.Add(created);
        return created;
    }

    public void Update(float dt)
    {
        foreach (var piece in pieces)
        {
            if (!piece.rect.gameObject.activeSelf) continue;
            piece.age += dt;
            if (piece.age >= piece.life)
            {
                piece.rect.gameObject.SetActive(false);
                continue;
            }
            piece.velocity.y -= 1600f * dt;
            piece.velocity *= Mathf.Exp(-1.2f * dt);
            piece.rect.anchoredPosition += piece.velocity * dt;
            piece.rect.localRotation *= Quaternion.Euler(0f, 0f, piece.spin * dt);
            float t = piece.age / piece.life;
            piece.rect.localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, t)));
        }
    }
}
