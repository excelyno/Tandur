// =====================================================================
// SUMMARY — JournalMenu.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar jurnal (tombol J) — quest aktif di kiri, warga + hati pertemanan di
//   kanan — dan halaman Buku Tani (Tab) berisi daftar pelajaran minigame beserta bintang. Tata letak
//   baris Buku Tani disediakan static agar JournalState bisa HitTest klik dengan rumus yang sama.
// Ketergantungan: memakai Game (Quests, Npcs, Player.Relationships, LessonData, Lessons), IAssetProvider,
//   UiPanel; dipakai JournalState (Draw + BookRowRect).
// Materi PBO: MVC (View tebal yang membaca banyak model lewat Game), composition (Game → JournalMenu),
//   static layout helper, GDI+ (panel, clip potret, sprite bintang).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Jurnal (MVP 4, tombol J): kiri = daftar quest aktif dengan cerita & kemajuan,
/// kanan = warga desa dengan hati pertemanan. Hanya MENGGAMBAR.
/// Versi baru: halaman Buku Tani (Tab) berisi bintang minigame bercocok tanam.
/// </summary>
// [MATERI 11 — Model, View, Controller] JournalMenu = View; JournalState = Controller yang menangani Tab/J/Esc, klik baris, dan memulai latihan minigame.
public class JournalMenu
{
    // Buku Tani: 7 baris per kolom, tinggi baris 50 px; dua kolom -> 14 tempat (13 pelajaran).
    private const int BookRowHeight = 50;
    private const int BookRows = 7;

    private readonly IAssetProvider _assets;
    private readonly Font _title = new("Segoe UI", 16f, FontStyle.Bold);
    private readonly Font _heading = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _text = new("Segoe UI", 9.5f);
    private readonly Font _small = new("Segoe UI", 8.5f, FontStyle.Italic);

    public JournalMenu(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <summary>Kotak satu baris Buku Tani di layar (dipakai JournalState untuk klik mouse).</summary>
    // index -> kolom (index / BookRows) dan baris (index % BookRows). Rumus ini HARUS sama dengan
    // yang dipakai DrawBook, supaya klik mengenai baris yang terlihat.
    public static Rectangle BookRowRect(int index)
    {
        // Dua kolom x 7 baris (13 pelajaran)
        var panel = new Rectangle(70, 40, GameConfig.ScreenWidth - 140, GameConfig.ScreenHeight - 80);
        int width = (panel.Width - 48 - 12) / 2;
        int column = index / BookRows, row = index % BookRows;
        return new Rectangle(panel.X + 24 + column * (width + 12), panel.Y + 62 + row * BookRowHeight, width, BookRowHeight - 6);
    }

    // `showBook = false` -> jurnal quest/warga; true -> halaman Buku Tani.
    // Parameter Game memberi akses ke Model (Quests, Npcs, Player, Lessons, LessonData).
    // [MATERI 6 — Association, Composition, dan Aggregation] JournalMenu tidak menyimpan Game; ia menerimanya per panggilan (association sementara).
    public void Draw(Graphics g, Game game, bool showBook = false)
    {
        if (showBook)
        {
            DrawBook(g, game);
            return;
        }

        // Panel utama + judul + ringkasan quest selesai + petunjuk tombol.
        var panel = new Rectangle(70, 40, GameConfig.ScreenWidth - 140, GameConfig.ScreenHeight - 80);
        UiPanel.Draw(g, panel);
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(140, 105, 75));

        g.DrawString("Jurnal", _title, ink, panel.X + 24, panel.Y + 14);
        g.DrawString($"Cerita: {game.Quests.CompletedCount}/{game.Quests.TotalCount} selesai", _small, faded, panel.X + 112, panel.Y + 22);
        g.DrawString("Tab = Buku Tani    J / Esc = tutup", _small, faded, panel.Right - 210, panel.Y + 22);

        // Garis pemisah vertikal di 58% lebar panel; kiri quest, kanan warga.
        int split = panel.X + (int)(panel.Width * 0.58f);
        using (Pen line = new(Color.FromArgb(200, 170, 120), 2))
            g.DrawLine(line, split, panel.Y + 56, split, panel.Bottom - 22);

        DrawQuests(g, game, new Rectangle(panel.X + 24, panel.Y + 56, split - panel.X - 40, panel.Height - 76), ink, faded);
        DrawFriends(g, game, new Rectangle(split + 18, panel.Y + 56, panel.Right - split - 40, panel.Height - 76), ink, faded);
    }

