// =====================================================================
// SUMMARY — GameForm.cs
// Jenis: class, turunan System.Windows.Forms.Form (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: jendela utama game — titik masuk SETELAH Program.Main(). GameForm hanya
//   menerima event Windows (keyboard, mouse, paint, resize, fokus), menuliskannya ke Game.Input,
//   lalu menjalankan game loop lewat Timer; seluruh logika permainan ada di Game dan state-nya.
// Ketergantungan: memakai Game (Core/Game.cs), SpriteAssets (Rendering/SpriteAssets.cs),
//   GameConfig (Core/GameConfig.cs), InputManager (Core/InputManager.cs); dipakai oleh
//   Program.cs sebagai `new GameForm()` di dalam Application.Run.
// Materi PBO: inheritance (Form), composition (Game dimiliki form), event & event handler,
//   encapsulation, polymorphism (override OnPaint/OnKeyDown/OnResize), MVC (View).
// Materi kuliah (referensi): 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Jendela game. Tugasnya HANYA: menerima event Windows (tombol, paint, fokus),
/// meneruskannya ke Game, dan menjalankan game loop. Tidak ada logika game di sini.
/// Best practice pixel-art: game digambar ke back buffer seukuran kelipatan bulat dari
/// view 320x192 (RenderScale 1..8), lalu ditempel 1:1 ke jendela (nearest neighbor).
/// Jadi piksel SELALU tajam, jauh dari "buriq" bilinear. Sisi kosong = pita hitam.
/// Jendela boleh diubah ukurannya / dimaksimalkan, F11 = layar penuh.
/// </summary>
// [MATERI 9 — Winform GUI, OOP, dan Event] `: Form` = GameForm mewarisi jendela WinForms; event OS (paint, key, mouse, resize) masuk ke method override di bawah.
// [MATERI 11 — Model, View, Controller] GameForm adalah VIEW: hanya menyajikan gambar dan meneruskan input; aturan main (Controller/Model) ada di Game dan state-nya.
public class GameForm : Form
{
    // _game = seluruh dunia game (composition). readonly: referensi hanya diisi sekali di constructor,
    // tidak bisa diganti ke objek Game lain setelah jendela hidup.
    // [MATERI 6 — Association, Composition, dan Aggregation] GameForm MEMILIKI Game (has-a); Game lalu memiliki Player, peta, menu, dll.
    private readonly Game _game;
    // Timer WinForms: alarm milik UI thread yang memanggil GameLoop() setiap Interval.
    // Kenapa bukan `while (true)`? Lihat penjelasan di GameLoop() — UI thread harus tetap memompa pesan Windows.
    private readonly System.Windows.Forms.Timer _timer = new();
    // Stopwatch = jam berpresisi tinggi untuk mengukur selang antar-frame (delta time), bukan untuk tanggal.
    private readonly Stopwatch _stopwatch = new();
    // _lastTime = waktu (detik) saat frame sebelumnya dihitung; selisihnya menjadi deltaSeconds.
    private double _lastTime;
    // _backBuffer = Bitmap "layar dalam memori" tempat Game menggambar; baru ditempel ke jendela di OnPaint.
    // Ukurannya = GameConfig.SurfaceWidth x SurfaceHeight (ViewWidth*RenderScale), bukan selalu 960x576.
    private Bitmap _backBuffer;
    // _windowedState = ingatan keadaan jendela sebelum F11 (Normal/Maximized), untuk dikembalikan saat keluar fullscreen.
    private FormWindowState _windowedState;
    // _fullscreen = penanda mode layar penuh sedang aktif.
    private bool _fullscreen;

