// =====================================================================
// SUMMARY — LessonCanvas.cs
// Jenis: sealed class + readonly record struct + static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Kanvas adegan minigame. Memetakan koordinat papan 0..1 ke piksel (At/Px) dan
//   menyediasi gambar GDI+ siap pakai: sprite, tanaman bergoyang, tangan, label, pewarnaan ulang.
//   LessonInput = paket input satu frame (pointer / held / pressed); Tints = matriks warna.
// Ketergantungan: memakai Graphics, IAssetProvider, Vector2, Font (BCL/System.Drawing); dipakai oleh
//   UI/CropLessonView.cs (membuat canvas lalu memanggil widget.Draw) dan seluruh *Widget.cs.
// Materi PBO: sealed class (mencegah pewarisan, 3), record struct (2), komposisi (memegang Graphics +
//   IAssetProvider), parameter opsional, transformasi GDI+ Save/Translate/Rotate/Scale/Restore.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 3 Inheritance dan Class Diagram; 6 Association, Composition, dan Aggregation; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>Masukan minigame frame ini. Pointer dalam ruang papan 0..1 (mouse, atau panah + C).</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `record struct` = tipe nilai (bukan class): tiga data satu frame dikirim sekali argumen ke widget.Update().
public readonly record struct LessonInput(Vector2 Pointer, bool Held, bool Pressed);

/// <summary>
/// Kanvas adegan minigame: kebun dilihat dari samping, tanah dipotong supaya akar terlihat.
/// Papan selalu persegi dan memakai ruang 0..1, jadi lingkaran tetap bulat.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `sealed` = kelas ini TIDAK boleh diturunkan; kanvas dipakai apa adanya oleh semua widget.
public sealed class LessonCanvas
{
    /// <summary>Garis permukaan tanah. Di atas = udara, di bawah = potongan tanah.</summary>
    public const float GroundY = 0.66f;

    /// <summary>Tempat hasil panen / bekicot dimasukkan.</summary>
    public static readonly Vector2 BasketSpot = new(0.86f, 0.62f);

    public LessonCanvas(Graphics graphics, IAssetProvider assets, Rectangle board, string plantSprite, float seconds, Font font)
    {
        G = graphics;
        Assets = assets;
        Board = board;
        PlantSprite = plantSprite;
        Seconds = seconds;
        Font = font;
    }

    public Graphics G { get; }
    public IAssetProvider Assets { get; }
    public Rectangle Board { get; }

    /// <summary>Tanaman pemain sesuai keadaannya sekarang, contoh "crop_kale_2".</summary>
    public string PlantSprite { get; }

    public float Seconds { get; }
    public Font Font { get; }

    // Jembatan koordinat: semua widget berpikir dalam papan 0..1, lalu At()/Px() menerjemahkannya ke piksel
    // nyata di layar. Karena board persegi, skala X dan Y sama → lingkaran tidak jadi elips.
    public PointF At(Vector2 p) => new(Board.X + p.X * Board.Width, Board.Y + p.Y * Board.Height);

    public float Px(float units) => units * Board.Width;

    /// <summary>Sprite persegi berpusat di <paramref name="center"/>, bisa diputar & diregangkan.</summary>
    public void Sprite(string key, Vector2 center, float size, float degrees = 0f, float stretchY = 1f, bool flipX = false)
    {
        PointF c = At(center);
        float px = Px(size);
        float py = px * Aspect(key);
        GraphicsState saved = G.Save();
        G.TranslateTransform(c.X, c.Y);
        if (degrees != 0f)
            G.RotateTransform(degrees);
        G.ScaleTransform(flipX ? -1f : 1f, Math.Max(0.05f, stretchY));
        Assets.DrawSprite(G, key, new RectangleF(-px / 2f, -py / 2f, px, py));
        G.Restore(saved);
    }

    /// <summary>Tinggi / lebar gambar asli. Sprite hama & daun pelajaran tidak persegi (bekicot 16x10).</summary>
    // shortcut: ukuran ditulis tangan, perbarui kalau generate_assets.py mengubah ukuran sprite ini
    public static float Aspect(string key) => key switch
    {
        "pest_snail" or "pest_crow" => 10f / 16f,
        "pest_aphid" or "lesson_leaf" => 9f / 16f,
        "pest_mold" or "lesson_bud" => 8f / 16f,
        _ => 1f
    };

