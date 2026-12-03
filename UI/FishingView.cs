// =====================================================================
// SUMMARY — FishingView.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar seluruh adegan memancing — pancing di tangan, senar, kail, bayangan
//   ikan, meter tenaga, tanda "!", panel tarik-ulur, ikan melompat, dan kartu tangkapan. Aturan dan
//   angka permainan ada di FishingState/ReelFight; View hanya MEMBACA state lalu menggambar.
// Ketergantungan: memakai FishingState & ReelFight (Fishing), Player, Camera, IAssetProvider,
//   HeldItem, Ease, UiPanel, GameConfig; dipakai oleh FishingState.Draw.
// Materi PBO: MVC (View), composition (state berisi ReelFight/FishData), encapsulation (View membaca
//   property publik ReelFight, tidak mengubahnya), GDI+ (clip, transform, Bezier, gradient).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Gambar memancing (koordinat layar). Hanya MENGGAMBAR; aturannya ada di FishingState dan ReelFight.
/// Pancing di tangan, senar (kendur = melengkung), kail, bayangan ikan, tanda "!",
/// panel tarik-ulur, ikan melompat, dan kartu tangkapan.
/// </summary>
// [MATERI 11 — Model, View, Controller] FishingView = View; FishingState = Controller (fase & input); ReelFight/FishData = Model (angka tarik-ulur).
public class FishingView
{
    // Tata letak panel tarik-ulur: lebar 440, jendela air 72 px.
    private const int PanelWidth = 440;
    private const int WaterHeight = 72;

    private readonly Font _big = new("Segoe UI", 22f, FontStyle.Bold);
    private readonly Font _title = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Font _normal = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _small = new("Segoe UI", 9.5f);
    private readonly Font _heading = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _tiny = new("Segoe UI", 7.5f, FontStyle.Bold);

    // Warna zona tegangan: biru (kendur), hijau (aman), kuning (hati-hati), merah (bahaya).
    private static readonly Color Slack = Color.FromArgb(110, 170, 220);
    private static readonly Color Safe = Color.FromArgb(118, 186, 88);
    private static readonly Color Warning = Color.FromArgb(234, 190, 70);
    private static readonly Color Danger = Color.FromArgb(214, 84, 60);

    // Titik masuk Draw. Semua koordinat di sini adalah koordinat LAYAR (bukan dunia),
    // kecuali yang dikonversi lewat camera.WorldToScreen.
    public void Draw(Graphics g, FishingState state, Player player, Camera camera, IAssetProvider assets)
    {
        float scale = GameConfig.Scale;
        // Bayangan ikan hanya perlu saat menunggu (umpan diam di air).
        if (state.CurrentPhase == FishingState.Phase.Waiting)
            DrawFishShadows(g, state, camera);

        // Pancing selalu digambar; ujungnya dipakai sebagai titik awal senar.
        PointF rodTip = DrawRod(g, state, player, camera, assets);

        // Senar + pelampung hanya keluar pada fase tertentu (saat pancing sudah terlempar).
        bool lineOut = state.CurrentPhase is FishingState.Phase.Casting or FishingState.Phase.Waiting
                                          or FishingState.Phase.Bite or FishingState.Phase.Reeling;
        if (lineOut)
        {
            PointF bobber = BobberOnScreen(state, camera);
            DrawLine(g, rodTip, bobber, state.Fight);
            DrawBobber(g, state, bobber, scale);
        }

        // Overlay berbeda per fase. Ini pola \"state machine\" versi gambar: state menentukan
        // apa yang tampil, View hanya menyediakan gambar untuk tiap fase.
        switch (state.CurrentPhase)
        {
            case FishingState.Phase.Charging:
                DrawPowerMeter(g, state, player, camera);
                break;
            case FishingState.Phase.Bite:
                DrawExclamation(g, state, player, camera);
                break;
            case FishingState.Phase.Reeling:
                DrawReelPanel(g, state, assets);
                break;
            case FishingState.Phase.Leaping:
                DrawLeapingFish(g, state, camera, assets);
                break;
            case FishingState.Phase.ShowingCatch:
                DrawFishOverHead(g, state, camera, assets);
                DrawCatchCard(g, state, assets);
                break;
        }
    }

