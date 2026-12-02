namespace FarmGame.UI;

/// <summary>
/// Tampilan di atas dunia (koordinat layar, tidak ikut kamera):
/// jam + tanggal + uang (kanan atas), energi (kanan bawah), toolbar (bawah tengah),
/// layar gelap dan ringkasan akhir hari.
/// </summary>
public class Hud
{
    public const int SlotSize = 48;

    /// <summary>Kotak satu slot toolbar di layar (dipakai PlayingState untuk klik mouse).</summary>
    public static Rectangle ToolbarSlotRect(int index, int capacity)
    {
        int totalWidth = VisibleSlots(capacity) * SlotSize;
        int x0 = (GameConfig.ScreenWidth - totalWidth) / 2;
        int y = GameConfig.ScreenHeight - SlotSize - 14;
        return new Rectangle(x0 + index * SlotSize, y, SlotSize, SlotSize);
    }

    /// <summary>Seluruh bingkai toolbar (termasuk tepi). Klik di sini tidak boleh memakai alat.</summary>
    public static Rectangle ToolbarAreaRect(int capacity)
    {
        int totalWidth = VisibleSlots(capacity) * SlotSize;
        int x0 = (GameConfig.ScreenWidth - totalWidth) / 2;
        int y = GameConfig.ScreenHeight - SlotSize - 14;
        return new Rectangle(x0 - 10, y - 10, totalWidth + 20, SlotSize + 20);
    }

    private readonly IAssetProvider _assets;
    private readonly Font _small = new("Segoe UI", 9f, FontStyle.Bold);
    private readonly Font _normal = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _big = new("Segoe UI", 20f, FontStyle.Bold);

