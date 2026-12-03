// =====================================================================
// SUMMARY — CropLessonView.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar layar minigame bercocok tanam — bingkai, langit/tanah, keranjang,
//   kemajuan, nyawa, fakta, dan bintang. Aturan main ada di CropLessonState; gerakan tanaman/tangan
//   digambar oleh widget masing-masing (LessonWidget.Draw), sehingga View ini hanya menyediakan kanvas.
// Ketergantungan: memakai CropLessonState/CropLesson/LessonWidget (Core/States + Farming), IAssetProvider,
//   LessonCanvas, UiPanel, Ease; dipakai oleh CropLessonState.Draw.
// Materi PBO: MVC (View), polymorphism (state.Widget bertipe abstract LessonWidget, Draw di-override),
//   composition (state memiliki widget & lesson), Graphics/GDI+ (path, gradient, clip, transformasi).
// Materi kuliah (referensi): 4 Polymorphism; 6 Association, Composition, dan Aggregation;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Layar minigame bercocok tanam. Hanya MENGGAMBAR bingkainya: langit, potongan tanah, keranjang,
/// kemajuan, nyawa, fakta, bintang. Tanaman & gerakannya digambar widget sendiri (widget.Draw).
///
/// Pelajaran lengkap = panel besar dengan penjelasan. Versi cepat = adegan saja di tengah layar.
/// </summary>
// [MATERI 11 — Model, View, Controller] CropLessonView = View; CropLessonState = Controller (aturan main, fase, input); LessonWidget = Model gerakan.
public class CropLessonView
{
    // Papan adegan 300x300. Versi lengkap: panel 700x470 di tengah, papan di kiri, info di kanan.
    private const int BoardSize = 300;
    private const int PanelWidth = 700;
    private const int PanelHeight = 470;
    private static readonly int PanelX = (GameConfig.ScreenWidth - PanelWidth) / 2;
    private const int PanelY = 50;

    // Palet warna khusus minigame (langit, tanah, daun). static readonly = dibuat sekali, tidak diubah.
    private static readonly Color Sky = Color.FromArgb(168, 214, 236);
    private static readonly Color SkyLow = Color.FromArgb(222, 238, 222);
    private static readonly Color Grass = Color.FromArgb(104, 168, 72);
    private static readonly Color SoilTop = Color.FromArgb(132, 88, 52);
    private static readonly Color SoilDeep = Color.FromArgb(98, 62, 36);
    private static readonly Color Leaf = Color.FromArgb(60, 130, 50);

    private readonly IAssetProvider _assets;
    private readonly Font _title = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Font _heading = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _text = new("Segoe UI", 9.5f);
    private readonly Font _small = new("Segoe UI", 8.5f, FontStyle.Italic);
    private readonly Font _big = new("Segoe UI", 20f, FontStyle.Bold);
    private readonly Font _label = new("Segoe UI", 9f, FontStyle.Bold);

