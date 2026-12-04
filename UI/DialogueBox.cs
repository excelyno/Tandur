// =====================================================================
// SUMMARY — DialogueBox.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar kotak dialog di bawah layar — label nama, teks halaman yang sudah
//   "diketik", nomor halaman, tanda lanjut berkedip, dan potret pembicara. Durasi/isi halaman diatur
//   DialogueState; kelas ini hanya menerima `visibleText` lalu menggambarnya.
// Ketergantungan: memakai IAssetProvider, UiPanel, GameConfig; dipakai oleh DialogueState.Draw.
// Materi PBO: MVC (View), parameter opsional & nullable (`string? portrait`), composition (menyimpan
//   referensi IAssetProvider), GDI+ clip/transform untuk potret.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Gambar kotak dialog di bagian bawah layar: label nama, teks yang dipecah per baris,
/// dan segitiga berkedip kalau halaman sudah selesai diketik. Hanya MENGGAMBAR.
/// </summary>
// [MATERI 11 — Model, View, Controller] DialogueBox = View; DialogueState adalah Controller yang mengatur halaman, kecepatan ketik, dan lanjut/tutup.
public class DialogueBox
{
    // Tata letak tetap: kotak 150 px di dekat bawah, margin 60 px kiri-kanan, potret 96x96.
    private const int BoxHeight = 150;
    private const int Margin = 60;

    private const int PortraitSize = 96;

    // Font dibuat sekali. _hint dipakai untuk nomor halaman (lebih kecil dari teks utama).
    private readonly IAssetProvider _assets;
    private readonly Font _text = new("Segoe UI", 14f, FontStyle.Bold);
    private readonly Font _name = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _hint = new("Segoe UI", 9f);

    // Constructor menerima interface IAssetProvider (dependency injection), bukan membuat SpriteAssets sendiri.
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Ketergantungan pada interface, bukan kelas konkret.
    public DialogueBox(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <param name="visibleText">bagian halaman yang sudah "diketik"</param>
    /// <param name="pageDone">true = tampilkan tanda lanjut</param>
    /// <param name="portrait">sprite karakter untuk wajah di kanan; null = tanpa wajah</param>
    // View ini TIDAK mengetahui isi cerita atau kecepatan mengetik. DialogueState memotong teks
    // (`visibleText`) dan memberi tahu apakah halaman selesai (`pageDone`); di sini hanya menggambar.
    public void Draw(Graphics g, string speaker, string visibleText, bool pageDone, int page, int pageCount, string? portrait = null)
    {
        // [MATERI 10 — Windform Pt 2.] GDI+: save/clip/restore untuk potret, MeasureString + DrawString untuk teks, FillPolygon untuk panah.
        // Kotak menempel di bawah layar: y = tinggi layar - tinggi kotak - 16.
        var box = new Rectangle(Margin, GameConfig.ScreenHeight - BoxHeight - 16, GameConfig.ScreenWidth - Margin * 2, BoxHeight);
        UiPanel.Draw(g, box);

        // Wajah pembicara di kanan: sprite 16x32 diperbesar 6x, hanya bagian kepala-dada yang terlihat
        // batas kanan area teks; digeser kalau ada potret
        int textRight = box.Right;
        if (portrait != null)
        {
            var frame = new Rectangle(box.Right - PortraitSize - 22, box.Y + (box.Height - PortraitSize) / 2, PortraitSize, PortraitSize);
            // Latar krem di belakang potret, lalu sprite digambar 2x tinggi frame dan DIPOTONG (clip)
            // supaya hanya kepala-dada yang tampak. Simpan/restore GraphicsState agar clip & mode
            // interpolasi tidak memengaruhi gambar berikutnya.
            using (SolidBrush back = new(Color.FromArgb(226, 200, 150)))
                g.FillRectangle(back, frame);
            GraphicsState state = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SetClip(frame);
            _assets.DrawSprite(g, portrait, new RectangleF(frame.X, frame.Y + 4, PortraitSize, PortraitSize * 2));
            g.Restore(state);
            using Pen border = new(Color.FromArgb(150, 100, 60), 3);
            g.DrawRectangle(border, frame);
            // Teks tidak boleh menabrak potret: batas kanannya digeser ke kiri potret.
            textRight = frame.X - 10;
        }

        // Label nama di pojok kiri atas
        // Lebar tag mengikuti lebar teks nama + 30 px padding, lalu UiPanel.DrawTag menggambar bingkainya.
        int nameWidth = (int)g.MeasureString(speaker, _name).Width + 30;
        UiPanel.DrawTag(g, new Rectangle(box.X + 18, box.Y - 22, nameWidth, 36), speaker, _name);

        // Teks dipecah supaya muat
        // DrawString otomatis membungkus kata (word wrap) di dalam RectangleF ini.
        var textArea = new RectangleF(box.X + 28, box.Y + 24, textRight - box.X - 56, box.Height - 44);
        using SolidBrush ink = new(UiPanel.Ink);
        g.DrawString(visibleText, _text, ink, textArea);

        // Nomor halaman + tanda lanjut
        if (pageCount > 1)
            g.DrawString($"{page + 1}/{pageCount}", _hint, Brushes.SaddleBrown, textRight - 40, box.Y + 12);

        // Segitiga berkedip: TickCount64/400 berganti nilai tiap 400 ms; % 2 == 0 -> tampil, selain itu hilang.
        // Ini animasi berbasis jam sistem, bukan timer terpisah.
        if (pageDone && Environment.TickCount64 / 400 % 2 == 0)
        {
            float x = textRight - 30, y = box.Bottom - 30;
            PointF[] arrow = { new(x, y), new(x + 14, y), new(x + 7, y + 9) };
            g.FillPolygon(ink, arrow);
        }
    }
}
