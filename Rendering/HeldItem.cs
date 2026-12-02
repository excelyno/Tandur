namespace FarmGame.Rendering;

/// <summary>
/// Menggambar alat yang DIPEGANG di tangan.
/// Ikon alat digambar miring 45° (gagang kiri-bawah, kepala kanan-atas), jadi di sini diputar balik 45°
/// supaya sudut 0 = alat tegak. Titik putar = gagang ikon, jadi alat selalu menempel di tangan.
///
/// Sudut "samping": 0 = tegak, 90 = lurus ke depan, 180 = ke bawah, negatif = ke belakang punggung.
/// ScreenAngle() menerjemahkannya untuk pemain yang menghadap atas/bawah.
/// </summary>
public static class HeldItem
{
    private const float IconTiltDegrees = 45f;
    private const float IconPixels = 16f;
    private const float DrawSize = 13f;           // alat sedikit lebih kecil dari ikon tas, pas dengan badan 16x32
    private static readonly Vector2 Grip = new(2, 14);   // gagang di ikon
    private static readonly Vector2 Tip = new(14, 1);    // ujung kepala alat / ujung joran di ikon

    private static float Scale => DrawSize / IconPixels;

    /// <summary>Sudut samping -> sudut layar sesuai arah hadap (depan = ke kamera, belakang = menjauh).</summary>
    public static float ScreenAngle(float sideAngle, Direction facing) => facing switch
    {
        Direction.Down => sideAngle < 0 ? sideAngle * 0.15f : sideAngle * 1.5f,   // diangkat di atas kepala, dihantam ke arah kamera
        Direction.Up => sideAngle < 0 ? sideAngle * 0.3f : sideAngle * -0.1f,     // menjauh dari kamera: tetap hampir tegak
        _ => sideAngle
    };

    public static void Draw(Graphics g, IAssetProvider assets, string spriteKey, Vector2 hand, float sideAngle, Direction facing)
    {
        GraphicsState saved = g.Save();
        g.TranslateTransform(hand.X, hand.Y);
        if (facing == Direction.Left)
            g.ScaleTransform(-1f, 1f);
        g.RotateTransform(ScreenAngle(sideAngle, facing) - IconTiltDegrees);
        assets.DrawSprite(g, spriteKey, new RectangleF(-Grip.X * Scale, -Grip.Y * Scale, IconPixels * Scale, IconPixels * Scale));
        g.Restore(saved);
    }

    /// <summary>Posisi ujung alat relatif ke tangan (piksel dunia). Dipakai senar pancing.</summary>
    public static Vector2 TipOffset(float sideAngle, Direction facing)
    {
        Vector2 local = (Tip - Grip) * Scale;
        float radians = (ScreenAngle(sideAngle, facing) - IconTiltDegrees) * MathF.PI / 180f;
        Vector2 rotated = new(local.X * MathF.Cos(radians) - local.Y * MathF.Sin(radians),
                              local.X * MathF.Sin(radians) + local.Y * MathF.Cos(radians));
        return facing == Direction.Left ? new Vector2(-rotated.X, rotated.Y) : rotated;
    }
}