    // ---------- Pancing & senar ----------

    /// <summary>Sudut pancing (derajat): 0 = tegak, 90 = mengarah ke depan.</summary>
    // Sudut dihitung dari fase + PhaseSeconds (jam animasi fase), sehingga pancing bergerak halus
    // tanpa menyimpan state animasi di View. Ease.OutBack memberi kesan \"kebablasan\" saat dilempar.
    private static float RodAngle(FishingState state)
    {
        float t = state.PhaseSeconds;
        return state.CurrentPhase switch
        {
            FishingState.Phase.Charging => -40f - 35f * state.CastPower,                    // ditarik ke belakang
            FishingState.Phase.Casting => -75f + 150f * Ease.OutBack(t / 0.2f),              // diayun cepat ke depan, sedikit kebablasan
            FishingState.Phase.Waiting => 70f + (state.IsNibbling ? MathF.Sin(t * 50f) * 4f : 0f),
            FishingState.Phase.Bite => 88f + MathF.Sin(t * 40f) * 5f,
            FishingState.Phase.Reeling => 55f + state.Fight!.FishPull * 20f + (state.Fight.IsDanger ? MathF.Sin(t * 60f) * 4f : 0f),
            _ => 15f                                                                           // diangkat
        };
    }

    /// <summary>Gambar pancing di tangan, kembalikan posisi ujungnya di layar (tempat senar mulai).</summary>
    // Transform translate+scale: gambar pancing di ruang dunia (ukuran 16 px-an) lalu diperbesar
    // GameConfig.Scale (3x), sama seperti alat lain yang dipegang pemain.
    private static PointF DrawRod(Graphics g, FishingState state, Player player, Camera camera, IAssetProvider assets)
    {
        float angle = RodAngle(state);
        PointF hand = camera.WorldToScreen(state.HandPosition);
        float scale = GameConfig.Scale;

        // Gambar di ruang dunia (skala) supaya sama persis dengan alat lain yang dipegang pemain
        GraphicsState saved = g.Save();
        g.TranslateTransform(hand.X, hand.Y);
        g.ScaleTransform(scale, scale);
        HeldItem.Draw(g, assets, "held_fishing_rod", Vector2.Zero, angle, player.Facing);
        g.Restore(saved);

        // TipOffset (dari HeldItem) memberi vektor ujung pancing relatif terhadap tangan.
        Vector2 tip = HeldItem.TipOffset(angle, player.Facing) * scale;
        return new PointF(hand.X + tip.X, hand.Y + tip.Y);
    }

    // Posisi pelampung di layar. Saat menggulung, posisi dunia di-Lerp antara tangan dan titik kail:
    // Distance 0 = dekat pemain, 1 = sejauh lemparan. BobberHeight (tinggi terbang) diubah ke piksel.
    private static PointF BobberOnScreen(FishingState state, Camera camera)
    {
        Vector2 world = state.BobberPosition;
        // Saat menggulung, kail ikut mendekat ke pemain sesuai jarak ikan
        if (state.Fight != null)
            world = Vector2.Lerp(state.HandPosition + new Vector2(0, 14), world, Math.Max(0.2f, state.Fight.Distance));

        PointF screen = camera.WorldToScreen(world);
        return new PointF(screen.X, screen.Y - state.BobberHeight * GameConfig.Scale);
    }

    /// <summary>Senar: tegang = lurus dan memerah, kendur = melengkung ke bawah.</summary>
    // Tension 0..1 -> sag (lengkung) 28 px. Bezier dengan dua titik kontrol di 1/3 dan 2/3
    // menghasilkan kurva halus yang menyerupai senar kendur.
    private static void DrawLine(Graphics g, PointF from, PointF to, ReelFight? fight)
    {
        // Tanpa fight (baru melempar) tegangan dianggap 0,6 supaya senar tidak terlalu kendur.
        float tension = fight?.Tension ?? 0.6f;
        float sag = Math.Max(0f, 1f - tension) * 28f;
        Color color = fight is { IsDanger: true } ? Color.FromArgb(240, 255, 150, 140) : Color.FromArgb(230, 245, 245, 245);

        using Pen line = new(color, 1.6f);
        var middle1 = new PointF(from.X + (to.X - from.X) * 0.33f, from.Y + (to.Y - from.Y) * 0.33f + sag);
        var middle2 = new PointF(from.X + (to.X - from.X) * 0.66f, from.Y + (to.Y - from.Y) * 0.66f + sag);
        g.DrawBezier(line, from, middle1, middle2, to);
    }