    // Label tombol di bawah tiap slot
    private static readonly string[] SlotLabels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };

    /// <summary>
    /// Jumlah slot yang DIGAMBAR di toolbar. Toolbar dirancang untuk 12 slot di tengah bawah;
    /// kalau tas diperbesar lewat upgrade, sisanya tetap ada dan dilihat lewat menu tas (tombol B).
    /// Semua tempat lain (hover, klik, sorot) WAJIB memakai nilai ini supaya tidak meleset —
    /// dulu crash IndexOutOfRange karena label hanya 12 tapi loop mengikuti Capacity.
    /// </summary>
    public const int VisibleToolbarSlots = 12;

    /// <summary>Jumlah slot toolbar yang tampil: Capacity di-clamp ke jumlah slot fisik toolbar.</summary>
    public static int VisibleSlots(int capacity) => Math.Min(capacity, VisibleToolbarSlots);

    /// <summary>Label tombol slot ke-i (null = tanpa label).</summary>
    public static string? SlotLabel(int index) =>
        index >= 0 && index < SlotLabels.Length ? SlotLabels[index] : null;

    // ---------- MVP 5: widget beranimasi ----------
    private const float BannerSeconds = 3f;
    private const float SavedSeconds = 2.2f;

    private float _shownGold = -1;        // angka uang yang ditampilkan (menggelinding ke angka sebenarnya)
    private float _goldFlash;             // kilat hijau/merah saat uang berubah
    private bool _goldWentUp;
    private string? _bannerTitle;
    private string? _bannerSubtitle;
    private float _bannerTimer;
    private float _savedTimer;
    private float _clock;                 // waktu berjalan untuk animasi kecil
    private int _lastSelected = -1;
    private float _selectAge = 1f;        // detik sejak slot terpilih berganti (slot melompat)

    public Hud(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <summary>Spanduk besar di atas tengah: "Sel, 2 Musim Semi" atau nama lokasi.</summary>
    public void ShowBanner(string title, string? subtitle = null)
    {
        _bannerTitle = title;
        _bannerSubtitle = subtitle;
        _bannerTimer = BannerSeconds;
    }

    /// <summary>Tanda kecil "Tersimpan" di kiri bawah.</summary>
    public void ShowSaved() => _savedTimer = SavedSeconds;

    /// <summary>Dipanggil tiap frame (semua mode), supaya animasi tetap jalan.</summary>
    public void Update(float deltaSeconds, Player player)
    {
        _clock += deltaSeconds;
        _bannerTimer = Math.Max(0, _bannerTimer - deltaSeconds);
        _savedTimer = Math.Max(0, _savedTimer - deltaSeconds);
        _goldFlash = Math.Max(0, _goldFlash - deltaSeconds);
        _selectAge += deltaSeconds;
        if (player.Inventory.SelectedIndex != _lastSelected)
        {
            _lastSelected = player.Inventory.SelectedIndex;
            _selectAge = 0f;
        }

        int gold = player.Wallet.Gold;
        if (_shownGold < 0)
            _shownGold = gold;
        if (Math.Abs(gold - _shownGold) >= 0.5f)
        {
            if (_goldFlash <= 0)
                _goldWentUp = gold > _shownGold;
            _goldFlash = 0.4f;
            // makin jauh selisihnya, makin cepat menggelinding (selesai kira-kira 0,6 detik)
            float step = Math.Max(30f, Math.Abs(gold - _shownGold) * 5f) * deltaSeconds;
            _shownGold = gold > _shownGold ? Math.Min(gold, _shownGold + step) : Math.Max(gold, _shownGold - step);
        }
    }

    /// <summary>Langsung tampilkan angka sebenarnya (setelah memuat simpanan).</summary>
    public void ResetGold() => _shownGold = -1;

    public void Draw(Graphics g, Player player, TimeManager time, bool showToolbar = true, int hoverSlot = -1)
    {
        DrawClock(g, player, time);
        DrawEnergy(g, player.Stamina);
        if (showToolbar)
            DrawToolbar(g, player.Inventory, hoverSlot);
        DrawBanner(g);
        DrawSavedIndicator(g);
    }

    private void DrawBanner(Graphics g)
    {
        if (_bannerTimer <= 0 || _bannerTitle == null)
            return;

        // Masuk dari atas (0,35 detik), diam, lalu memudar di 0,6 detik terakhir
        float age = BannerSeconds - _bannerTimer;
        float slide = Math.Min(1f, age / 0.35f);
        slide = 1f - (1f - slide) * (1f - slide);
        float alpha = Math.Min(1f, _bannerTimer / 0.6f);

        SizeF titleSize = g.MeasureString(_bannerTitle, _big);
        int width = (int)Math.Max(260, titleSize.Width + 60);
        int height = _bannerSubtitle == null ? 52 : 70;
        int x = (GameConfig.ScreenWidth - width) / 2;
        int y = (int)(-height + (height + 18) * slide);

        // MVP 6: gambar lapisan banner SEKALI (cache), tiap frame hanya ditempel dengan alfa yang berubah
        Bitmap layer = BannerLayer(width, height, titleSize.Width);
        using System.Drawing.Imaging.ImageAttributes fade = new();
        fade.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = alpha });
        g.DrawImage(layer, new Rectangle(x, y, width, height), 0, 0, width, height, GraphicsUnit.Pixel, fade);
    }

    // MVP 6: cache bitmap spanduk. Kuncinya (teks, subteks, lebar); berubah hanya saat spanduk baru muncul.
    private Bitmap? _bannerLayer;
    private (string Title, string? Sub, int Width, int Height)? _bannerKey;

    private Bitmap BannerLayer(int width, int height, float titleWidth)
    {
        var key = (_bannerTitle ?? "", _bannerSubtitle, width, height);
        if (_bannerLayer != null && _bannerKey == key)
            return _bannerLayer;

        _bannerLayer?.Dispose();
        _bannerKey = key;
        _bannerLayer = new Bitmap(width, height);
        using Graphics lg = Graphics.FromImage(_bannerLayer);
        UiPanel.Draw(lg, new Rectangle(0, 0, width, height), paper: true);
        using SolidBrush ink = new(Color.FromArgb(70, 45, 25));
        lg.DrawString(_bannerTitle, _big, ink, (width - titleWidth) / 2, 8);
        if (_bannerSubtitle != null)
        {
            SizeF sub = lg.MeasureString(_bannerSubtitle, _small);
            using SolidBrush soft = new(Color.FromArgb(120, 85, 50));
            lg.DrawString(_bannerSubtitle, _small, soft, (width - sub.Width) / 2, 44);
        }
        return _bannerLayer;
    }

    private void DrawSavedIndicator(Graphics g)
    {
        if (_savedTimer <= 0)
            return;
        int alpha = (int)(255 * Math.Min(1f, _savedTimer / 0.5f));
        var box = new Rectangle(12, GameConfig.ScreenHeight - 50, 132, 34);
        using SolidBrush back = new(Color.FromArgb(alpha * 200 / 255, 40, 28, 20));
        g.FillRectangle(back, box);

        // Disket kecil yang berputar pelan
        GraphicsState state = g.Save();
        g.TranslateTransform(box.X + 18, box.Y + 17);
        g.RotateTransform(MathF.Sin(_clock * 6f) * 10f);
        using SolidBrush disk = new(Color.FromArgb(alpha, 90, 150, 220));
        using SolidBrush label = new(Color.FromArgb(alpha, 240, 240, 240));
        g.FillRectangle(disk, -9, -9, 18, 18);
        g.FillRectangle(label, -5, -9, 10, 7);
        g.Restore(state);

        using SolidBrush text = new(Color.FromArgb(alpha, 255, 255, 255));
        g.DrawString("Tersimpan", _normal, text, box.X + 34, box.Y + 7);
    }

    // ---------- MVP 4: pelacak quest (kiri atas) ----------

    public void DrawQuestTracker(Graphics g, IEnumerable<(string Title, string Progress)> quests)
    {
        var list = quests.Take(3).ToList();
        if (list.Count == 0)
            return;

        var box = new Rectangle(8, 8, 290, 30 + list.Count * 36);
        UiPanel.Draw(g, box, paper: false);
        g.DrawString("Quest  (J)", _small, Brushes.Gold, box.X + 14, box.Y + 9);

        int y = box.Y + 26;
        foreach (var (title, progress) in list)
        {
            _assets.DrawSprite(g, "marker_new", new RectangleF(box.X + 14, y + 2, 8, 11));
            g.DrawString(title, _small, Brushes.White, box.X + 28, y);
            using SolidBrush soft = new(Color.FromArgb(230, 210, 170));
            g.DrawString(progress, _small, soft, box.X + 28, y + 15);
            y += 36;
        }
    }

    // ---------- Warna HUD ----------

    private static readonly Color Cream = Color.FromArgb(252, 240, 210);
    private static readonly Color GoldInk = Color.FromArgb(255, 214, 92);
    private static readonly Color Inset = Color.FromArgb(150, 20, 12, 6);
    private static readonly Color SlotFill = Color.FromArgb(246, 232, 196);
    private static readonly Color SlotShade = Color.FromArgb(222, 198, 150);

    // ---------- Jam, tanggal, uang ----------

    private void DrawClock(Graphics g, Player player, TimeManager time)
    {
        var box = new Rectangle(GameConfig.ScreenWidth - 200, 8, 192, 86);
        UiPanel.Draw(g, box, paper: false);

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        DrawSkyWindow(g, new Rectangle(box.X + 12, box.Y + 12, 62, 62), time.TimeOfDay);

        GameDate date = time.Date;
        int textX = box.X + 84;
        DrawOutlined(g, $"{date.DayName}, {date.Day}", _normal, Cream, textX, box.Y + 9);
        using (SolidBrush chip = new(SeasonColor(date.Season)))
            g.FillEllipse(chip, textX + 2, box.Y + 33, 7, 7);
        using (SolidBrush soft = new(Color.FromArgb(214, 190, 150)))
            g.DrawString("Musim " + date.SeasonName, _small, soft, textX + 11, box.Y + 28);
        DrawOutlined(g, time.ClockText, _big, Color.White, textX - 2, box.Y + 42);

        DrawGoldPlaque(g, player, box);
        g.SmoothingMode = old;
    }

    /// <summary>Papan kecil uang di bawah jam, selebar angkanya saja.</summary>
    private void DrawGoldPlaque(Graphics g, Player player, Rectangle clock)
    {
        int shown = _shownGold < 0 ? player.Wallet.Gold : (int)MathF.Round(_shownGold);
        string text = shown.ToString("N0") + " g";
        SizeF size = g.MeasureString(text, _normal);
        int width = (int)size.Width + 44;
        var plaque = new Rectangle(clock.Right - width, clock.Bottom + 2, width, 32);

        UiPanel.Draw(g, plaque, paper: false);
        DrawCoin(g, plaque.X + 10, plaque.Y + 8, 16);

        Color color = _goldFlash > 0 ? (_goldWentUp ? Color.FromArgb(150, 240, 130) : Color.FromArgb(250, 130, 110)) : GoldInk;
        DrawOutlined(g, text, _normal, color, plaque.X + 32, plaque.Y + 6);
    }

    /// <summary>
    /// Jendela langit bundar: warna langit ikut jam, matahari (06-18) / bulan (18-02) berjalan di atas bukit.
    /// </summary>
    private static void DrawSkyWindow(Graphics g, Rectangle r, int timeOfDay)
    {
        float hour = timeOfDay / 60f;   // 6..26
        bool day = hour < 18f;
        float progress = Math.Clamp(day ? (hour - 6f) / 12f : (hour - 18f) / 8f, 0f, 1f);
        (Color top, Color low) = hour switch
        {
            < 7.5f => (Color.FromArgb(120, 150, 210), Color.FromArgb(250, 190, 140)),   // fajar
            < 16.5f => (Color.FromArgb(96, 166, 226), Color.FromArgb(196, 228, 240)),   // siang
            < 18.5f => (Color.FromArgb(110, 100, 170), Color.FromArgb(245, 150, 100)),  // senja
            _ => (Color.FromArgb(22, 28, 64), Color.FromArgb(52, 62, 112)),             // malam
        };

        float horizon = r.Y + r.Height * 0.66f;
        using GraphicsPath window = new();
        window.AddEllipse(r);
        GraphicsState saved = g.Save();
        g.SetClip(window);

        using (LinearGradientBrush sky = new(new RectangleF(r.X, r.Y, r.Width, horizon - r.Y + 1), top, low, LinearGradientMode.Vertical))
            g.FillRectangle(sky, r.X, r.Y, r.Width, horizon - r.Y + 1);

        if (!day)
        {
            using SolidBrush star = new(Color.FromArgb(220, 255, 250, 220));
            g.FillRectangle(star, r.X + 14, r.Y + 14, 2, 2);
            g.FillRectangle(star, r.X + 40, r.Y + 10, 2, 2);
            g.FillRectangle(star, r.X + 48, r.Y + 26, 2, 2);
        }

        // Matahari / bulan di busur di atas cakrawala
        float angle = MathF.PI + progress * MathF.PI;
        float arc = r.Width * 0.38f;
        float cx = r.X + r.Width / 2f + MathF.Cos(angle) * arc;
        float cy = horizon - 8 + MathF.Sin(angle) * arc * 0.7f;   // sedikit di atas bukit supaya fajar & senja tetap terlihat
        if (day)
        {
            using SolidBrush glow = new(Color.FromArgb(80, 255, 240, 170));
            using SolidBrush sun = new(Color.FromArgb(255, 222, 90));
            g.FillEllipse(glow, cx - 10, cy - 10, 20, 20);
            g.FillEllipse(sun, cx - 6, cy - 6, 12, 12);
        }
        else
        {
            using SolidBrush moon = new(Color.FromArgb(245, 238, 205));
            using SolidBrush bite = new(top);
            g.FillEllipse(moon, cx - 6, cy - 6, 12, 12);
            g.FillEllipse(bite, cx - 2, cy - 8, 10, 10);
        }

        // Dua bukit: yang jauh lebih gelap, yang dekat lebih terang
        Color farHill = day ? Color.FromArgb(78, 140, 70) : Color.FromArgb(30, 54, 50);
        Color nearHill = day ? Color.FromArgb(112, 172, 80) : Color.FromArgb(40, 70, 58);
        using (SolidBrush far = new(farHill))
            g.FillEllipse(far, r.X - r.Width * 0.2f, horizon - 6, r.Width * 0.8f, r.Height * 0.6f);
        using (SolidBrush near = new(nearHill))
            g.FillEllipse(near, r.X + r.Width * 0.25f, horizon - 2, r.Width * 1f, r.Height * 0.6f);
        g.Restore(saved);

        // Bingkai kayu bundar
        using Pen ringDark = new(Color.FromArgb(74, 44, 24), 3f);
        using Pen ringLight = new(Color.FromArgb(180, 214, 152, 92), 1.2f);
        g.DrawEllipse(ringDark, r);
        g.DrawEllipse(ringLight, r.X + 2.5f, r.Y + 2.5f, r.Width - 5, r.Height - 5);
    }

    private static Color SeasonColor(Season season) => season switch
    {
        Season.Spring => Color.FromArgb(240, 150, 190),
        Season.Summer => Color.FromArgb(250, 200, 60),
        Season.Fall => Color.FromArgb(220, 110, 50),
        _ => Color.FromArgb(170, 210, 240)
    };

    private static void DrawCoin(Graphics g, float x, float y, float size)
    {
        using SolidBrush edge = new(Color.FromArgb(180, 120, 20));
        using SolidBrush face = new(Color.FromArgb(250, 205, 70));
        using SolidBrush shine = new(Color.FromArgb(255, 245, 190));
        g.FillEllipse(edge, x, y, size, size);
        g.FillEllipse(face, x + 2, y + 2, size - 4, size - 4);
        g.FillEllipse(shine, x + size * 0.28f, y + size * 0.22f, size * 0.22f, size * 0.22f);
    }

    // ---------- Energi ----------

    private void DrawEnergy(Graphics g, Stamina stamina)
    {
        var frame = new Rectangle(GameConfig.ScreenWidth - 44, GameConfig.ScreenHeight - 204, 36, 196);
        UiPanel.Draw(g, frame, paper: false);

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Lencana petir di atas
        var badge = new RectangleF(frame.X + 6, frame.Y + 8, 24, 24);
        using (SolidBrush badgeBack = new(Inset))
            g.FillEllipse(badgeBack, badge);
        PointF[] bolt =
        {
            new(badge.X + 14, badge.Y + 3), new(badge.X + 7, badge.Y + 13), new(badge.X + 12, badge.Y + 13),
            new(badge.X + 9, badge.Y + 21), new(badge.X + 17, badge.Y + 10), new(badge.X + 12, badge.Y + 10)
        };
        using (SolidBrush boltBrush = new(GoldInk))
            g.FillPolygon(boltBrush, bolt);

        // Tabung energi terisi dari bawah
        var tube = new Rectangle(frame.X + 9, frame.Y + 38, 18, frame.Height - 48);
        using (GraphicsPath tubePath = UiPanel.RoundedRect(tube, 8))
        {
            using (SolidBrush back = new(Inset))
                g.FillPath(back, tubePath);

            float ratio = Math.Clamp(stamina.Ratio, 0f, 1f);
            Color color = ratio > 0.5f ? Color.FromArgb(110, 205, 90) : ratio > 0.2f ? Color.FromArgb(240, 196, 60) : Color.FromArgb(225, 70, 55);
            if (ratio <= 0.2f)   // hampir habis: berdenyut
                color = Color.FromArgb((int)(170 + 85 * (0.5f + 0.5f * MathF.Sin(_clock * 8f))), color);

            float filled = tube.Height * ratio;
            GraphicsState saved = g.Save();
            g.SetClip(tubePath);
            using (SolidBrush fill = new(color))
                g.FillRectangle(fill, tube.X, tube.Bottom - filled, tube.Width, filled);
            using (SolidBrush gloss = new(Color.FromArgb(70, 255, 255, 255)))
                g.FillRectangle(gloss, tube.X + 3, tube.Bottom - filled, 4, filled);
            g.Restore(saved);

            using Pen tick = new(Color.FromArgb(110, 0, 0, 0), 1f);
            for (int i = 1; i < 4; i++)
            {
                float y = tube.Bottom - tube.Height * i / 4f;
                g.DrawLine(tick, tube.X + 2, y, tube.Right - 2, y);
            }
        }

        g.SmoothingMode = old;
    }

    // ---------- Toolbar ----------

    private void DrawToolbar(Graphics g, Inventory inventory, int hoverSlot)
    {
        // Toolbar fisik hanya 12 slot walau tas lebih besar (sisanya lewat tombol B).
        int shown = VisibleSlots(inventory.Capacity);
        Rectangle area = ToolbarAreaRect(inventory.Capacity);
        UiPanel.Draw(g, area, paper: false);

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using Font tiny = new("Segoe UI", 7f, FontStyle.Bold);

        for (int i = 0; i < shown; i++)
        {
            Rectangle cell = ToolbarSlotRect(i, inventory.Capacity);
            bool selected = i == inventory.SelectedIndex;

            // Slot terpilih naik sedikit & memantul saat baru dipilih
            int lift = selected ? (int)MathF.Round(5f * Ease.OutBack(Math.Min(1f, _selectAge / 0.25f))) : 0;
            var slot = new Rectangle(cell.X + 2, cell.Y + 2 - lift, cell.Width - 4, cell.Height - 4);

            using (GraphicsPath path = UiPanel.RoundedRect(slot, 6))
            {
                using LinearGradientBrush fill = new(slot, SlotFill, SlotShade, LinearGradientMode.Vertical);
                g.FillPath(fill, path);
                Color edge = selected ? GoldInk : i == hoverSlot ? Color.FromArgb(150, 205, 245) : Color.FromArgb(150, 100, 60);
                using Pen border = new(edge, selected ? 3f : 2f);
                g.DrawPath(border, path);
            }

            ItemStack? stack = inventory.GetSlot(i);
            if (stack != null)
            {
                g.SmoothingMode = SmoothingMode.None;   // ikon pixel art tetap tajam
                DrawStack(g, stack, slot);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }

            string? label = SlotLabel(i);
            if (label != null)
            {
                var badge = new Rectangle(slot.X - 3, slot.Y - 3, 14, 14);
                using (GraphicsPath path = UiPanel.RoundedRect(badge, 4))
                using (SolidBrush back = new(selected ? Color.FromArgb(200, 140, 30) : Color.FromArgb(90, 60, 36)))
                    g.FillPath(back, path);
                SizeF size = g.MeasureString(label, tiny);
                g.DrawString(label, tiny, Brushes.White, badge.X + (badge.Width - size.Width) / 2 + 0.5f, badge.Y);
            }
        }

        // Indikasi tas lebih besar dari toolbar: "+N di tas (B)"
        if (inventory.Capacity > shown)
            DrawOutlined(g, $"+{inventory.Capacity - shown} di tas (B)", _small, Cream, area.Right + 8, area.Y + area.Height / 2 - 8);

        // Nama item terpilih: label melayang di atas slotnya
        if (inventory.SelectedItem != null && inventory.SelectedIndex < shown)
        {
            string name = inventory.SelectedItem.Name;
            if (inventory.SelectedItem is Tool tool)
                name += tool.IsBroken ? "  (HANCUR)" : $"  {tool.Durability}/{tool.MaxDurability}";
            SizeF size = g.MeasureString(name, _small);
            Rectangle cell = ToolbarSlotRect(inventory.SelectedIndex, inventory.Capacity);
            int width = (int)size.Width + 18;
            int x = Math.Clamp(cell.X + cell.Width / 2 - width / 2, 6, GameConfig.ScreenWidth - width - 6);
            var pill = new Rectangle(x, area.Y - 30, width, 22);
            using (GraphicsPath path = UiPanel.RoundedRect(pill, 10))
            using (SolidBrush back = new(Color.FromArgb(225, 48, 30, 18)))
                g.FillPath(back, path);
            g.DrawString(name, _small, Brushes.White, pill.X + 9, pill.Y + 3);
        }

        g.SmoothingMode = old;
    }

    private void DrawStack(Graphics g, ItemStack stack, Rectangle slot)
    {
        // Ikon (polimorfisme: tiap item punya SpriteKey sendiri)
        var icon = new RectangleF(slot.X + (slot.Width - 32) / 2f, slot.Y + (slot.Height - 32) / 2f - 1, 32, 32);
        _assets.DrawSprite(g, stack.Item.SpriteKey, icon);

        if (stack.Quantity > 1)
        {
            string count = stack.Quantity.ToString();
            SizeF size = g.MeasureString(count, _small);
            DrawOutlined(g, count, _small, Color.White, slot.Right - size.Width, slot.Bottom - 16);
        }

        // Bar kecil: penyiram = sisa air (biru), alat lain = daya tahan (hijau/kuning/merah)
        float? meter = stack.Item.MeterRatio;
        if (meter != null)
        {
            using SolidBrush back = new(Color.FromArgb(70, 44, 30));
            using SolidBrush fill = new(stack.Item.MeterColor);
            g.FillRectangle(back, slot.X + 6, slot.Bottom - 7, slot.Width - 12, 4);
            g.FillRectangle(fill, slot.X + 6, slot.Bottom - 7, (slot.Width - 12) * meter.Value, 4);
        }
    }

    // ---------- Akhir hari ----------

    /// <summary>Lapisan hitam di seluruh layar. darkness 0 = tidak ada, 1 = hitam penuh.</summary>
    public void DrawFade(Graphics g, float darkness)
    {
        if (darkness <= 0)
            return;
        using SolidBrush black = new(Color.FromArgb((int)(255 * darkness), 0, 0, 0));
        g.FillRectangle(black, 0, 0, GameConfig.ScreenWidth, GameConfig.ScreenHeight);
    }

    /// <summary>Kartu ringkasan hari di atas layar gelap: kiriman, pendapatan, energi, sapaan pagi.</summary>
    public void DrawDaySummary(Graphics g, DaySummary summary)
    {
        const int MaxShipmentLines = 7;   // kotak 36 slot bisa berisi banyak jenis: batasi baris
        int rows = Math.Max(1, Math.Min(summary.SoldItems.Count, MaxShipmentLines)) + (summary.SoldItems.Count > MaxShipmentLines ? 1 : 0);
        int height = 250 + rows * 24 + (summary.Reason == SleepReason.PassedOut ? 22 : 0);
        var card = new Rectangle((GameConfig.ScreenWidth - 460) / 2, Math.Max(16, (GameConfig.ScreenHeight - height) / 2), 460, height);
        UiPanel.Draw(g, card);

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush soft = new(Color.FromArgb(150, 105, 75));
        using SolidBrush red = new(Color.FromArgb(190, 60, 45));
        using SolidBrush green = new(Color.FromArgb(60, 130, 50));
        int left = card.X + 28, right = card.Right - 28;
        int y = card.Y + 18;

        g.DrawString("Hari selesai", _big, ink, left, y);
        y += 36;
        g.DrawString(summary.EndedDate.ToString(), _small, soft, left + 2, y);
        y += 22;
        if (summary.Reason == SleepReason.PassedOut)
        {
            g.DrawString("Kamu pingsan karena kelelahan...", _small, red, left + 2, y);
            y += 22;
        }

        g.DrawString("Terkirim", _normal, ink, left, y);
        y += 24;
        if (summary.SoldItems.Count == 0)
        {
            g.DrawString("(tidak ada)", _small, soft, left + 12, y);
            y += 24;
        }
        foreach (ShipmentLine line in summary.SoldItems.Take(MaxShipmentLines))
        {
            g.DrawString(line.ItemName, _small, ink, left + 12, y);
            g.DrawString("x" + line.Quantity, _small, soft, left + 220, y);
            DrawRightAligned(g, line.Total + " g", _small, ink, right, y);
            y += 24;
        }
        if (summary.SoldItems.Count > MaxShipmentLines)
        {
            g.DrawString($"... dan {summary.SoldItems.Count - MaxShipmentLines} jenis lainnya", _small, soft, left + 12, y);
            y += 24;
        }

        using (Pen rule = new(Color.FromArgb(120, 150, 105, 75), 1.5f) { DashStyle = DashStyle.Dash })
            g.DrawLine(rule, left, y + 4, right, y + 4);
        y += 12;

        string earned = summary.TotalEarned + " g";
        g.DrawString("Pendapatan", _normal, ink, left, y);
        DrawCoin(g, right - g.MeasureString(earned, _normal).Width - 20, y + 3, 16);
        DrawRightAligned(g, earned, _normal, green, right, y);
        y += 26;
        g.DrawString("Uang sekarang", _small, soft, left, y);
        DrawRightAligned(g, summary.GoldAfter + " g", _small, ink, right, y);
        y += 24;

        g.DrawString("Energi pulih", _small, soft, left, y);
        var bar = new RectangleF(right - 140, y + 4, 140, 10);
        using (SolidBrush back = new(Color.FromArgb(70, 60, 40, 20)))
            g.FillRectangle(back, bar);
        using (SolidBrush fill = new(Color.FromArgb(110, 190, 80)))
            g.FillRectangle(fill, bar.X, bar.Y, bar.Width * Math.Clamp(summary.EnergyRatio, 0f, 1f), bar.Height);
        y += 30;

        string morning = $"Selamat pagi! {summary.NewDate}";
        SizeF morningSize = g.MeasureString(morning, _normal);
        g.DrawString(morning, _normal, green, card.X + (card.Width - morningSize.Width) / 2, y);
        y += 26;
        float blink = 0.6f + 0.4f * MathF.Sin(_clock * 4f);
        using SolidBrush hint = new(Color.FromArgb((int)(255 * blink), 150, 105, 75));
        const string next = "Enter / C untuk lanjut";
        SizeF nextSize = g.MeasureString(next, _small);
        g.DrawString(next, _small, hint, card.X + (card.Width - nextSize.Width) / 2, y);

        g.SmoothingMode = old;
    }

    private static void DrawRightAligned(Graphics g, string text, Font font, Brush brush, float right, float y)
    {
        SizeF size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, right - size.Width, y);
    }

    /// <summary>Teks dengan garis tepi gelap: tetap terbaca di atas rumput, air, atau malam.</summary>
    private static void DrawOutlined(Graphics g, string text, Font font, Color color, float x, float y)
    {
        using SolidBrush edge = new(Color.FromArgb(210, 30, 18, 8));
        g.DrawString(text, font, edge, x - 1, y);
        g.DrawString(text, font, edge, x + 1, y);
        g.DrawString(text, font, edge, x, y - 1);
        g.DrawString(text, font, edge, x, y + 1);
        using SolidBrush brush = new(color);
        g.DrawString(text, font, brush, x, y);
    }
}
