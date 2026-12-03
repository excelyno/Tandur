// =====================================================================
// SUMMARY — HeldItem.cs
// Jenis: static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Helper statis untuk menggambar alat yang SEDANG DIPEGANG Player saat aksi
//   (cangkul, penyiram, kapak, joran): ikon alat diputar sesuai sudut ayunan dan arah hadap, dengan
//   titik putar di gagang agar alat tetap menempel di tangan. TipOffset() menghitung posisi ujung
//   alat untuk senar pancing pada minigame memancing.
// Ketergantungan: memakai IAssetProvider (DrawSprite), Direction, Vector2, GDI+ Graphics;
//   dipakai Entities/Player.cs (animasi aksi, method gambar alat di tangan) dan UI/FishingView.cs.
// Materi PBO: static class & static member (dipakai tanpa new), data Vector2 sebagai field (Grip/Tip),
//   property read-only (Scale), delegasi gambar ke IAssetProvider, transformasi GDI+ untuk animasi.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Rendering;

/// <summary>
/// Menggambar alat yang DIPEGANG di tangan.
/// Ikon alat digambar miring 45° (gagang kiri-bawah, kepala kanan-atas), jadi di sini diputar balik 45°
/// supaya sudut 0 = alat tegak. Titik putar = gagang ikon, jadi alat selalu menempel di tangan.
///
/// Sudut "samping": 0 = tegak, 90 = lurus ke depan, 180 = ke bawah, negatif = ke belakang punggung.
/// ScreenAngle() menerjemahkannya untuk pemain yang menghadap atas/bawah.
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] static class: tidak bisa di-new dan anggotanya
// semua statis; cukup satu salinan untuk seluruh game, dipanggil langsung HeldItem.Draw(...) dari Player.
public static class HeldItem
{
    // Konstanta geometri ikon (const = tetap sejak compile): ikon asli miring 45°, berukuran 16 px, digambar 13 px agar pas dengan badan Player.
    private const float IconTiltDegrees = 45f;
    private const float IconPixels = 16f;
    private const float DrawSize = 13f;           // alat sedikit lebih kecil dari ikon tas, pas dengan badan 16x32
    // [MATERI 6 — Association, Composition, dan Aggregation] Field bertipe Vector2 (objek titik): class ini
    // "memiliki" data geometri ikon — koordinat gagang dan ujung alat di dalam gambar ikon 16x16.
    private static readonly Vector2 Grip = new(2, 14);   // gagang di ikon
    private static readonly Vector2 Tip = new(14, 1);    // ujung kepala alat / ujung joran di ikon

    // [MATERI 5 — Enkapsulasi (Encapsulation)] Property read-only (expression-bodied): rumus skala
    // disembunyikan dari pemanggil; property ini menghitung ulang setiap kali dibaca, tidak menyimpan state.
    private static float Scale => DrawSize / IconPixels;

    /// <summary>Sudut samping -> sudut layar sesuai arah hadap (depan = ke kamera, belakang = menjauh).</summary>
    // Switch expression: satu hasil per arah hadap; `_` = arm default (kiri/kanan tidak perlu diubah).
    public static float ScreenAngle(float sideAngle, Direction facing) => facing switch
    {
        Direction.Down => sideAngle < 0 ? sideAngle * 0.15f : sideAngle * 1.5f,   // diangkat di atas kepala, dihantam ke arah kamera
        Direction.Up => sideAngle < 0 ? sideAngle * 0.3f : sideAngle * -0.1f,     // menjauh dari kamera: tetap hampir tegak
        _ => sideAngle
    };

    // Urutan transform penting (semua relatif titik tangan): translate dulu ke posisi tangan, cermin kalau
    // menghadap kiri, lalu putar; terakhir ikon digambar via IAssetProvider.DrawSprite pada kotak yang
    // sudah "berdiri" di titik gagang (kotak digeser -Grip sehingga gagang jatuh tepat di tangan).
    public static void Draw(Graphics g, IAssetProvider assets, string spriteKey, Vector2 hand, float sideAngle, Direction facing)
    {
        // [MATERI 10 — Windform Pt 2.] Save/Restore + Translate/Scale/RotateTransform: transform GDI+ sifatnya
        // menumpuk pada Graphics, jadi state lama disimpan dan dikembalikan agar gambar lain tidak ikut terputar.
        GraphicsState saved = g.Save();
        g.TranslateTransform(hand.X, hand.Y);
        if (facing == Direction.Left)
            g.ScaleTransform(-1f, 1f);
        g.RotateTransform(ScreenAngle(sideAngle, facing) - IconTiltDegrees);
        assets.DrawSprite(g, spriteKey, new RectangleF(-Grip.X * Scale, -Grip.Y * Scale, IconPixels * Scale, IconPixels * Scale));
        g.Restore(saved);
    }

    /// <summary>Posisi ujung alat relatif ke tangan (piksel dunia). Dipakai senar pancing.</summary>
    // Rotasi 2D manual (cos/sin) pada vektor (Tip - Grip): hasilnya letak ujung alat relatif tangan;
    // menghadap kiri X dicerminkan (dinegasi) agar cocok dengan ScaleTransform(-1,1) di Draw().
    public static Vector2 TipOffset(float sideAngle, Direction facing)
    {
        Vector2 local = (Tip - Grip) * Scale;
        float radians = (ScreenAngle(sideAngle, facing) - IconTiltDegrees) * MathF.PI / 180f;
        Vector2 rotated = new(local.X * MathF.Cos(radians) - local.Y * MathF.Sin(radians),
                              local.X * MathF.Sin(radians) + local.Y * MathF.Cos(radians));
        return facing == Direction.Left ? new Vector2(-rotated.X, rotated.Y) : rotated;
    }
}
