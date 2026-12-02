namespace FarmGame.Core.States;

/// <summary>Mode bermain biasa: jalan, pakai alat, periksa, jam berjalan.</summary>
public class PlayingState : GameState
{
    private Point _lastMousePosition;
    private bool _aimingWithMouse;   // mouse baru digerakkan = sasaran ikut mouse; tombol gerak ditekan = kembali ke keyboard
    private int _lastHour = -1;      // untuk mode tumbuh cepat (admin)

    public PlayingState(Game game) : base(game)
    {
    }

    public override void Enter()
    {
        Game.Time.Resume();
        Game.OnPlayingResumed();   // MVP 5: spanduk hari baru
    }

    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Player player = Game.Player;

        // 0. Panel admin (F9) dan klik kiri di toolbar / panel = pilih, bukan memakai alat
        if (Game.Admin.IsAllowed && input.WasPressed(Keys.F9))
            Game.AdminPanel.Toggle();
        if (input.MouseDownPressed(MouseButtons.Left)
            && (Game.AdminPanel.HandleClick(Game, input.MousePosition) || TryClickToolbar(player, input.MousePosition)))
            return;
        if (Game.CurrentState != this)
            return;   // tombol admin "Hari Berikutnya" sudah pindah ke layar tidur

        UpdateMouseAim(input, player);

        // 1. Pilih slot toolbar (angka 1..= atau roda mouse)
        HandleToolbar(input, player.Inventory);

        // 2. Aksi: C = pakai item, X = periksa / makan
        if (input.UseToolPressed)
            ShowResult(player.UseSelectedItem(Game));
        else if (input.InteractPressed)
            ShowResult(player.Interact(Game));

        // Aksi tadi bisa mengganti mode (pintu = tidur, meja = toko). Kalau iya, berhenti di sini.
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

        // 4. Gerak
        player.SetMovementIntent(input.GetMoveVector(), input.IsRunning);

        // 5. Jam berjalan (kecuali dihentikan admin). Kalau sudah 02:00 -> pingsan
        if (!Game.Admin.ClockPaused)
            Game.Time.Update(deltaSeconds);
        GrowFastEachHour();
        if (Game.Time.HasPassedOut)
        {
            Game.RequestSleep(SleepReason.PassedOut);
            return;
        }

        // 6. Dunia, kamera, pesan
        Game.CurrentLocation.Update(deltaSeconds);
        Game.UpdateWorldExtras(deltaSeconds);   // MVP 4: tanda quest, partikel
        Game.UpdateCamera(deltaSeconds);
        Game.Toasts.Update(deltaSeconds);

        // 7. MVP 2: menginjak ujung jalan? -> pindah lokasi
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
