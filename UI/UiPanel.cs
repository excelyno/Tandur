// =====================================================================
// SUMMARY — UiPanel.cs
// Jenis: static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "design system" mini untuk semua menu — panel kayu berbingkai dengan sudut
//   membulat, label tag, dan helper GraphicsPath. Dipakai BackpackMenu, CropLessonView, DialogueBox,
//   FishingView, Hud, JournalMenu, MenuList, ShippingBinMenu, dan ShopMenu agar tampilannya seragam.
// Ketergantungan: hanya System.Drawing (Graphics, GraphicsPath, Color); dipakai hampir semua kelas UI.
// Materi PBO: static class & static method, encapsulation konstanta warna (Ink/Paper public readonly),
//   reuse lewat satu fungsi gambar, Class Library BCL System.Drawing, GDI+.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Panel UI berbingkai kayu dengan sudut membulat (MVP 4). Dipakai semua menu supaya tampilannya seragam:
/// bayangan di belakang -> bingkai kayu gelap -> kayu terang -> isi (kertas krem atau kayu gelap).
/// </summary>
// static class = tidak bisa di-new; semua method dipanggil lewat nama kelas (UiPanel.Draw).
// Cocok karena kelas ini tidak punya state: hanya resep gambar yang sama untuk semua menu.
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static class` UiPanel = wadah method gambar; dipakai `UiPanel.Draw(...)` tanpa object.
public static class UiPanel
{
    // Dua warna "tinta" dan "kertas" dibagikan ke semua menu supaya teks dan isi panel konsisten.
    // public readonly: boleh dibaca siapa pun, tetapi tidak boleh diganti setelah diinisialisasi.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Warna disimpan di satu tempat; menu tidak membuat warna krem sendiri-sendiri.
    public static readonly Color Ink = Color.FromArgb(62, 38, 22);
    public static readonly Color Paper = Color.FromArgb(250, 236, 200);

    private static readonly Color Shadow = Color.FromArgb(90, 0, 0, 0);
    private static readonly Color FrameDark = Color.FromArgb(74, 44, 24);
    private static readonly Color FrameWood = Color.FromArgb(168, 108, 58);
    private static readonly Color FrameLight = Color.FromArgb(214, 152, 92);
    private static readonly Color DarkFill = Color.FromArgb(236, 58, 38, 26);

    /// <summary>paper = true: isi krem (dialog, jurnal). false: isi kayu gelap (jam, toolbar).</summary>
    // URUTAN LAPISAN (bawah -> atas): bayangan -> bingkai kayu gelap -> kayu -> garis highlight -> isi.
    // Semakin ke dalam, kotak di-Inset (diperkecil) sehingga terbentuk bingkai berlapis seperti kayu nyata.
    // [MATERI 10 — Windform Pt 2.] Menggambar panel dengan GDI+: GraphicsPath (sudut membulat), SolidBrush, Pen.
    public static void Draw(Graphics g, Rectangle r, bool paper = true)
    {
        // Simpan mode gambar lama; AntiAlias hanya dipakai di dalam method ini lalu dikembalikan.
        // Penting: Graphics adalah objek bersama milik pemanggil — state-nya tidak boleh "bocor" ke luar.
        SmoothingMode oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Bayangan digeser 4 px kanan & 5 px bawah -> panel terlihat terangkat dari latar.
        Rectangle shadow = r;
        shadow.Offset(4, 5);
        Fill(g, shadow, 10, Shadow);
        // Bingkai terluar (gelap), lalu kayu, lalu garis terang di tepi atas untuk kesan cahaya.
        Fill(g, r, 10, FrameDark);
        Fill(g, Inset(r, 3), 8, FrameWood);
        using (Pen highlight = new(FrameLight, 1.5f))
        using (GraphicsPath top = RoundedRect(Inset(r, 4), 7))
            g.DrawPath(highlight, top);
        // Isi panel: kertas krem untuk dialog/jurnal, kayu gelap untuk HUD/toolbar.
        Fill(g, Inset(r, 7), 5, paper ? Paper : DarkFill);

        // Kembalikan mode agar method lain yang memakai Graphics yang sama tidak terpengaruh.
        g.SmoothingMode = oldMode;
    }

    /// <summary>Label kecil berbingkai (nama pembicara di atas kotak dialog).</summary>
    // Reuse Draw dengan paper:false, lalu teks diukur (MeasureString) dan diletakkan tepat di tengah.
    public static void DrawTag(Graphics g, Rectangle r, string text, Font font)
    {
        Draw(g, r, paper: false);
        SizeF size = g.MeasureString(text, font);
        g.DrawString(text, font, Brushes.White, r.X + (r.Width - size.Width) / 2, r.Y + (r.Height - size.Height) / 2);
    }

    // Helper privat: isi satu kotak membulat dengan satu warna. Path & brush dibuang dengan `using`.
    private static void Fill(Graphics g, Rectangle r, int radius, Color color)
    {
        using GraphicsPath path = RoundedRect(r, radius);
        using SolidBrush brush = new(color);
        g.FillPath(brush, path);
    }

    // Inset = perkecil persegi sebesar `amount` di semua sisi (Inflate dengan nilai negatif).
    private static Rectangle Inset(Rectangle r, int amount)
    {
        r.Inflate(-amount, -amount);
        return r;
    }

    // Membuat jalur persegi dengan 4 sudut membulat. `radius` = jari-jari; d = diameter busur.
    // Empat AddArc masing-masing 90 derajat: kiri-atas, kanan-atas, kanan-bawah, kiri-bawah.
    // Pemanggil WAJIB membungkus hasilnya dengan `using` karena GraphicsPath adalah IDisposable.
    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        GraphicsPath path = new();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