    // Pelampung merah-putih. `dip` membuatnya tenggelam saat ikan menggigit; bayangan di air
    // hanya digambar kalau pelampung masih di udara (BobberHeight > 0,5).
    private static void DrawBobber(Graphics g, FishingState state, PointF bobber, float scale)
    {
        float r = 2.2f * scale;
        float dip = state.CurrentPhase switch
        {
            FishingState.Phase.Waiting => state.IsNibbling ? 2.5f * scale : MathF.Sin(state.ElapsedSeconds * 3f) * 0.6f * scale,
            FishingState.Phase.Bite => 4.5f * scale,   // tenggelam!
            _ => 0f
        };

        // Bayangan kecil di bawah kail yang sedang terbang
        if (state.BobberHeight > 0.5f)
        {
            using SolidBrush shadow = new(Color.FromArgb(70, 0, 0, 0));
            float groundY = bobber.Y + state.BobberHeight * scale;
            g.FillEllipse(shadow, bobber.X - r, groundY - r * 0.4f, r * 2, r * 0.8f);
        }

        float y = bobber.Y + dip;
        g.FillEllipse(Brushes.White, bobber.X - r, y - r, r * 2, r * 2);
        g.FillPie(Brushes.Red, bobber.X - r, y - r, r * 2, r * 2, 180, 180);
        g.DrawEllipse(Pens.Black, bobber.X - r, y - r, r * 2, r * 2);
    }

    // ---------- Menunggu: bayangan ikan ----------

