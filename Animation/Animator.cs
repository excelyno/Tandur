namespace FarmGame.Animation;

/// <summary>Bentuk gambar di frame ini: skala, geser ke atas, miring. 1/0/0 = normal.</summary>
public class Pose
{
    public float ScaleX { get; set; } = 1f;
    public float ScaleY { get; set; } = 1f;
    public float OffsetY { get; set; }
    public float AngleDegrees { get; set; }

    public void Reset()
    {
        ScaleX = 1f;
        ScaleY = 1f;
        OffsetY = 0f;
        AngleDegrees = 0f;
    }
}

/// <summary>
/// Pemutar animasi milik satu benda (KOMPOSISI: pemain, tanaman, kartu ikan punya Animator sendiri).
/// Beberapa tween boleh jalan bersamaan; efeknya digabung ke satu Pose.
/// </summary>
public class Animator
{
    private const float MinScale = 0.05f;

    private readonly List<Tween> _tweens = new();

    /// <summary>Pose hasil gabungan semua tween. Dibaca saat menggambar.</summary>
    public Pose Pose { get; } = new();

    public bool IsPlaying => _tweens.Count > 0;

    public void Play(Tween tween) => _tweens.Add(tween);

    public void Update(float deltaSeconds)
    {
        Pose.Reset();
        foreach (Tween tween in _tweens)
        {
            tween.Update(deltaSeconds);
            tween.ApplyTo(Pose);   // polimorfisme: tiap tween tahu efeknya sendiri
        }
        // Skala 0 atau negatif membuat GDI+ melempar error saat menggambar
        Pose.ScaleX = Math.Max(MinScale, Pose.ScaleX);
        Pose.ScaleY = Math.Max(MinScale, Pose.ScaleY);
        _tweens.RemoveAll(tween => tween.IsDone);
    }

    /// <summary>
    /// Gambar sprite memakai pose sekarang. Titik putar/skala = tengah bawah (kaki / pangkal batang),
    /// jadi tanaman bergoyang dari tanah dan pemain gepeng ke lantai, bukan melayang.
    /// </summary>
    /// <param name="extraDegrees">miring tambahan di luar tween (mis. tertiup angin)</param>
    /// <param name="extraLift">naik tambahan di luar tween (mis. tanaman matang naik-turun)</param>
    public void Draw(Graphics g, IAssetProvider assets, string spriteKey, RectangleF bounds,
                     float extraDegrees = 0f, float extraLift = 0f)
    {
        float angle = Pose.AngleDegrees + extraDegrees;
        float lift = Pose.OffsetY - extraLift;
        bool isPlain = Pose.ScaleX == 1f && Pose.ScaleY == 1f && angle == 0f && lift == 0f;
        if (isPlain)
        {
            assets.DrawSprite(g, spriteKey, bounds);
            return;
        }

        GraphicsState saved = g.Save();
        g.TranslateTransform(bounds.X + bounds.Width / 2f, bounds.Bottom + lift);
        g.RotateTransform(angle);
        g.ScaleTransform(Pose.ScaleX, Pose.ScaleY);
        assets.DrawSprite(g, spriteKey, new RectangleF(-bounds.Width / 2f, -bounds.Height, bounds.Width, bounds.Height));
        g.Restore(saved);
    }
}