    /// <summary>Halaman Buku Tani: daftar minigame + bintang + tingkat petani.</summary>
    // Setiap baris menampilkan nomor, judul, fakta (kalau sudah pernah dicoba), dan 3 bintang.
    // Data bintang disimpan LessonBook (Model), bukan di View.
    private void DrawBook(Graphics g, Game game)
    {
        var panel = new Rectangle(70, 40, GameConfig.ScreenWidth - 140, GameConfig.ScreenHeight - 80);
        UiPanel.Draw(g, panel);
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(140, 105, 75));
        using SolidBrush gold = new(Color.FromArgb(150, 100, 10));

        g.DrawString("Buku Tani", _title, ink, panel.X + 24, panel.Y + 14);
        g.DrawString("Semua yang kamu pelajari tentang bercocok tanam", _small, faded, panel.X + 120, panel.Y + 22);
        g.DrawString("Tab = jurnal    J / Esc = tutup", _small, faded, panel.Right - 210, panel.Y + 22);

        // IReadOnlyList = koleksi hanya-baca; View tidak boleh menambah/menghapus pelajaran.
        IReadOnlyList<CropLesson> lessons = game.LessonData.All;
        for (int i = 0; i < lessons.Count; i++)
        {
            CropLesson lesson = lessons[i];
            Rectangle row = BookRowRect(i);
            int stars = game.Lessons.StarsFor(lesson.Id);
            bool seen = game.Lessons.HasSeen(lesson.Id);

            // Latar baris transparan agar mudah dibaca.
            using (SolidBrush rowBack = new(Color.FromArgb(60, 120, 90, 50)))
                g.FillRectangle(rowBack, row);

            // Tombol angka di kiri
            g.DrawString((i + 1).ToString(), _heading, faded, row.X + 10, row.Y + row.Height / 2 - 8);

            // Judul diberi penanda "(hama)" untuk pelajaran hama; fakta hanya dibuka kalau sudah dicoba.
            string label = lesson.IsEvent ? lesson.Title + " (hama)" : lesson.Title;
            g.DrawString(label, _heading, ink, row.X + 30, row.Y + 6);
            g.DrawString(seen ? lesson.Fact : "Belum dicoba. " + lesson.Fact, _small, faded,
                         new RectangleF(row.X + 30, row.Y + 22, row.Width - 110, 22));

            // Tiga bintang di kanan baris: penuh untuk bintang yang didapat, kosong untuk sisanya.
            for (int s = 0; s < 3; s++)
            {
                var center = new PointF(row.Right - 66 + s * 20, row.Y + row.Height / 2f);
                var dest = new RectangleF(center.X - 8, center.Y - 8, 16, 16);
                _assets.DrawSprite(g, s < stars ? "star_full" : "star_empty", dest);
            }
        }

