// =====================================================================
// SUMMARY — Vignette.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: efek tepi layar sedikit lebih gelap supaya mata fokus ke tengah. Gambarnya dibuat
//   SEKALI di konstruktor, lalu setiap frame hanya ditempel — tidak menghitung ulang gradient.
// Ketergantungan: memakai GameConfig (ukuran layar), Bitmap/Graphics/GraphicsPath/PathGradientBrush;
//   dipakai Core/Game.cs (`_vignette.Draw`) sesudah overlay, sebelum debug overlay dan HUD.
// Materi PBO: komposisi (objek memiliki Bitmap), enkapsulasi (Bitmap privat), cache sekali pakai,
//   blending GDI+ memakai CompositingMode.
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>
/// Tepi layar sedikit lebih gelap (MVP 4) supaya mata fokus ke tengah.
/// Gambarnya dibuat SEKALI lalu dipakai ulang setiap frame (murah).
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: Vignette MEMILIKI satu Bitmap hasil pracetak, bukan mewarisi Bitmap.
public class Vignette
{
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Bitmap privat: hanya Draw yang boleh memakainya.
    private readonly Bitmap _image;

    // [MATERI 10 — Windform Pt 2.] GDI+ offscreen: Graphics.FromImage menggambar ke Bitmap (bukan ke layar).
    public Vignette()
    {
        int w = GameConfig.ScreenWidth, h = GameConfig.ScreenHeight;
        _image = new Bitmap(w, h);
        // `using` melepas Graphics/Path setelah selesai; Bitmap-nya tetap hidup untuk dipakai Draw.
        using Graphics g = Graphics.FromImage(_image);
        using GraphicsPath ellipse = new();
        ellipse.AddEllipse(-w * 0.25f, -h * 0.3f, w * 1.5f, h * 1.6f);   // lebih besar dari layar: hanya sudut yang gelap

        g.Clear(Color.FromArgb(70, 10, 6, 12));
        using PathGradientBrush brush = new(ellipse)
        {
            CenterColor = Color.FromArgb(0, 10, 6, 12),
            SurroundColors = new[] { Color.FromArgb(70, 10, 6, 12) },
            FocusScales = new PointF(0.55f, 0.5f),   // tengah yang terang lebih luas
        };
        // SourceCopy = tulis warna+alpha apa adanya (bukan dicampur dengan isi Bitmap yang sudah ada).
        g.CompositingMode = CompositingMode.SourceCopy;
        g.FillPath(brush, ellipse);
    }

    // [MATERI 10 — Windform Pt 2.] DrawImageUnscaled menempel bitmap 960x576 1:1 — tanpa interpolasi, jadi murah per frame.
    public void Draw(Graphics g)
    {
        g.DrawImageUnscaled(_image, 0, 0);
    }
}