    /// <summary>Sprite dengan warna diganti (lihat <see cref="Tints"/>).</summary>
    public void TintedSprite(string key, Vector2 center, float size, System.Drawing.Imaging.ColorMatrix tint, float degrees = 0f)
    {
        Assets.Recolor = tint;
        Sprite(key, center, size, degrees);
        Assets.Recolor = null;
    }

    /// <summary>Tanaman besar berdiri di tanah, bergoyang pelan tertiup angin. Titik putar = pangkal batang.</summary>
    public void Plant(string key, float size = 0.6f, float extraDegrees = 0f)
    {
        float sway = MathF.Sin(Seconds * 1.7f) * 1.5f + extraDegrees;
        PointF root = At(new Vector2(0.5f, GroundY + 0.02f));
        float px = Px(size);
        GraphicsState saved = G.Save();
        G.TranslateTransform(root.X, root.Y);
        G.RotateTransform(sway);
        Assets.DrawSprite(G, key, new RectangleF(-px / 2f, -px * 0.97f, px, px));
        G.Restore(saved);
    }

    /// <summary>Tangan/sarung tangan pemain. closed = sedang menggenggam.</summary>
    public void Hand(Vector2 at, bool closed)
    {
        PointF p = At(at);
        float r = closed ? 9f : 11f;
        using SolidBrush glove = new(Color.FromArgb(240, 236, 196, 120));
        using SolidBrush cuff = new(Color.FromArgb(240, 120, 160, 90));
        using Pen outline = new(Color.FromArgb(220, 70, 45, 25), 2f);
        G.FillRectangle(cuff, p.X - 6, p.Y + r - 3, 12, 7);
        G.FillEllipse(glove, p.X - r, p.Y - r, r * 2, r * 2);
        G.DrawEllipse(outline, p.X - r, p.Y - r, r * 2, r * 2);
        if (!closed)
            G.DrawLine(outline, p.X - 3, p.Y - r + 2, p.X - 3, p.Y - 2);   // celah jari
    }

    /// <summary>Teks berbayang di tengah titik (dipakai label kecil di adegan).</summary>
    public void Label(string text, Vector2 center, Color color)
    {
        PointF c = At(center);
        SizeF size = G.MeasureString(text, Font);
        using SolidBrush shadow = new(Color.FromArgb(170, 30, 20, 10));
        using SolidBrush brush = new(color);
        G.DrawString(text, Font, shadow, c.X - size.Width / 2 + 1, c.Y - size.Height / 2 + 1);
        G.DrawString(text, Font, brush, c.X - size.Width / 2, c.Y - size.Height / 2);
    }
}

/// <summary>Pengganti warna siap pakai untuk buah/daun yang "belum matang" atau "sakit".</summary>
public static class Tints
{
    /// <summary>Merah jadi hijau (cabai muda): kanal merah dan hijau ditukar.</summary>
    public static readonly System.Drawing.Imaging.ColorMatrix Unripe = new(new[]
    {
        new[] { 0.35f, 0.75f, 0.1f, 0f, 0f },
        new[] { 0.6f, 0.2f, 0.1f, 0f, 0f },
        new[] { 0f, 0f, 0.4f, 0f, 0f },
        new[] { 0f, 0f, 0f, 1f, 0f },
        new[] { 0.02f, 0.05f, 0.02f, 0f, 1f },
    });

    /// <summary>Pucat (terong muda, daun pucuk): warna dicampur putih.</summary>
    public static readonly System.Drawing.Imaging.ColorMatrix Pale = new(new[]
    {
        new[] { 0.55f, 0f, 0f, 0f, 0f },
        new[] { 0f, 0.55f, 0f, 0f, 0f },
        new[] { 0f, 0f, 0.55f, 0f, 0f },
        new[] { 0f, 0f, 0f, 1f, 0f },
        new[] { 0.38f, 0.40f, 0.36f, 0f, 1f },
    });
}
