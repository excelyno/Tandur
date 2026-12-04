// =====================================================================
// SUMMARY — PlayingState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: state "mode bermain" — mode utama tempat semua gameplay terjadi. Setiap frame
//   ia menjalankan alur tetap: input → aksi (pakai alat / interaksi) → menu (jurnal/tas/jeda) →
//   gerak pemain → jam berjalan → update dunia & kamera → cek warp. Ia juga GERBANG menuju state
//   lain (J → JournalState, B → BackpackState, Esc → PauseState, klik meja toko → ShopState, dst.)
//   DAN tujuan pulang dari hampir semua state lain.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Core/Game.cs),
//   InputManager (Core/InputManager.cs), Player (Entities/Player.cs — intent vs input, AimAt,
//   UseSelectedItem/Interact), Camera (Core/Camera.cs — ScreenToWorld), Hud, Inventory, TileMap.
//   Dipakai oleh: Core/Game.cs (ContinueGame/StartNewGame) dan 11 state lain yang pulang ke sini
//   lewat ChangeState(new PlayingState(Game)).
// Materi PBO: inheritance + override, polymorphism, komposisi, delegasi kerja ke Player/Inventory,
//   reference equality (CurrentState != this), LINQ OfType (filter by runtime type).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation;
//   9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>Mode bermain biasa: jalan, pakai alat, periksa, jam berjalan.</summary>
// override semua method GameState: di sinilah "isi" mode bermain didefinisikan (dynamic dispatch:
// saat _state bertipe PlayingState, Update/Draw milik KELAS INI yang dipanggil Game tiap frame).
// [MATERI 3 — Inheritance dan Class Diagram] PlayingState mewarisi GameState; semua mode lain juga turunan GameState.
// [MATERI 11 — Model, View, Controller] PlayingState = Controller utama gameplay: membaca input, memerintah Player (Model), lalu meminta Draw.
public class PlayingState : GameState
{
    private Point _lastMousePosition;
    private bool _aimingWithMouse;   // mouse baru digerakkan = sasaran ikut mouse; tombol gerak ditekan = kembali ke keyboard
    private int _lastHour = -1;      // untuk mode tumbuh cepat (admin)

    public PlayingState(Game game) : base(game)
    {
    }

    // Masuk ke sini dari: Game.ContinueGame()/Game.StartNewGame() (Core/Game.cs — load/main baru),
    // dan ChangeState(new PlayingState(Game)) dari hampir semua state lain (judul tak langsung —
    // ContinueGame yang memanggil; jeda, tas, jurnal, toko, dialog, memancing, warp, ganti hari,
    // minigame — tiap menu menutup diri dengan "pulang" ke mode bermain).
    public override void Enter()
    {
        Game.Time.Resume();   // SATU-SATUNYA state yang menyalakan kembali jam (state lain semua Pause)
        Game.OnPlayingResumed();   // MVP 5: spanduk hari baru
    }