    public CropLessonView(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <summary>Papan adegan (persegi). Semua widget memakai ruang 0..1 di dalam kotak ini.</summary>
    // Dua mode: cepat (di tengah layar, tanpa panel) dan lengkap (di dalam panel, kiri).
    // static karena hanya bergantung pada parameter; CropLessonState memakai rumus yang sama untuk input.
    public static Rectangle BoardRect(bool quick) => quick
        ? new Rectangle((GameConfig.ScreenWidth - BoardSize) / 2, 120, BoardSize, BoardSize)
        : new Rectangle(PanelX + 26, PanelY + 78, BoardSize, BoardSize);

    /// <summary>Posisi mouse -> koordinat papan 0..1 (boleh di luar 0..1 kalau mouse di luar papan).</summary>
    // Konversi ini yang membuat widget tidak peduli ukuran layar: mereka bekerja di ruang 0..1.
    // Contoh: mouse di tengah papan -> (0.5, 0.5). Nilai di luar 0..1 berarti mouse keluar papan.
    public static Vector2 Pointer(Point mouse, bool quick)
    {
        Rectangle b = BoardRect(quick);
        return new Vector2((mouse.X - b.X) / (float)b.Width, (mouse.Y - b.Y) / (float)b.Height);
    }

    // Titik masuk Draw: meredupkan dunia di belakang, lalu memilih tampilan cepat/lengkap.
    public void Draw(Graphics g, CropLessonState state)
    {
        // Lapisan gelap transparan menutupi dunia supaya minigame menonjol (alpha beda per mode).
        using (SolidBrush dim = new(Color.FromArgb(state.IsQuick ? 110 : 150, 10, 8, 4)))
            g.FillRectangle(dim, 0, 0, GameConfig.ScreenWidth, GameConfig.ScreenHeight);

        SmoothingMode oldSmoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (state.IsQuick)
            DrawQuick(g, state);
        else
            DrawFull(g, state);
        g.SmoothingMode = oldSmoothing;
    }

    // ---------- Versi cepat ----------

    // Versi cepat: hanya adegan + judul + kemajuan + petunjuk, tanpa panel penjelasan.
    // Dipakai saat latihan ulang dari Buku Tani (kebun tidak berubah).
    private void DrawQuick(Graphics g, CropLessonState state)
    {
        Rectangle board = BoardRect(quick: true);
        DrawFramedScene(g, state, board);

        // Tag judul di atas papan; lebar mengikuti teks + 36 px padding, dipusatkan.
        SizeF size = g.MeasureString(state.Lesson.Title, _heading);
        var tag = new Rectangle(board.X + (board.Width - (int)size.Width - 36) / 2, board.Y - 44, (int)size.Width + 36, 32);
        UiPanel.DrawTag(g, tag, state.Lesson.Title, _heading);

        DrawProgress(g, state, new Point(board.X, board.Bottom + 16), board.Width);
        // `state.Widget.Hint` = petunjuk sesuai jenis gerakan (mis. \"Tarik ke bawah\").
        DrawCentered(g, state.Widget.Hint + "     Spasi = lewati   Esc = batal", _small, Color.FromArgb(230, 240, 230, 210),
                     board.X + board.Width / 2f, board.Bottom + 50);

        // Kata \"Sempurna!/Panen!\" muncul setelah widget selesai.
        if (state.Widget.IsFinished)
            DrawPopWord(g, board, state.Widget.Stars >= 3 ? "Sempurna!" : "Panen!", state.PhaseSeconds);
    }

    // ---------- Pelajaran lengkap ----------

    // Versi lengkap: panel + judul + cara main + fakta + tip di kanan papan.
    private void DrawFull(Graphics g, CropLessonState state)
    {
        var panel = new Rectangle(PanelX, PanelY, PanelWidth, PanelHeight);
        UiPanel.Draw(g, panel);

        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(150, 105, 75));
        g.DrawString(state.Lesson.Title, _title, ink, PanelX + 26, PanelY + 16);
        g.DrawString(state.Lesson.IsEvent ? "Hama datang ke kebunmu!" : "Pelajaran memanen", _small, faded, PanelX + 28, PanelY + 44);

        Rectangle board = BoardRect(quick: false);
        DrawFramedScene(g, state, board);
        DrawProgress(g, state, new Point(board.X, board.Bottom + 14), board.Width);
        DrawSideInfo(g, state, new Rectangle(board.Right + 28, board.Y - 6, PanelX + PanelWidth - 26 - board.Right - 28, board.Height + 40));

        // Petunjuk bawah berbeda per fase: Intro (mulai), Result (lanjut), Playing (hint widget).
        string hint = state.Phase switch
        {
            CropLessonState.LessonPhase.Intro => "Klik / C = mulai     Spasi = sudah paham     Esc = batal",
            CropLessonState.LessonPhase.Result => "Klik / C = lanjut",
            _ => state.Widget.Hint + "     Esc = batal"
        };
        DrawCentered(g, hint, _small, faded.Color, PanelX + PanelWidth / 2f, PanelY + PanelHeight - 30);

        // Overlay fase: papan ditutup \"Siap?\" saat intro, atau papan hasil + bintang saat selesai.
        if (state.Phase == CropLessonState.LessonPhase.Intro)
            DrawIntro(g, board, state.PhaseSeconds);
        else if (state.Phase == CropLessonState.LessonPhase.Result)
            DrawResult(g, state, board);
    }