    /// <summary>Dua bayangan ikan berputar di dekat kail; saat ikan mencicipi umpan, mereka mendekat.</summary>
    private static void DrawFishShadows(Graphics g, FishingState state, Camera camera)
    {
        using SolidBrush shadow = new(Color.FromArgb(80, 10, 30, 50));
        float radius = state.IsNibbling ? 5f : 13f;
        for (int i = 0; i < 2; i++)
        {
            float a = state.ElapsedSeconds * (0.9f + i * 0.4f) + i * 3f;
            Vector2 world = state.BobberPosition + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius * 0.5f + 2f);
            if (!state.IsWaterAt(world))
                continue;   // bayangan ikan hanya di air

            PointF p = camera.WorldToScreen(world);
            float s = GameConfig.Scale;
            g.FillEllipse(shadow, p.X - 5 * s, p.Y - 2 * s, 10 * s, 4 * s);
        }
    }

    // ---------- Isi tenaga ----------

    /// <summary>Tabung tenaga kecil berbingkai kayu di samping kepala pemain.</summary>
    // Tabung tenaga: CastPower 0..1 menentukan tinggi isi dan warna (hijau -> kuning -> merah).
    // Terlalu lama menahan = tenaga penuh (merah) dan lemparan bisa gagal/overpower.
    private void DrawPowerMeter(Graphics g, FishingState state, Player player, Camera camera)
    {
        PointF head = camera.WorldToScreen(new Vector2(player.Position.X + 17, player.Position.Y - 28));
        var frame = new Rectangle((int)head.X, (int)head.Y, 24, 82);
        UiPanel.Draw(g, frame, paper: false);

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var tube = new Rectangle(frame.X + 6, frame.Y + 6, 12, frame.Height - 12);
        using (GraphicsPath path = UiPanel.RoundedRect(tube, 5))
        {
            using (SolidBrush back = new(Color.FromArgb(170, 20, 12, 6)))
                g.FillPath(back, path);
            float fill = tube.Height * state.CastPower;
            Color color = state.CastPower < 0.5f ? Safe : state.CastPower < 0.85f ? Warning : Danger;
            GraphicsState saved = g.Save();
            g.SetClip(path);
            using (SolidBrush bar = new(color))
                g.FillRectangle(bar, tube.X, tube.Bottom - fill, tube.Width, fill);
            using (SolidBrush gloss = new(Color.FromArgb(80, 255, 255, 255)))
                g.FillRectangle(gloss, tube.X + 2, tube.Bottom - fill, 3, fill);
            g.Restore(saved);
        }

        // Label di pil gelap supaya terbaca di atas air
        const string label = "lepas!";
        SizeF size = g.MeasureString(label, _small);
        var pill = new Rectangle(frame.X + frame.Width / 2 - (int)size.Width / 2 - 6, frame.Bottom + 3, (int)size.Width + 12, 18);
        using (GraphicsPath path = UiPanel.RoundedRect(pill, 8))
        using (SolidBrush back = new(Color.FromArgb(210, 48, 30, 18)))
            g.FillPath(back, path);
        g.DrawString(label, _small, Brushes.White, pill.X + 6, pill.Y);
        g.SmoothingMode = old;
    }

    // ---------- Menggigit ----------

    /// <summary>Gelembung bicara berisi "!" yang meletup di atas kepala.</summary>
    // Animasi pop: membesar 0,2 -> 1,4 lalu menyusut ke 1; goyang kiri-kanan cepat saat ikan menggigit.
    private void DrawExclamation(Graphics g, FishingState state, Player player, Camera camera)
    {
        float t = state.PhaseSeconds;
        // mulai dari 0,2 (bukan 0): GDI+ melempar "Parameter is not valid" kalau diskala 0
        float pop = t < 0.12f ? 0.2f + t / 0.12f * 1.2f : 1f + 0.4f * Math.Max(0f, 1f - (t - 0.12f) / 0.2f);
        float wobble = MathF.Sin(t * 25f) * 6f;

        PointF head = camera.WorldToScreen(new Vector2(player.Center.X, player.Position.Y - 30));
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Translate ke kepala, putar (wobble), lalu skala (pop). Semua koordinat bubble jadi lokal.
        GraphicsState saved = g.Save();
        g.TranslateTransform(head.X, head.Y - 18);
        g.RotateTransform(wobble);
        g.ScaleTransform(pop, pop);

        using GraphicsPath bubble = UiPanel.RoundedRect(new Rectangle(-16, -22, 32, 34), 10);
        bubble.AddPolygon(new PointF[] { new(-5, 11), new(5, 11), new(0, 19) });   // ekor menunjuk ke kepala
        using SolidBrush paper = new(UiPanel.Paper);
        using Pen ink = new(UiPanel.Ink, 2.5f);
        g.FillPath(paper, bubble);
        g.DrawPath(ink, bubble);
        using SolidBrush red = new(Color.FromArgb(215, 70, 45));
        SizeF size = g.MeasureString("!", _big);
        g.DrawString("!", _big, red, -size.Width / 2 + 1, -24);
        g.Restore(saved);
        g.SmoothingMode = old;
    }

    // ---------- Tarik-ulur ----------

    // Panel tarik-ulur: judul + gaya ikan + jarak, jendela air (di-clip), ikan, bar tegangan, petunjuk.
    // ReelFight (Model) menyediakan Tension, Distance, FishPull, IsDanger; View tidak mengubahnya.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] View hanya MEMBACA properti publik ReelFight; aturan main tetap di dalam kelas itu.
    private void DrawReelPanel(Graphics g, FishingState state, IAssetProvider assets)
    {
        // `!` = null-forgiving: panel ini hanya dipanggil saat fase Reeling, ketika Fight pasti ada.
        ReelFight fight = state.Fight!;
        float seconds = state.ElapsedSeconds;
        int x = (GameConfig.ScreenWidth - PanelWidth) / 2;
        const int y = 56;

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        UiPanel.Draw(g, new Rectangle(x - 18, y - 14, PanelWidth + 36, WaterHeight + 150), paper: false);

        // Judul + gaya ikan (pil) + jarak
        g.DrawString("Tarik-ulur!", _normal, Brushes.White, x, y);
        DrawChip(g, "Ikan " + fight.StyleName.ToLowerInvariant(), x + 96, y + 1, Color.FromArgb(200, 120, 160, 90));
        string distance = $"{fight.Distance * 10f:0.0} m";
        SizeF distSize = g.MeasureString(distance, _normal);
        using (SolidBrush soft = new(Color.FromArgb(214, 190, 150)))
            g.DrawString("jarak", _small, soft, x + PanelWidth - distSize.Width - 42, y + 2);
        g.DrawString(distance, _normal, Brushes.White, x + PanelWidth - distSize.Width, y);

        // Jendela bawah air
        // Semua isi air (gradien, sinar, rumput, ikan) di-clip ke persegi membulat `window`,
        // sehingga sprite ikan tidak bisa menimpa bingkai panel.
        var water = new Rectangle(x, y + 28, PanelWidth, WaterHeight);
        using GraphicsPath window = UiPanel.RoundedRect(water, 8);
        GraphicsState saved = g.Save();
        g.SetClip(window);
        DrawUnderwater(g, water, seconds);

        // Posisi ikan: Distance 0..1 dipetakan ke 30..lebar-50; FishPull membuatnya bergetar vertikal.
        float fishX = water.X + 30 + fight.Distance * (PanelWidth - 80);
        float struggle = MathF.Sin(seconds * 14f) * fight.FishPull * 6f;
        float fishY = water.Y + WaterHeight / 2f + struggle;
        bool jumping = fight.IsFishJumping;
        if (!jumping)
        {
            // Ikan di dalam air: gelembung + senar diagonal + sprite (NearestNeighbor agar tajam).
            DrawBubbles(g, fishX + 6, fishY - 4, seconds, water.Y);
            using Pen line = new(fight.IsDanger ? Danger : Color.FromArgb(230, 245, 245, 245), 1.5f);
            g.DrawLine(line, water.X + 4, water.Y, fishX + 2, fishY);
            g.SmoothingMode = SmoothingMode.None;
            assets.DrawSprite(g, "fish_" + state.Fish!.Id, new RectangleF(fishX - 4, fishY - 18, 36, 36));
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }
        g.Restore(saved);
        using (Pen rim = new(Color.FromArgb(200, 20, 12, 6), 2f))
            g.DrawPath(rim, window);

        if (jumping)   // ikan melompat keluar air: digambar di luar jendela supaya tidak terpotong
        {
            float leap = water.Y - 10 - MathF.Abs(MathF.Sin(seconds * 6f)) * 22f;
            using Pen line = new(Color.FromArgb(230, 245, 245, 245), 1.5f);
            g.DrawLine(line, water.X + 4, water.Y, fishX + 2, leap + 4);
            g.SmoothingMode = SmoothingMode.None;
            assets.DrawSprite(g, "fish_" + state.Fish!.Id, new RectangleF(fishX - 4, leap - 18, 36, 36));
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        DrawTensionGauge(g, fight, x, water.Bottom + 16, seconds);
        DrawReelHint(g, fight, x, water.Bottom + 66);
        g.SmoothingMode = old;
    }

    /// <summary>Air dari terang ke gelap, sinar matahari menembus, pasir dan rumput laut bergoyang.</summary>
    // Semua gerakan memakai `seconds` (ElapsedSeconds): fungsi Sin membuat gambar beranimasi
    // tanpa menyimpan posisi apa pun.
    // [MATERI 10 — Windform Pt 2.] GDI+: LinearGradientBrush, FillPolygon sinar, DrawBezier rumput, DrawLine gelombang.
    private static void DrawUnderwater(Graphics g, Rectangle water, float seconds)
    {
        using (LinearGradientBrush deep = new(water, Color.FromArgb(104, 176, 214), Color.FromArgb(34, 78, 126), LinearGradientMode.Vertical))
            g.FillRectangle(deep, water);

        using (SolidBrush ray = new(Color.FromArgb(28, 255, 255, 230)))
        {
            for (int i = 0; i < 4; i++)
            {
                float rx = water.X + 40 + i * 110 + MathF.Sin(seconds * 0.6f + i) * 10f;
                g.FillPolygon(ray, new PointF[] { new(rx, water.Y), new(rx + 26, water.Y), new(rx - 10, water.Bottom), new(rx - 40, water.Bottom) });
            }
        }

        using (SolidBrush sand = new(Color.FromArgb(196, 172, 120)))
            g.FillRectangle(sand, water.X, water.Bottom - 7, water.Width, 7);
        using (Pen weed = new(Color.FromArgb(70, 140, 80), 3f))
        {
            for (int i = 0; i < 6; i++)
            {
                float wx = water.X + 26 + i * 78 + (i % 2) * 20;
                float sway = MathF.Sin(seconds * 1.8f + i) * 4f;
                g.DrawBezier(weed, wx, water.Bottom - 6, wx + sway, water.Bottom - 16, wx - sway, water.Bottom - 26, wx + sway * 1.5f, water.Bottom - 34 + (i % 3) * 4);
            }
        }

        // Permukaan air bergelombang
        using Pen surface = new(Color.FromArgb(160, 235, 248, 255), 2f);
        for (int i = 0; i < water.Width; i += 20)
        {
            float wave = MathF.Sin(seconds * 3f + i * 0.2f) * 1.5f;
            g.DrawLine(surface, water.X + i, water.Y + 3 + wave, water.X + i + 10, water.Y + 3 - wave);
        }
    }

    /// <summary>Gelembung kecil naik dari mulut ikan.</summary>
    private static void DrawBubbles(Graphics g, float x, float y, float seconds, float surface)
    {
        using Pen bubble = new(Color.FromArgb(170, 230, 245, 255), 1.2f);
        for (int i = 0; i < 3; i++)
        {
            float age = (seconds * 0.9f + i * 0.33f) % 1f;
            float by = y - age * (y - surface - 4);
            float bx = x + MathF.Sin(age * 8f + i) * 3f;
            float r = 1.5f + age * 2f;
            g.DrawEllipse(bubble, bx - r, by - r, r * 2, r * 2);
        }
    }

    /// <summary>Bar tegangan: biru = kendur, hijau = pas, kuning = hati-hati, merah = hampir putus.</summary>
    // Zona dihitung dari konstanta ReelFight (SlackLimit..1) dan skala `max` (1,3). Local function
    // Zone/ZoneLabel dipakai agar penulisan empat zona tidak berulang.
    private void DrawTensionGauge(Graphics g, ReelFight fight, int x, int y, float seconds)
    {
        const int height = 14;
        const float max = 1.3f;
        var track = new Rectangle(x, y, PanelWidth, height);
        using GraphicsPath path = UiPanel.RoundedRect(track, 6);

        GraphicsState saved = g.Save();
        g.SetClip(path);
        void Zone(float from, float to, Color color)
        {
            using SolidBrush brush = new(color);
            g.FillRectangle(brush, x + from / max * PanelWidth, y, (to - from) / max * PanelWidth + 1, height);
        }
        Zone(0f, ReelFight.SlackLimit, Slack);
        Zone(ReelFight.SlackLimit, 0.85f, Safe);
        Zone(0.85f, 1f, Warning);
        Zone(1f, max, Danger);
        using (SolidBrush shine = new(Color.FromArgb(60, 255, 255, 255)))
            g.FillRectangle(shine, x, y, PanelWidth, height / 3);
        g.Restore(saved);
        using (Pen rim = new(Color.FromArgb(200, 20, 12, 6), 2f))
            g.DrawPath(rim, path);

        // Label zona kecil di bawah bar
        using (SolidBrush soft = new(Color.FromArgb(214, 190, 150)))
        {
            void ZoneLabel(string text, float from, float to)
            {
                SizeF size = g.MeasureString(text, _tiny);
                g.DrawString(text, _tiny, soft, x + (from + to) / 2f / max * PanelWidth - size.Width / 2, y + height + 2);
            }
            ZoneLabel("kendur", 0f, ReelFight.SlackLimit + 0.05f);
            ZoneLabel("pas", ReelFight.SlackLimit, 0.85f);
            ZoneLabel("putus!", 1f, max);
        }

        // Penanda segitiga di atas bar (bergetar saat bahaya)
        float shake = fight.IsDanger ? MathF.Sin(seconds * 70f) * 2f : 0f;
        float nx = x + Math.Clamp(fight.Tension / max, 0f, 1f) * PanelWidth + shake;
        PointF[] arrow = { new(nx - 7, y - 10), new(nx + 7, y - 10), new(nx, y + 1) };
        using SolidBrush cream = new(UiPanel.Paper);
        using Pen ink = new(UiPanel.Ink, 2f);
        g.FillPolygon(cream, arrow);
        g.DrawPolygon(ink, arrow);
        g.DrawLine(ink, nx, y + 1, nx, y + height);
    }

    /// <summary>Status + tombol: [C] tahan = gulung, lepas = ulur.</summary>
    private void DrawReelHint(Graphics g, ReelFight fight, int x, int y)
    {
        string status = fight.IsReeling ? "Menggulung..." : "Mengulur...";
        using (SolidBrush statusBrush = new(fight.IsReeling ? Color.FromArgb(255, 214, 92) : Color.FromArgb(150, 200, 240)))
            g.DrawString(status, _normal, statusBrush, x, y);

        const string text = "/ klik:  tahan = gulung,  lepas = ulur";
        float hx = x + PanelWidth - g.MeasureString(text, _small).Width - 22;
        DrawKeycap(g, "C", hx, y + 1);
        g.DrawString(text, _small, Brushes.White, hx + 22, y + 1);
    }

    private void DrawKeycap(Graphics g, string key, float x, float y)
    {
        var cap = new Rectangle((int)x, (int)y, 18, 18);
        using GraphicsPath path = UiPanel.RoundedRect(cap, 4);
        using SolidBrush face = new(UiPanel.Paper);
        using Pen edge = new(Color.FromArgb(150, 100, 60), 1.5f);
        g.FillPath(face, path);
        g.DrawPath(edge, path);
        using SolidBrush ink = new(UiPanel.Ink);
        SizeF size = g.MeasureString(key, _tiny);
        g.DrawString(key, _tiny, ink, x + (18 - size.Width) / 2, y + 2);
    }

    /// <summary>Pil kecil berwarna dengan teks putih.</summary>
    private void DrawChip(Graphics g, string text, float x, float y, Color color)
    {
        SizeF size = g.MeasureString(text, _small);
        var chip = new Rectangle((int)x, (int)y, (int)size.Width + 14, 20);
        using GraphicsPath path = UiPanel.RoundedRect(chip, 9);
        using SolidBrush back = new(color);
        g.FillPath(back, path);
        g.DrawString(text, _small, Brushes.White, chip.X + 7, chip.Y + 1);
    }

    // ---------- Tertangkap ----------

    // Angka tangkapan (ukuran, gaya) berasal dari state/FishData; kartu hanya menggambar.
    // [MATERI 6 — Association, Composition, dan Aggregation] FishingState memiliki FishData & ReelFight; View menerima referensinya untuk dibaca.
    private static void DrawLeapingFish(Graphics g, FishingState state, Camera camera, IAssetProvider assets)
    {
        // Posisi dunia -> layar, lalu sprite diputar 720 derajat/detik (dua putaran) selama melompat.
        PointF p = camera.WorldToScreen(state.LeapingFishPosition);
        float size = 14 * GameConfig.Scale;
        GraphicsState saved = g.Save();
        g.TranslateTransform(p.X, p.Y);
        g.RotateTransform(state.PhaseSeconds * 720f);   // berputar di udara
        assets.DrawSprite(g, "fish_" + state.Fish!.Id, new RectangleF(-size / 2, -size / 2, size, size));
        g.Restore(saved);
    }

    /// <summary>Pemain mengangkat ikan tinggi-tinggi.</summary>
    private static void DrawFishOverHead(Graphics g, FishingState state, Camera camera, IAssetProvider assets)
    {
        float size = 14 * GameConfig.Scale;
        float bob = MathF.Sin(state.PhaseSeconds * 5f) * 3f;
        PointF p = camera.WorldToScreen(state.HandPosition - new Vector2(0, 16));
        assets.DrawSprite(g, "fish_" + state.Fish!.Id, new RectangleF(p.X - size / 2, p.Y - size / 2 + bob, size, size));
    }

    /// <summary>Kartu tangkapan: kertas berbingkai kayu, ikan di medali air, ukuran & gaya, fakta.</summary>
    // Seluruh kartu digambar di origin (0,0) lalu di-translate ke tengah layar dan diskala dengan
    // Pose dari CardAnimator (animasi kartu muncul/membalik).
    private void DrawCatchCard(Graphics g, FishingState state, IAssetProvider assets)
    {
        FishData fish = state.Fish!;
        const int width = 400, height = 268;
        float cx = GameConfig.ScreenWidth / 2f, cy = GameConfig.ScreenHeight / 2f + 30;

        // Pose = hasil animator (ScaleX/ScaleY), bukan dihitung di View.
        Pose pose = state.CardAnimator.Pose;
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        GraphicsState saved = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(pose.ScaleX, pose.ScaleY);

        var card = new Rectangle(-width / 2, -height / 2, width, height);
        UiPanel.Draw(g, card);
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(150, 105, 75));

        // Pita judul menempel di tepi atas
        const string title = "Tangkapan baru!";
        SizeF titleSize = g.MeasureString(title, _normal);
        var tag = new Rectangle(-(int)titleSize.Width / 2 - 18, card.Y - 14, (int)titleSize.Width + 36, 30);
        UiPanel.DrawTag(g, tag, title, _normal);

        // Medali air dengan sinar berputar di belakang ikan
        var medal = new RectangleF(card.X + 24, card.Y + 30, 116, 116);
        PointF center = new(medal.X + medal.Width / 2, medal.Y + medal.Height / 2);
        using (SolidBrush ray = new(Color.FromArgb(60, 240, 190, 70)))
        {
            float rayAngle = state.PhaseSeconds * 30f;
            for (int i = 0; i < 10; i++)
                g.FillPie(ray, center.X - 72, center.Y - 72, 144, 144, rayAngle + i * 36f, 14f);
        }
        using (LinearGradientBrush water = new(medal, Color.FromArgb(160, 212, 236), Color.FromArgb(70, 140, 196), LinearGradientMode.Vertical))
            g.FillEllipse(water, medal);
        using (Pen ring = new(Color.FromArgb(150, 100, 60), 3f))
            g.DrawEllipse(ring, medal);
        float bob = MathF.Sin(state.PhaseSeconds * 4f) * 3f;
        g.SmoothingMode = SmoothingMode.None;
        assets.DrawSprite(g, "fish_" + fish.Id, new RectangleF(center.X - 44, center.Y - 44 + bob, 88, 88));
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Nama + dua keterangan
        float textX = medal.Right + 22;
        g.DrawString(fish.Name, _title, ink, textX, card.Y + 38);
        DrawStat(g, "Ukuran", $"{state.CaughtSizeCm} cm", textX, card.Y + 74);
        DrawStat(g, "Gaya melawan", state.Fight?.StyleName ?? "-", textX, card.Y + 110);

        // Kartu "Tahukah kamu?" (sama dengan minigame bertani)
        SizeF factSize = g.MeasureString(fish.Fact, _small, width - 64);
        var factCard = new Rectangle(card.X + 20, card.Y + 158, width - 40, (int)factSize.Height + 32);
        using (GraphicsPath path = UiPanel.RoundedRect(factCard, 8))
        using (SolidBrush back = new(Color.FromArgb(70, 120, 170, 90)))
            g.FillPath(back, path);
        using (SolidBrush leaf = new(Color.FromArgb(60, 130, 50)))
            g.DrawString("Tahukah kamu?", _heading, leaf, factCard.X + 12, factCard.Y + 4);
        g.DrawString(fish.Fact, _small, ink, new RectangleF(factCard.X + 12, factCard.Y + 22, factCard.Width - 24, factSize.Height + 4));

        const string hint = "Klik / C = lanjut";
        SizeF hintSize = g.MeasureString(hint, _small);
        g.DrawString(hint, _small, faded, -hintSize.Width / 2, card.Bottom - 26);

        g.Restore(saved);
        g.SmoothingMode = old;
    }

    /// <summary>Label kecil pudar di atas nilai tebal ("Ukuran" / "42 cm").</summary>
    private void DrawStat(Graphics g, string label, string value, float x, float y)
    {
        using SolidBrush faded = new(Color.FromArgb(150, 105, 75));
        using SolidBrush ink = new(UiPanel.Ink);
        g.DrawString(label, _tiny, faded, x, y);
        g.DrawString(value, _normal, ink, x, y + 12);
    }
}
