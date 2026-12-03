// =====================================================================
// SUMMARY — TitleState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: layar judul "TANDUR" — pilihan Lanjutkan (kalau ada simpanan), Main Baru, Keluar.
//   Latar belakangnya dunia sungguhan: kamera bergeser bolak-balik di atas kebun pagi hari, kupu-kupu dan
//   burung tetap hidup (lokasi tetap di-Update). Logo digambar manual dengan Font + brush GDI+.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Time, Camera,
//   CurrentLocation, ContinueGame, StartNewGame, RequestExit, DrawWorldOnly, Toasts), MenuList (UI),
//   SaveSystem (static HasSave). Dipakai oleh: Game — state AWAL di konstruktor Game (Core/Game.cs:
//   `_state = new TitleState(this)`) dan Game.ReturnToTitle() (dipanggil menu jeda di PauseState.cs).
//   Keluar: ContinueGame/StartNewGame → PlayingState; RequestExit → keluar aplikasi.
// Materi PBO: inheritance + override, komposisi (MenuList, Font), static member, readonly, `using`
//   statement & IDisposable (sumber daya GDI+), transformasi GDI+ (Translate/Rotate/Save/Restore),
//   modulo bolak-balik (ping-pong).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Layar judul (MVP 5). Latarnya kebun sungguhan: kamera bergeser pelan di atas kebun pagi hari,
/// kupu-kupu dan burung tetap hidup. Pilihan: Lanjutkan (kalau ada simpanan), Main Baru, Keluar.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] TitleState : GameState — mewarisi kontrak abstract Update/Draw; Game memanggilnya lewat tipe dasar GameState.
// [MATERI 11 — Model, View, Controller] TitleState = Controller layar judul: membaca input menu, memerintah Game (Model), MenuList menggambar (View).
public class TitleState : GameState
{
    private const float PanSpeed = 9f;   // piksel logis per detik
    // const = nilai tetap yang ditanam saat compile; kecepatan geser latar tidak perlu diubah runtime.
    // (Arti keyword const/readonly: lihat Entities/Components/Stamina.cs.)

    // Komposisi: state MEMILIKI MenuList (UI/MenuList.cs), bukan mewarisinya. MenuList yang tahu cara
    // menggambar baris menu dan membaca W/S/Enter; TitleState hanya memakai hasil Update()-nya (indeks).
    private readonly MenuList _menu = new();
    private readonly bool _hasSave;
    // disalin SEKALI saat state dibuat; dipakai untuk menonaktifkan "Lanjutkan".
    private readonly Font _logoFont = new("Segoe UI Black", 54f, FontStyle.Bold);
    private readonly Font _taglineFont = new("Segoe UI", 13f, FontStyle.Italic | FontStyle.Bold);
    private readonly Font _smallFont = new("Segoe UI", 9f, FontStyle.Bold);
    // _clock = jam animasi lokal (detik) untuk goyangan logo & geser kamera; _panX = posisi kamera saat ini.
    private float _clock;
    private float _panX;

    // Konstruktor: `base(game)` = constructor chaining ke GameState (menyimpan referensi Game).
    // SaveSystem.HasSave hanya mengecek keberadaan file simpanan (File.Exists), bukan isinya — file rusak
    // baru ketahuan saat ContinueGame() membaca. MenuList.Add mengembalikan `this` (fluent) sehingga bisa
    // dirangkai; item "Lanjutkan" yang disabled otomatis dilewati saat navigasi.
    public TitleState(Game game) : base(game)
    {
        _hasSave = SaveSystem.HasSave;
        _menu.Add("Lanjutkan", _hasSave).Add("Main Baru").Add("Keluar");
    }