    // Kolom kanan: \"Cara main\", kartu fakta, tip, dan bonus tingkat.
    private void DrawSideInfo(Graphics g, CropLessonState state, Rectangle area)
    {
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush leaf = new(Leaf);
        using SolidBrush faded = new(Color.FromArgb(150, 105, 75));
        int y = area.Y;

        g.DrawString("Cara main", _heading, ink, area.X, y);
        y += 20;
        y += DrawWrapped(g, state.Lesson.Goal, _text, ink, area.X, y, area.Width) + 14;

        // Kartu "Tahukah kamu?"
        SizeF factSize = g.MeasureString(state.Lesson.Fact, _text, area.Width - 24);
        var card = new Rectangle(area.X, y, area.Width, (int)factSize.Height + 38);
        using (SolidBrush cardBack = new(Color.FromArgb(70, 120, 170, 90)))
        using (GraphicsPath path = UiPanel.RoundedRect(card, 8))
            g.FillPath(cardBack, path);
        _assets.DrawSprite(g, "lesson_leaf", new RectangleF(card.X + 10, card.Y + 9, 16, 9));
        g.DrawString("Tahukah kamu?", _heading, leaf, card.X + 30, card.Y + 4);
        g.DrawString(state.Lesson.Fact, _text, ink, new RectangleF(card.X + 12, card.Y + 26, card.Width - 24, factSize.Height + 4));
        y = card.Bottom + 12;

        g.DrawString("Tip: " + state.Lesson.Tip, _small, faded, new RectangleF(area.X, y, area.Width, 40));
        y += 40;

        if (state.GradeBonus && !state.Lesson.IsEvent)
            g.DrawString("Tingkatmu: panen +1 buah!", _heading, leaf, area.X, y);
    }

    private int DrawWrapped(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        SizeF size = g.MeasureString(text, font, width);
        g.DrawString(text, font, brush, new RectangleF(x, y, width, size.Height + 4));
        return (int)size.Height;
    }

    private void DrawIntro(Graphics g, Rectangle board, float seconds)
    {
        using (SolidBrush veil = new(Color.FromArgb(150, 250, 240, 215)))
            g.FillRectangle(veil, board);
        float bounce = MathF.Abs(MathF.Sin(seconds * 3f)) * 6f;
        DrawCentered(g, "Siap?", _big, UiPanel.Ink, board.X + board.Width / 2f, board.Y + board.Height / 2f - 26 - bounce);
        DrawCentered(g, "Klik untuk mulai", _text, Color.FromArgb(150, 105, 75), board.X + board.Width / 2f, board.Y + board.Height / 2f + 14);
    }

    private void DrawResult(Graphics g, CropLessonState state, Rectangle board)
    {
        float t = state.PhaseSeconds;
        using (SolidBrush veil = new(Color.FromArgb((int)(200 * Math.Min(1f, t / 0.2f)), 30, 22, 14)))
            g.FillRectangle(veil, board);

        int stars = state.Widget.Stars;
        string title = stars >= 3 ? "Sempurna!" : stars == 2 ? "Bagus!" : "Berhasil!";
        DrawCentered(g, title, _big, Color.White, board.X + board.Width / 2f, board.Y + 70);

        // Bintang melompat masuk satu-satu
        for (int i = 0; i < 3; i++)
        {
            float age = t - 0.15f - i * 0.18f;
            if (age <= 0)
                continue;
            float scale = Ease.OutBack(Math.Min(1f, age / 0.3f));
            float r = 22f * scale;
            var c = new PointF(board.X + board.Width / 2f + (i - 1) * 56, board.Y + 140 - (i == 1 ? 8 : 0));
            _assets.DrawSprite(g, i < stars ? "star_full" : "star_empty", new RectangleF(c.X - r, c.Y - r, r * 2, r * 2));
        }

        if (state.Widget.Mistakes > 0)
            DrawCentered(g, $"Salah {state.Widget.Mistakes}x — coba lagi lewat Buku Tani (J)", _small,
                         Color.FromArgb(230, 230, 215, 200), board.X + board.Width / 2f, board.Y + 196);
        if (t > 0.6f)
            DrawCentered(g, "Klik untuk lanjut", _text, Color.FromArgb(255, 240, 200, 90), board.X + board.Width / 2f, board.Bottom - 40);
    }