    // CONSTRUCTOR = tempat merakit VIEW: atur properti jendela, siapkan back buffer & double buffering,
    // lalu bangun Game. Setelah constructor selesai, Program.cs memanggil Application.Run yang mulai
    // memompa pesan Windows: event keyboard/mouse/paint baru mengalir setelah itu.
    public GameForm()
    {
        // Judul di title bar jendela.
        Text = "TANDUR - FarmGame MVP 5";
        // ClientSize = ukuran AREA GAMBAR di dalam jendela (tanpa border & title bar), bukan ukuran luar.
        // 960x576 = GameConfig.ScreenWidth x ScreenHeight = ruang gambar game (ViewWidth*Scale).
        ClientSize = new Size(GameConfig.ScreenWidth, GameConfig.ScreenHeight);
        // Batas minimum jendela: setengah ukuran game, supaya UI masih terbaca saat diperkecil.
        MinimumSize = new Size(GameConfig.ScreenWidth / 2, GameConfig.ScreenHeight / 2);
        // Sizable = sudut/bingkai bisa ditarik untuk mengubah ukuran; MaximizeBox = tombol maximize aktif.
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        // Muncul di tengah layar monitor.
        StartPosition = FormStartPosition.CenterScreen;
        // Warna dasar jendela hitam: area kosong di luar gambar menjadi pita hitam (letterbox).
        BackColor = Color.Black;
        // KeyPreview = form menerima KeyDown/KeyUp SEBELUM kontrol anak. Tanpa ini, fokus bisa "tersangkut"
        // di kontrol lain dan tombol game tidak sampai ke handler di bawah.
        KeyPreview = true;
        // AutoScaleMode.None = WinForms TIDAK menskalakan kontrol otomatis; penskalaan piksel game diurus
        // manual oleh RenderScale (lihat UpdateBackBuffer). DPI monitor tetap ditangani ApplicationConfiguration.
        AutoScaleMode = AutoScaleMode.None;   // ukuran diatur manual, DPI-aware via PerMonitorV2

        // Back buffer awal: satu bitmap seukuran SurfaceWidth x SurfaceHeight (default RenderScale=3 -> 960x576).
        // Bitmap ini adalah kanvas GDI+ tempat Game.Draw menggambar; jendela hanya menampilkannya.
        _backBuffer = new Bitmap(GameConfig.SurfaceWidth, GameConfig.SurfaceHeight);

        // Double buffering: gambar ke memori dulu, baru ditampilkan -> layar tidak berkedip
        // AllPaintingInWmPaint: jangan hapus latar lewat WM_ERASEBKGND (menghindari kedip);
        // UserPaint: form menggambar sendiri di OnPaint; OptimizedDoubleBuffer: buffer internal WinForms.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = true;

        // RANTAI STARTUP: Program.Main -> `new GameForm()` -> baris ini -> `new Game(new SpriteAssets())`.
        // Game constructor membaca JSON (crops/fish/lessons/npcs), menyiapkan Renderer/HUD/semua menu,
        // membuat dunia latar layar judul, lalu memasang state pertama TitleState.
        // Ketergantungan pada ABSTRAKSI: Game menerima `IAssetProvider`, bukan kelas SpriteAssets;
        // SpriteAssets bisa diganti PlaceholderAssets tanpa mengubah Game (polymorphism/interface).
        // Baris ini satu-satunya yang diganti saat art (sprite PNG) sudah siap
        _game = new Game(new SpriteAssets());

        // Game loop: Timer memicu GameLoop() terus-menerus
        // Interval 10 ms (GameConfig.TimerInterval). Windows membulatkannya ke resolusi timer sistem
        // (±15,6 ms = ±64 FPS); loncatan waktu sebenarnya diukur Stopwatch, bukan dari angka 10 ms.
        _timer.Interval = GameConfig.TimerInterval;
        // `+=` = MENDAFTARKAN event handler: setiap Tick, lambda `(sender, e) => GameLoop()` dipanggil.
        // Ini EVENT WinForms, bukan loop while: komputer tetap bisa mengolah input & paint di antara tick.
        // [MATERI 9 — Winform GUI, OOP, dan Event] `Tick += handler` = subscription event; handler dipanggil otomatis oleh message loop.
        _timer.Tick += (sender, e) => GameLoop();
    }