    // Dipanggil TEPAT sekali oleh Game.ChangeState() saat state ini dipasang (constructor Game dan
    // ReturnToTitle). Tugasnya: hentikan jam game (Game.Time.Pause) dan hentikan pemain. Tanpa ini,
    // jam dan animasi dunia bisa terus berjalan di balik layar judul.
    // Exit() tidak di-override: pembersihan dilakukan Enter() state berikutnya (PlayingState.Resume jam).
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }

    // Update tiap frame dari Game.Update. Tiga hal: (1) animasi latar, (2) input menu, (3) aksi pilihan.
    // Catatan penting: TitleState TIDAK memanggil ChangeState sendiri. Game.ContinueGame()/StartNewGame()
    // yang di dalamnya memanggil ChangeState(new PlayingState(...)); RequestExit hanya menyalakan flag
    // yang dibaca game loop untuk menutup form. Jadi perpindahan mode tetap lewat satu pintu (Game).
    public override void Update(float deltaSeconds)
    {
        _clock += deltaSeconds;

        // Kamera bergeser ke kanan lalu balik lagi (bolak-balik)
        // Matematika ping-pong: (waktu * kecepatan) modulo 2*maxX menghasilkan 0..2*maxX; kalau nilainya
        // melewati maxX, rumus `maxX*2 - _panX` membalik arah sehingga kamera kembali ke kiri. Hasilnya
        // gerakan bolak-balik tanpa perlu menyimpan arah (bool) dan tanpa if yang menumpuk.
        int maxX = Game.CurrentLocation.Map.PixelWidth - GameConfig.ViewWidth;
        _panX = (_clock * PanSpeed) % (maxX * 2);
        float x = _panX < maxX ? _panX : maxX * 2 - _panX;
        Game.Camera.SetPosition(new Vector2(x, 4 * GameConfig.TileSize));
        // Update lokasi tetap dipanggil supaya animasi dunia (kupu-kupu, air, NPC) hidup di latar judul.
        Game.CurrentLocation.Update(deltaSeconds);

        // [MATERI 9 — Winform GUI, OOP, dan Event] Tombol keyboard berasal dari event KeyDown/KeyUp di GameForm → InputManager; di sini state hanya membaca statusnya (polling).
        // MenuList.Update mengembalikan indeks yang DIPILIH pada frame ini, atau -1 kalau belum ada konfirmasi.
        int chosen = _menu.Update(deltaSeconds, Game.Input);
        if (chosen == 0)
        {
            // ContinueGame mengembalikan false kalau file tidak ada/rusak; state TETAP di layar judul
            // dan pemain diberi pesan — bukan crash.
            if (!Game.ContinueGame())
                Game.Notify("File simpanan rusak atau tidak bisa dibaca.", false);
        }
        else if (chosen == 1)
        {
            // Main Baru: Game membuat dunia baru, memberi barang awal, lalu ChangeState(new PlayingState).
            Game.StartNewGame();
        }
        else if (chosen == 2)
        {
            // Keluar: hanya menyalakan ExitRequested; form ditutup oleh game loop (bukan ChangeState).
            Game.RequestExit();
        }
    }

    // Draw dipanggil Game.Draw tiap repaint. Urutan lapisan: dunia (tanpa HUD) → lapisan gelap →
    // logo → menu → petunjuk → toast. DrawWorldOnly (bukan DrawWorldAndHud) dipilih karena layar judul
    // tidak boleh menampilkan toolbar/energi/uang milik gameplay.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldOnly(g);

        // Lapisan gelap tipis supaya tulisan terbaca
        // using = objek GDI+ (SolidBrush) dibuang segera setelah dipakai; GDI+ resource tidak dikelola GC.
        using (SolidBrush dim = new(Color.FromArgb(70, 10, 20, 30)))
            g.FillRectangle(dim, 0, 0, GameConfig.ScreenWidth, GameConfig.ScreenHeight);

        DrawLogo(g);
        _menu.Draw(g, GameConfig.ScreenWidth / 2, 280);

        string hint = _hasSave ? "W/S pilih  -  Enter pilih" : "Belum ada simpanan. Pilih Main Baru untuk mulai.";
        SizeF size = g.MeasureString(hint, _smallFont);
        g.DrawString(hint, _smallFont, Brushes.White, (GameConfig.ScreenWidth - size.Width) / 2, GameConfig.ScreenHeight - 34);
        Game.Toasts.Draw(g);
    }

    /// <summary>Judul "TANDUR" dengan bayangan tebal, naik-turun pelan, dan daun kecil di atas huruf.</summary>
    // Semua gambar di sini GDI+ murni (Graphics, Font, Brush) — tidak ada kontrol WinForms; pembahasan
    // Graphics/double buffer ada di UI/GameForm.cs dan Rendering/Renderer.cs.
    // `bob` = MathF.Sin membuat gerak naik-turun halus; sinus menghasilkan -1..1 sehingga logo terasa hidup.
    private void DrawLogo(Graphics g)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        const string title = "TANDUR";
        float bob = MathF.Sin(_clock * 1.6f) * 4f;
        SizeF size = g.MeasureString(title, _logoFont);
        float x = (GameConfig.ScreenWidth - size.Width) / 2;
        float y = 70 + bob;

        // Bayangan/outline palsu: teks digambar berulang pada offset -3..+3 (kiri-kanan) dan -3..+6
        // (atas-bawah). Tidak ada API outline di GDI+, jadi tumpukan teks gelap inilah caranya.
        using SolidBrush outline = new(Color.FromArgb(70, 40, 20));
        for (int dx = -3; dx <= 3; dx += 3)
            for (int dy = -3; dy <= 6; dy += 3)
                g.DrawString(title, _logoFont, outline, x + dx, y + dy);
        // Gradien vertikal = isi huruf; MeasureString di atas menentukan kotak gradien agar pas dengan teks.
        using LinearGradientBrush fill = new(new RectangleF(x, y, size.Width, size.Height),
            Color.FromArgb(255, 236, 140), Color.FromArgb(240, 150, 50), LinearGradientMode.Vertical);
        g.DrawString(title, _logoFont, fill, x, y);

        // daun kecil di atas huruf pertama
        // Save/Restore = menyimpan lalu memulihkan seluruh state Graphics (transform, smoothing, clip).
        // Tanpa Restore, Translate/Rotate di bawah akan ikut memengaruhi gambar tagline sesudahnya.
        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(x + 28, y + 12);
        g.RotateTransform(-30 + MathF.Sin(_clock * 2.5f) * 8f);
        using SolidBrush leaf = new(Color.FromArgb(120, 200, 80));
        g.FillEllipse(leaf, -6, -18, 12, 20);
        g.Restore(state);

        const string tagline = "Kehidupan di kebun Kakek Wiryo";
        SizeF tag = g.MeasureString(tagline, _taglineFont);
        using SolidBrush shadow = new(Color.FromArgb(160, 0, 0, 0));
        g.DrawString(tagline, _taglineFont, shadow, (GameConfig.ScreenWidth - tag.Width) / 2 + 2, y + size.Height - 6);
        g.DrawString(tagline, _taglineFont, Brushes.White, (GameConfig.ScreenWidth - tag.Width) / 2, y + size.Height - 8);
    }
}