    // ---------- Adegan ----------

    /// <summary>Bingkai kayu + langit + potongan tanah + keranjang + widget + pesan.</summary>
    // Semua isi adegan DI-CLIP ke papan, jadi tanaman/tangan tidak bisa menggambar keluar bingkai.
    private void DrawFramedScene(Graphics g, CropLessonState state, Rectangle board)
    {
        // Bingkai kayu 9 px lebih besar dari papan.
        Rectangle frame = board;
        frame.Inflate(9, 9);
        UiPanel.Draw(g, frame, paper: false);

        GraphicsState saved = g.Save();
        g.SetClip(board);
        DrawBackdrop(g, board, state);

        // Papan digambar piksel-tajam (NearestNeighbor) lalu widget menggambar dirinya sendiri.
        g.SmoothingMode = SmoothingMode.None;   // pixel art tetap tajam
        // LessonCanvas = jembatan koordinat 0..1 -> piksel; widget cukup memakai canvas.At()/Px().
        var canvas = new LessonCanvas(g, _assets, board, state.PlantSprite, Environment.TickCount64 / 1000f, _label);
        if (state.Widget.ShowsBasket)
            DrawBasket(g, canvas, state.Widget is SnailWidget);
        // POLYMORFISME: state.Widget bertipe abstract LessonWidget; Draw() yang berjalan adalah milik
        // widget konkret (PullWidget, ScrubWidget, ShooWidget, ...). View tidak tahu jenis gerakannya.
        // [MATERI 4 — Polymorphism] Satu panggilan `state.Widget.Draw(canvas)` -> perilaku beda per subclass.
        state.Widget.Draw(canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // \"Shout\" = gelembung kata dari widget (mis. \"Tarik!\"), hijau/merah sesuai hasil.
        if (state.Widget.Shout is { } shout)
            DrawShout(g, board, shout, state.Widget.LastSuccess);
        g.Restore(saved);

        // Kedipan bingkai: hijau = berhasil, merah = salah
        if (state.Widget.Flash > 0)
        {
            int alpha = (int)(state.Widget.Flash / 0.3f * 220);
            Color color = state.Widget.LastSuccess ? Color.FromArgb(alpha, 140, 230, 110) : Color.FromArgb(alpha, 240, 80, 60);
            using Pen flash = new(color, 5f);
            g.DrawRectangle(flash, board.X - 3, board.Y - 3, board.Width + 6, board.Height + 6);
        }
    }

    // Latar adegan: gradien langit, awan bergerak, lalu tanah dua lapis + kerikil.
    // [MATERI 10 — Windform Pt 2.] GDI+: LinearGradientBrush, FillEllipse, FillRectangle, Random ber-seed tetap.
    private static void DrawBackdrop(Graphics g, Rectangle board, CropLessonState state)
    {
        float groundY = board.Y + board.Height * LessonCanvas.GroundY;
        // Langit hanya sampai garis tanah (GroundY, mis. 0,62 tinggi papan).
        var sky = new RectangleF(board.X, board.Y, board.Width, groundY - board.Y);
        using (LinearGradientBrush skyBrush = new(sky, Sky, SkyLow, LinearGradientMode.Vertical))
            g.FillRectangle(skyBrush, sky);

        // Awan pelan
        // Dua awan berulang: x bergerak dengan waktu lalu dimodulo lebar papan -> kembali dari kiri.
        float seconds = Environment.TickCount64 / 1000f;
        using (SolidBrush cloud = new(Color.FromArgb(200, 255, 255, 255)))
        {
            for (int i = 0; i < 2; i++)
            {
                float x = board.X + ((seconds * 8f + i * 170f) % (board.Width + 120)) - 60;
                float y = board.Y + 24 + i * 34;
                g.FillEllipse(cloud, x, y, 56, 18);
                g.FillEllipse(cloud, x + 14, y - 8, 30, 20);
            }
        }

        // Tanah: dua lapis + kerikil (posisi tetap supaya tidak berkedip)
        // Random(7) = seed tetap: urutan kerikil selalu sama tiap frame, jadi tidak bergetar.
        using (SolidBrush top = new(SoilTop))
            g.FillRectangle(top, board.X, groundY, board.Width, board.Bottom - groundY);
        using (SolidBrush deep = new(SoilDeep))
            g.FillRectangle(deep, board.X, groundY + board.Height * 0.17f, board.Width, board.Bottom);
        using (SolidBrush pebble = new(Color.FromArgb(150, 170, 140, 110)))
        {
            var rng = new Random(7);
            for (int i = 0; i < 18; i++)
            {
                float px = board.X + rng.NextSingle() * board.Width;
                float py = groundY + 10 + rng.NextSingle() * (board.Bottom - groundY - 10);
                g.FillRectangle(pebble, px, py, 4 + rng.Next(4), 3 + rng.Next(3));
            }
        }

        // Rumput di permukaan
        // Rumput = pita hijau + duri kecil tiap 9 px; tinggi duri bervariasi dari (x*7 % 5).
        using (SolidBrush grass = new(Grass))
        {
            g.FillRectangle(grass, board.X, groundY - 4, board.Width, 7);
            for (int x = board.X; x < board.Right; x += 9)
                g.FillRectangle(grass, x, groundY - 8 - (x * 7 % 5), 3, 6);
        }
    }

    /// <summary>Keranjang anyaman (atau ember untuk bekicot) tempat hasil mendarat.</summary>
    private void DrawBasket(Graphics g, LessonCanvas canvas, bool bucket)
    {
        PointF c = canvas.At(LessonCanvas.BasketSpot);
        float w = canvas.Px(0.2f), h = canvas.Px(0.11f);
        PointF[] body =
        {
            new(c.X - w / 2, c.Y - h / 2), new(c.X + w / 2, c.Y - h / 2),
            new(c.X + w * 0.38f, c.Y + h / 2), new(c.X - w * 0.38f, c.Y + h / 2)
        };
        Color fill = bucket ? Color.FromArgb(120, 140, 160) : Color.FromArgb(196, 140, 72);
        using SolidBrush brush = new(fill);
        using Pen outline = new(Color.FromArgb(70, 44, 24), 2f);
        using Pen weave = new(Color.FromArgb(120, 70, 44, 24), 1.5f);
        g.FillPolygon(brush, body);
        for (int i = 1; i < 3; i++)
            g.DrawLine(weave, c.X - w * (0.5f - i * 0.04f), c.Y - h / 2 + i * h / 3, c.X + w * (0.5f - i * 0.04f), c.Y - h / 2 + i * h / 3);
        g.DrawPolygon(outline, body);
        using Pen handle = new(Color.FromArgb(70, 44, 24), 3f);
        g.DrawArc(handle, c.X - w * 0.35f, c.Y - h * 1.3f, w * 0.7f, h * 1.6f, 180, 180);
        canvas.Label(bucket ? "ember" : "keranjang", LessonCanvas.BasketSpot + new Vector2(0, 0.1f), Color.FromArgb(255, 245, 220));
    }

    /// <summary>Gelembung pesan di atas adegan, memantul sedikit saat muncul.</summary>
    private void DrawShout(Graphics g, Rectangle board, string text, bool good)
    {
        SizeF size = g.MeasureString(text, _heading);
        var bubble = new Rectangle((int)(board.X + (board.Width - size.Width) / 2 - 14), board.Y + 10, (int)size.Width + 28, 28);
        using GraphicsPath path = UiPanel.RoundedRect(bubble, 12);
        using SolidBrush back = new(Color.FromArgb(240, 252, 246, 226));
        using Pen border = new(good ? Color.FromArgb(90, 160, 70) : Color.FromArgb(210, 80, 60), 2.5f);
        g.FillPath(back, path);
        g.DrawPath(border, path);
        using SolidBrush ink = new(UiPanel.Ink);
        g.DrawString(text, _heading, ink, bubble.X + 14, bubble.Y + 5);
    }

    private void DrawPopWord(Graphics g, Rectangle board, string word, float seconds)
    {
        float scale = Ease.OutBack(Math.Min(1f, seconds / 0.25f));
        GraphicsState saved = g.Save();
        g.TranslateTransform(board.X + board.Width / 2f, board.Y + board.Height * 0.3f);
        g.ScaleTransform(Math.Max(0.05f, scale), Math.Max(0.05f, scale));
        DrawCentered(g, word, _big, Color.FromArgb(255, 250, 220, 90), 0, 0, outline: true);
        g.Restore(saved);
    }

    // ---------- Kemajuan & nyawa ----------

    /// <summary>Kiri: ikon hasil (terang = sudah, redup = belum). Kanan: hati = kesempatan salah.</summary>
    // Widget melaporkan Needed (target), Done (selesai), MaxMistakes, Mistakes; View hanya menampilkannya.
    private void DrawProgress(Graphics g, CropLessonState state, Point origin, int width)
    {
        LessonWidget widget = state.Widget;
        // Nama sprite mengikuti pelajaran: hama -> pest_<nama>, tanaman -> produce_<cropId>.
        string icon = state.Lesson.IsEvent ? "pest_" + state.Lesson.Pest : "produce_" + state.Lesson.CropId;
        float aspect = LessonCanvas.Aspect(icon);
        for (int i = 0; i < widget.Needed; i++)
        {
            bool done = i < widget.Done;
            // Opacity 1 = sudah dikerjakan, 0,3 = belum (redup).
            _assets.Opacity = done ? 1f : 0.3f;
            var dest = new RectangleF(origin.X + i * 30, origin.Y + 12 - 12 * aspect, 24, 24 * aspect);
            _assets.DrawSprite(g, icon, dest);
        }
        _assets.Opacity = 1f;

        // Hati dari kanan ke kiri: yang hilang (Mistakes) tampil kosong.
        for (int i = 0; i < widget.MaxMistakes; i++)
        {
            bool lost = i < widget.Mistakes;
            var dest = new RectangleF(origin.X + width - 24 - i * 28, origin.Y, 22, 22);
            _assets.DrawSprite(g, lost ? "heart_empty" : "heart_full", dest);
        }
    }

    // ---------- Teks ----------

    // Teks di tengah titik (centerX, centerY). outline=true menggambar bayangan 8 arah
    // (dx/dy -2..2) supaya kata besar tetap terbaca di atas langit/tanah.
    private static void DrawCentered(Graphics g, string text, Font font, Color color, float centerX, float centerY, bool outline = false)
    {
        SizeF size = g.MeasureString(text, font);
        float x = centerX - size.Width / 2, y = centerY - size.Height / 2;
        if (outline)
        {
            using SolidBrush edge = new(Color.FromArgb(230, 50, 30, 15));
            for (int dx = -2; dx <= 2; dx += 2)
                for (int dy = -2; dy <= 2; dy += 2)
                    g.DrawString(text, font, edge, x + dx, y + dy);
        }
        using SolidBrush brush = new(color);
        g.DrawString(text, font, brush, x, y);
    }
}