        g.DrawString($"Tingkat: {game.Lessons.GradeName}  ({game.Lessons.TotalStars} bintang)",
                     _title, gold, panel.X + 24, panel.Bottom - 60);
        g.DrawString("Klik baris (atau 1..9) = coba lagi (latihan, kebun tidak berubah)",
                     _small, faded, panel.X + 24, panel.Bottom - 32);
    }

    // Kolom kiri jurnal: daftar quest aktif. Jika kosong, tampilkan petunjuk mencari tanda "!".
    private void DrawQuests(Graphics g, Game game, Rectangle area, Brush ink, Brush faded)
    {
        g.DrawString("Quest aktif", _heading, ink, area.X, area.Y);
        float y = area.Y + 26;

        if (game.Quests.Active.Count == 0)
        {
            g.DrawString("Tidak ada. Cari warga dengan tanda \"!\" di atas kepalanya.", _text, faded,
                         new RectangleF(area.X, y, area.Width, 40));
            return;
        }

        foreach (QuestData quest in game.Quests.Active)
        {
            // QuestLog (Model) yang menilai apakah syarat quest sudah terpenuhi.
            bool done = game.Quests.IsObjectiveMet(quest, game.Player.Inventory);
            _assets.DrawSprite(g, done ? "marker_turnin" : "marker_new", new RectangleF(area.X, y + 1, 10, 14));
            g.DrawString(quest.Title, _heading, ink, area.X + 16, y);
            y += 20;

            // Deskripsi diukur dulu untuk mengetahui tinggi aktual (teks bisa beberapa baris).
            var descArea = new RectangleF(area.X + 16, y, area.Width - 16, 60);
            SizeF size = g.MeasureString(quest.Description, _text, (int)descArea.Width);
            g.DrawString(quest.Description, _text, ink, descArea);
            y += size.Height + 2;

            // ProgressText dihitung QuestLog dari inventory/NPC/item (mis. "3/5 parsnip").
            string progress = game.Quests.ProgressText(quest, game.Player.Inventory, game.Npcs, game.Items);
            using SolidBrush progressBrush = new(done ? Color.FromArgb(60, 130, 50) : Color.FromArgb(150, 90, 40));
            g.DrawString((done ? "Siap! " : "") + progress, _text, progressBrush, area.X + 16, y);
            y += 28;

            // Ruang habis: hentikan daftar (konten selebihnya tidak digambar, bukan error).
            if (y > area.Bottom - 40)
                break;
        }
    }

    // Kolom kanan: daftar warga + potret + hati pertemanan + status sapaan hari ini.
    private void DrawFriends(Graphics g, Game game, Rectangle area, Brush ink, Brush faded)
    {
        g.DrawString("Warga Desa Tandur", _heading, ink, area.X, area.Y);
        float y = area.Y + 28;

        foreach (NpcData npc in game.Npcs.All)
        {
            // Wajah warga (sprite badan bagian atas)
            // Sprite badan digambar 32x64 lalu DIPOTONG 32x32 (clip) agar hanya bagian kepala yang tampak.
            var portraitBox = new RectangleF(area.X, y, 32, 32);
            using (SolidBrush back = new(Color.FromArgb(232, 212, 170)))
                g.FillRectangle(back, portraitBox);
            GraphicsState state = g.Save();
            g.SetClip(portraitBox);
            _assets.DrawSprite(g, $"npc_{npc.Id}_down_0", new RectangleF(area.X, y + 2, 32, 64));
            g.Restore(state);

            g.DrawString(npc.Name, _heading, ink, area.X + 40, y - 2);
            g.DrawString(npc.Role, _small, faded, area.X + 40, y + 16);

            // Hearts = jumlah hati saat ini (0..MaxHearts); gambar penuh/kosong sesuai posisi.
            int hearts = game.Player.Relationships.HeartsWith(npc.Id);
            for (int i = 0; i < Relationships.MaxHearts; i++)
                _assets.DrawSprite(g, i < hearts ? "heart_full" : "heart_empty", new RectangleF(area.X + 40 + i * 15, y + 34, 13, 13));

            bool talked = game.Player.Relationships.HasTalkedToday(npc.Id);
            g.DrawString(talked ? "Sudah disapa hari ini" : "Belum disapa hari ini", _small, faded, area.X + 40, y + 48);
            y += 74;
        }

        g.DrawString("Tip: pegang hasil panen/ikan lalu tekan X di depan warga untuk memberi hadiah.", _small, faded,
                     new RectangleF(area.X, area.Bottom - 34, area.Width, 34));
    }
}