    // Jantung mode bermain — alur WAJIB berurutan setiap frame (nomor 0-7 di bawah):
    //   input → aksi (pakai alat/periksa) → menu (jurnal/tas/jeda) → gerak → jam → dunia/kamera → warp.
    // Urutan penting: aksi dulu supaya hasilnya terlihat sebelum gerak, dan jam paling akhir
    // diproses sebelum dunia, supaya "pingsan jam 02:00" bisa menghentikan frame seketika (return).
    // [MATERI 11 — Model, View, Controller] Alur Controller: baca input → perintah aksi ke Player (Model) → update dunia → View menggambar.
    public override void Update(float deltaSeconds)
    {
        // [MATERI 9 — Winform GUI, OOP, dan Event] InputManager diisi event KeyDown/KeyUp dari GameForm; di sini state MEMBACA (polling) hasilnya.
        InputManager input = Game.Input;
        Player player = Game.Player;

        // 0. Panel admin (F9) dan klik kiri di toolbar / panel = pilih, bukan memakai alat
        if (Game.Admin.IsAllowed && input.WasPressed(Keys.F9))
            Game.AdminPanel.Toggle();
        if (input.MouseDownPressed(MouseButtons.Left)
            && (Game.AdminPanel.HandleClick(Game, input.MousePosition) || TryClickToolbar(player, input.MousePosition)))
            return;
        // Pemeriksaan ini memakai REFERENCE EQUALITY (== antar objek, bukan isi): "apakah saya masih
        // state yang aktif?". Diperlukan karena klik panel admin di atas bisa memanggil ChangeState
        // (tombol "Hari Berikutnya" → DayEndState); kalau begitu, sisa Update frame ini harus
        // dibiarkan — input lama jangan sampai dipakai oleh mode yang baru saja menggantikan kita.
        if (Game.CurrentState != this)
            return;   // tombol admin "Hari Berikutnya" sudah pindah ke layar tidur

        UpdateMouseAim(input, player);

        // 1. Pilih slot toolbar (angka 1..= atau roda mouse)
        HandleToolbar(input, player.Inventory);

        // 2. Aksi: C = pakai item, X = periksa / makan
        // Delegasi (lihat Entities/Player.cs: intent vs input): state HANYA menerjemahkan tombol
        // menjadi panggilan method; logika "alat apa, efek apa" ada di Player. UseToolPressed =
        // "ditekan frame ini" (edge detection, lihat Core/InputManager.cs), bukan ditahan.
        if (input.UseToolPressed)
            ShowResult(player.UseSelectedItem(Game));
        else if (input.InteractPressed)
            ShowResult(player.Interact(Game));

        // Aksi tadi bisa mengganti mode (pintu = tidur, meja = toko). Kalau iya, berhenti di sini.
        // Contoh: Player.Interact() di kasur memanggil IGameServices.RequestSleep() → Game.ChangeState
        // (new DayEndState). Jadi CurrentState sudah bukan this lagi, dan baris di bawah (gerak, jam)
        // tidak boleh dijalankan dalam mode tidur.
        if (Game.CurrentState != this)
            return;

        // MVP 4: J = buka jurnal quest
        if (input.WasPressed(Keys.J))
        {
            Game.ChangeState(new JournalState(Game));
            Game.PlaySound("ui_open");
            return;
        }

        // MVP 9: B = buka tas
        if (input.WasPressed(Keys.B))
        {
            Game.ChangeState(new BackpackState(Game));
            Game.PlaySound("ui_open");
            return;
        }

        // MVP 5: Esc = menu jeda (lanjut / simpan / keluar ke judul)
        if (input.WasPressed(Keys.Escape))
        {
            Game.ChangeState(new PauseState(Game));
            return;
        }

        // 4. Gerak — pola "intent vs input" (Entities/Player.cs): state menITIPKAN keinginan
        // (arah + lari); Player sendiri yang menghitung gerak, tabrakan, dan animasinya di Update-nya.
        player.SetMovementIntent(input.GetMoveVector(), input.IsRunning);

        // 5. Jam berjalan (kecuali dihentikan admin). Kalau sudah 02:00 -> pingsan
        if (!Game.Admin.ClockPaused)
            Game.Time.Update(deltaSeconds);
        GrowFastEachHour();
        if (Game.Time.HasPassedOut)
        {
            // Tidak kuat sampai jam 02:00 → tidur paksa. RequestSleep (Core/Game.cs) mengganti state
            // ke DayEndState; alasan PassedOut membuat energi bangun lebih sedikit (EndDay).
            Game.RequestSleep(SleepReason.PassedOut);
            return;
        }

        // 6. Dunia, kamera, pesan
        Game.CurrentLocation.Update(deltaSeconds);
        Game.UpdateWorldExtras(deltaSeconds);   // MVP 4: tanda quest, partikel
        Game.UpdateCamera(deltaSeconds);
        Game.Toasts.Update(deltaSeconds);

        // 7. MVP 2: menginjak ujung jalan? -> pindah lokasi
        // TryWarp (Core/Game.cs) mencari Warp di tile kaki pemain; kalau ada, ia mengganti state ke
        // WarpState (transisi fade) — dari sini pula PlayingState "menyerahkan" kendali penuh.
        Game.TryWarp();
    }

    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);
        Game.Toasts.Draw(g);
        Game.AdminPanel.Draw(g, Game, Game.Input.MousePosition);
    }

    /// <summary>
    /// Mouse menunjuk tile di sekitar pemain (8 tile tetangga) = alat dipakai ke tile itu, dan pemain menoleh ke sana.
    /// Di luar jangkauan / pakai keyboard = tile depan seperti biasa.
    /// </summary>
    private void UpdateMouseAim(InputManager input, Player player)
    {
        Point mouse = input.MousePosition;
        if (mouse != _lastMousePosition)
            _aimingWithMouse = true;
        if (input.GetMoveVector() != Vector2.Zero)
            _aimingWithMouse = false;
        _lastMousePosition = mouse;

        if (!_aimingWithMouse || mouse.X < 0 || Hud.ToolbarAreaRect(player.Inventory.Capacity).Contains(mouse))
        {
            player.AimAt(null);
            return;
        }

        Vector2 world = Game.Camera.ScreenToWorld(mouse);
        Point tile = new(TileMap.WorldToTile(world.X), TileMap.WorldToTile(world.Y));
        Point standing = player.TilePosition;
        bool inReach = Math.Abs(tile.X - standing.X) <= 1 && Math.Abs(tile.Y - standing.Y) <= 1 && tile != standing;
        player.AimAt(inReach ? tile : null);
    }

    /// <summary>Admin "tumbuh cepat": tiap ganti jam, tanaman yang SUDAH DISIRAM tumbuh 1 hari.</summary>
    private void GrowFastEachHour()
    {
        int hour = Game.Time.TimeOfDay / 60;
        bool newHour = _lastHour >= 0 && hour != _lastHour;
        _lastHour = hour;
        if (!newHour || !Game.Admin.FastGrowth)
            return;

        foreach (HoeDirt soil in Game.Locations.SelectMany(location => location.Objects.OfType<HoeDirt>()))
            soil.GrowNow(Game.Date.Season);
    }

    /// <summary>
    /// Klik di bingkai toolbar selalu "ditelan" supaya tidak ikut memakai alat.
    /// Klik tepat di slot = pilih slot itu.
    /// </summary>
    private static bool TryClickToolbar(Player player, Point mouse)
    {
        int capacity = player.Inventory.Capacity;
        if (!Hud.ToolbarAreaRect(capacity).Contains(mouse))
            return false;

        // Hanya slot yang tampil di toolbar (12). Slot tambahan dipilih lewat menu tas (B).
        for (int i = 0; i < Hud.VisibleSlots(capacity); i++)
        {
            if (Hud.ToolbarSlotRect(i, capacity).Contains(mouse))
            {
                player.Inventory.Select(i);
                break;
            }
        }
        return true;
    }

    private void HandleToolbar(InputManager input, Inventory inventory)
    {
        int slot = input.GetPressedSlot();
        if (slot >= 0)
            inventory.Select(slot);

        if (input.WheelDirection != 0)
            inventory.SelectNext(input.WheelDirection);
    }

    /// <summary>Tampilkan pesan hasil aksi (hijau = berhasil, oranye = gagal).</summary>
    private void ShowResult(ActionResult result)
    {
        if (result.Deferred)
            return;   // aksi baru terjadi setelah minigame selesai

        if (result.Message != null)
            Game.Toasts.Push(result.Message, result.Success);
    }
}