    // OnShown = event lifecycle WinForms: dipanggil SEKALI setelah jendela benar-benar tampil.
    // Timer sengaja baru dinyalakan di sini, bukan di constructor: jangan ada tick sebelum window siap.
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _stopwatch.Start();
        _timer.Start();   // loop baru mulai setelah jendela tampil
    }

    /// <summary>Satu frame: hitung delta time, update game, lalu minta digambar ulang.</summary>
    // GAME LOOP. Dipanggil oleh Timer.Tick (UI thread), bukan oleh loop di dalam method ini.
    //
    // MENGAPA TIMER, BUKAN `while (true)`?
    // Aplikasi WinForms digerakkan oleh message loop Application.Run: SATU thread (UI thread) memproses
    // antrean pesan Windows — klik, tombol, WM_PAINT, WM_TIMER, resize. Kalau kita menulis while-loop yang
    // tidak pernah selesai, thread itu tidak pernah kembali ke message loop: jendela membeku, tidak bisa
    // digambar, tidak bisa ditutup. Timer menitipkan "pesan tick" ke antrean yang sama, sehingga update
    // game, input, dan paint bergantian dengan adil. Interval timer juga tidak presisi (Windows membulatkan
    // ke ±15,6 ms), karena itu delta waktu diukur dengan Stopwatch, bukan diasumsikan 10 ms.
    private void GameLoop()
    {
        // Jam Stopwatch dalam detik (double, presisi tinggi).
        double now = _stopwatch.Elapsed.TotalSeconds;
        // Delta time = selang sejak frame sebelumnya. Inilah yang membuat gerakan tidak bergantung FPS.
        float deltaSeconds = (float)(now - _lastTime);
        // Simpan waktu frame ini untuk perhitungan frame berikutnya.
        _lastTime = now;

        // Dibatasi supaya pemain tidak menembus dinding setelah jendela di-drag
        // Saat jendela di-drag/Alt+Tab, Tick berhenti sementara; begitu hidup lagi, selangnya bisa beberapa
        // detik. Tanpa clamp, satu Update bisa memindahkan pemain sangat jauh (menembus dinding).
        deltaSeconds = Math.Min(deltaSeconds, GameConfig.MaxDeltaSeconds);

        // UPDATE: Game meneruskan ke state aktif (polymorphism/State pattern), memperbarui HUD, lalu
        // Input.EndFrame() mengosongkan daftar "baru ditekan". Di sini TIDAK ada gambar.
        _game.Update(deltaSeconds);
        // Tombol "Keluar" di layar judul meminta game ditutup lewat flag (bukan langsung dari state).
        if (_game.ExitRequested)
        {
            Close();
            // jangan Invalidate setelah form mulai ditutup
            return;
        }
        // Invalidate = tandai area klien "kotor" dan titipkan WM_PAINT; method langsung kembali.
        // OnPaint baru dipanggil message loop setelah GameLoop selesai -> update dan paint terpisah.
        // Beberapa Invalidate beruntun digabung Windows menjadi satu paint (hemat).
        Invalidate();   // minta Windows memanggil OnPaint
    }

    // OnPaint = event gambar WinForms. e.Graphics adalah permukaan layar jendela (GDI+).
    // [MATERI 10 — Windform Pt 2.] Override OnPaint + Graphics/GDI+: gambar seluruh frame ke bitmap (back buffer), lalu tempel sekali ke layar.
    protected override void OnPaint(PaintEventArgs e)
    {
        // 1. Game menggambar ke back buffer (semua kode game tetap memakai ruang 960x576;
        //    Game.Draw melewatkan faktor RenderScale/3 ke back buffer sebenarnya).
        // Graphics.FromImage = membuat "kuas" GDI+ yang menulis ke Bitmap, bukan ke layar.
        // `using` memastikan objek Graphics di-Dispose setelah selesai (Bitmap-nya tetap hidup).
        using (Graphics g = Graphics.FromImage(_backBuffer))
            _game.Draw(g);

        // 2. Tempel 1:1 (ukuran buffer sudah dihitung kelipatan bulat) -> piksel tajam, tanpa blur.
        Rectangle target = SurfaceRectangle();
        Graphics screen = e.Graphics;
        // Bersihkan layar hitam dulu: sisa area di luar `target` menjadi pita hitam (letterbox).
        screen.Clear(Color.Black);
        // NearestNeighbor = ambil piksel sumber terdekat tanpa mencampur warna -> tepi sprite tetap tajam.
        // (BilinearInterpolation akan mengaburkan pixel-art.)
        screen.InterpolationMode = InterpolationMode.NearestNeighbor;
        // PixelOffsetMode.Half = titik sampel tepat di tengah piksel, mencegah garis/tepi aneh saat ditempel.
        screen.PixelOffsetMode = PixelOffsetMode.Half;
        // Karena lebar target = lebar back buffer, ini praktis salinan 1:1 (tanpa skala tambahan).
        screen.DrawImage(_backBuffer, target);
    }

    /// <summary>Pilih RenderScale terbesar (kelipatan bulat) yang muat di jendela, lalu buat ulang back buffer.</summary>
    // RESOLUSI ADAPTIF: jendela boleh berapa pun ukurannya, tetapi gambar game tetap 320x192 piksel logis.
    // RenderScale = berapa kali tiap piksel logis diperbesar. Nilai dibulatkan KE BAWAH (Floor) supaya
    // selalu kelipatan bulat: 2x, 3x, 4x — tidak pernah 2,7x yang membuat piksel tidak rata/blur.
    private void UpdateBackBuffer()
    {
        if (_backBuffer == null)   // dipanggil lebih awal dari constructor (saat ClientSize diatur)
            return;
        // Skala terbesar yang MUAT di kedua arah (pakai yang lebih kecil agar gambar tidak terpotong).
        float scale = Math.Min(ClientSize.Width / (float)GameConfig.ViewWidth, ClientSize.Height / (float)GameConfig.ViewHeight);
        // Minimal 1x; setter RenderScale juga memvalidasi ke rentang 1..MaxRenderScale (encapsulation).
        GameConfig.RenderScale = Math.Max(1, (int)MathF.Floor(scale));
        // SurfaceWidth/Height dihitung dari RenderScale. Kalau ukurannya berubah, bitmap lama dibuang
        // (Dispose mencegah kebocoran memori GDI+) lalu dibuat bitmap baru.
        if (_backBuffer.Width != GameConfig.SurfaceWidth || _backBuffer.Height != GameConfig.SurfaceHeight)
        {
            _backBuffer.Dispose();
            _backBuffer = new Bitmap(GameConfig.SurfaceWidth, GameConfig.SurfaceHeight);
        }
    }

    /// <summary>Kotak back buffer (ViewWidth*RenderScale x ViewHeight*RenderScale) di tengah jendela.</summary>
    // Posisi X/Y = sisa ruang dibagi dua -> gambar di tengah; sisa itulah pita hitam (letterbox).
    // Contoh: jendela 1200x600, back buffer 960x576 -> x=(1200-960)/2=120, y=(600-576)/2=12.
    private Rectangle SurfaceRectangle()
    {
        int w = GameConfig.SurfaceWidth, h = GameConfig.SurfaceHeight;
        return new Rectangle((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
    }

    /// <summary>F11: layar penuh tanpa bingkai / kembali ke jendela.</summary>
    // Fullscreen di sini BUKAN mengubah resolusi monitor; hanya membuang border dan memaksimalkan jendela.
    // RenderScale tetap dihitung ulang oleh OnResize yang otomatis terpicu saat ukuran berubah.
    private void ToggleFullscreen()
    {
        _fullscreen = !_fullscreen;
        if (_fullscreen)
        {
            // Ingat keadaan lama supaya F11 berikutnya kembali persis seperti semula.
            _windowedState = WindowState;
            // BorderStyle.None = tanpa title bar/bingkai, sehingga Maximized menutup seluruh layar.
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;   // reset dulu supaya Maximized benar-benar menutup taskbar
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            // Kembalikan border dan keadaan jendela sebelumnya (Normal atau Maximized).
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = _windowedState;
        }
    }

    // OnResize = event saat ukuran area klien berubah: tarik sudut jendela, maximize, minimize,
    // atau masuk/keluar fullscreen (F11). Di sinilah RenderScale dan posisi mouse disesuaikan.
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        // OnResize juga dipanggil di dalam constructor (saat ClientSize diatur), sebelum _game ada.
        // _game masih null di titik itu -> keluar dulu agar tidak NullReferenceException.
        if (_game == null)
            return;

        // Ukuran jendela berubah: pilih RenderScale baru, lalu posisi mouse ikut dihitung ulang
        UpdateBackBuffer();
        // Cursor bisa berada di posisi layar mana pun; ubah dulu ke koordinat klien, lalu ke koordinat game.
        // Tanpa ini, posisi hover/klik menjadi meleset setelah jendela di-resize.
        _game.Input.SetMousePosition(ToGamePoint(PointToClient(Cursor.Position)));
        Invalidate();
    }

    // OnPaintBackground = tempat WinForms normalnya menghapus latar dengan BackColor sebelum OnPaint.
    // Sengaja dikosongkan: OnPaint sudah mengecat hitam seluruh layar, jadi penghapusan kedua hanya
    // menambah kerja dan bisa menimbulkan kedipan.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Sengaja kosong: Renderer sudah membersihkan layar -> mencegah kedip
    }

    // ================= EVENT INPUT: GameForm MENULIS, game MEMBACA =================
    // Pola dua lapis (teori lengkap: Core/InputManager.cs):
    //   1. EVENT (di sini): OS memanggil OnKeyDown/OnMouseDown/...; GameForm hanya MENCATAT ke Game.Input.
    //   2. POLLING (di state): saat Game.Update berjalan, state seperti PlayingState MEMBACA catatan itu
    //      (Input.WasPressed, Input.IsHeld, Input.MousePosition) satu kali per frame.
    // Jadi TIDAK ada logika gameplay di handler event. Kalau logika ditulis di sini, ia berjalan di luar
    // frame, bisa terpicu berkali-kali karena auto-repeat, dan urutannya kacau dengan update dunia.
    // [MATERI 9 — Winform GUI, OOP, dan Event] Override OnKeyDown/OnKeyUp/OnMouse* = menerima event WinForms lalu menulis ke InputManager (event → polling).
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // F11 ditangani GameForm sendiri (bukan aksi game), jadi jangan diteruskan ke InputManager.
        if (e.KeyCode == Keys.F11)
        {
            ToggleFullscreen();
            e.Handled = true;
            return;
        }
        // CATAT event: KeyCode = enum tombol WinForms (Keys.W, Keys.C, ...). InputManager yang membedakan
        // "baru ditekan" vs "ditahan" dan menyaring auto-repeat dari OS.
        _game.Input.KeyDown(e.KeyCode);
        // Handled = true: event dianggap selesai, cegah bunyi "beep" dan pemrosesan default WinForms.
        e.Handled = true;
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        // Lepas tombol: hapus dari daftar "ditahan". Tanpa ini, pemain terus berjalan setelah tombol dilepas.
        _game.Input.KeyUp(e.KeyCode);
        base.OnKeyUp(e);
    }

    // Mouse: posisi dipakai menu (hover & drag), klik kiri = pakai alat, klik kanan = periksa, roda = ganti slot
    // e.Location masih dalam piksel JENDELA; ToGamePoint menerjemahkannya ke ruang game 960x576.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        _game.Input.SetMousePosition(ToGamePoint(e.Location));
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Posisi dicatat lebih dulu: klik harus dinilai pada titik tempat tombol ditekan, bukan posisi lama.
        _game.Input.SetMousePosition(ToGamePoint(e.Location));
        // Button = tombol mana (Left/Right/Middle); InputManager mencatat "baru ditekan" sekali sampai dilepas.
        _game.Input.MouseDown(e.Button);
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _game.Input.SetMousePosition(ToGamePoint(e.Location));
        // MouseUp penting untuk aksi "lepas" (mis. melepas kail saat menggulung senar di memancing).
        _game.Input.MouseUp(e.Button);
        base.OnMouseUp(e);
    }

    /// <summary>Ubah posisi mouse jendela (bisa diperbesar/dikecilkan) ke koordinat game 960x576.
    /// Back buffer = ViewWidth*RenderScale piksel; ruang game = 960x576 (3x view), jadi faktornya 3/RenderScale.</summary>
    // TIGA RUANG KOORDINAT yang harus dibedakan:
    //   - klien  : piksel jendela (termasuk pita hitam), asal e.Location;
    //   - buffer : piksel back buffer = ViewWidth*RenderScale (mis. 1600x960 saat RenderScale=5);
    //   - game   : piksel logis 960x576 = ViewWidth*Scale (Scale=3), ruang yang dipakai semua kode game.
    // Langkah: kurangi origin pita hitam -> bagi RenderScale (kembali ke 320x192) -> kali Scale (jadi 960x576).
    // Faktor gabungannya = Scale/RenderScale, lalu dibulatkan ke bawah agar selalu di dalam tile yang benar.
    private Point ToGamePoint(Point client)
    {
        Rectangle target = SurfaceRectangle();
        // Jendela terlalu kecil / belum siap: kembalikan (-1,-1) sebagai penanda "di luar layar".
        // State memeriksa nilai negatif ini (mis. PlayingState mengabaikan aim mouse saat mouse.X < 0).
        if (target.Width <= 0 || target.Height <= 0)
            return new Point(-1, -1);

        float scale = GameConfig.Scale / (float)GameConfig.RenderScale;
        return new Point(
            (int)MathF.Floor((client.X - target.X) * scale),
            (int)MathF.Floor((client.Y - target.Y) * scale));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Hanya arah/putaran yang dicatat; InputManager menjumlahkan delta dan menyederhanakannya
        // menjadi WheelDirection (+1/-1/0) untuk ganti slot toolbar atau menggulir menu.
        _game.Input.MouseWheel(e.Delta);
        base.OnMouseWheel(e);
    }

    // OnDeactivate = jendela kehilangan fokus (Alt+Tab, klik jendela lain).
    // KeyUp untuk tombol yang sedang ditahan TIDAK akan pernah datang, jadi semua catatan "ditahan"
    // dibersihkan. Tanpa ini, pemain bisa terus berjalan sendiri setelah kembali ke game.
    protected override void OnDeactivate(EventArgs e)
    {
        _game.Input.ReleaseAll();   // cegah tombol "nyangkut" saat Alt+Tab
        base.OnDeactivate(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Hentikan sumber tick lebih dulu supaya tidak ada GameLoop/Invalidate saat form dibongkar.
        _timer.Stop();
        base.OnFormClosing(e);
    }

    // DISPOSE: file ini TIDAK meng-override Dispose. Timer sudah dihentikan di OnFormClosing; _backBuffer
    // (Bitmap, IDisposable) tidak di-Dispose eksplisit karena aplikasi hanya punya SATU jendela seumur proses
    // dan sistem operasi membersihkan memori saat proses berakhir. Kalau nanti form dibuka-tutup berkali-kali,
    // tambahkan `protected override void Dispose(bool disposing)` untuk memanggil _backBuffer.Dispose().
}
