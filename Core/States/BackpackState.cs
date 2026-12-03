// =====================================================================
// SUMMARY — BackpackState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menu tas (tombol B): pilih slot (klik / arah / roda / angka 1..9&0), X = makan atau
//   periksa barang, dan drag & drop menyusun barang antar slot tas dan toolbar. Jam berhenti; dunia tetap
//   tergambar di belakang.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, Player.Inventory,
//   Toasts, ChangeState), Inventory (Select/SelectNext/MoveSlot), BackpackMenu (UI), Hud (rect toolbar),
//   Food (Items/Item.cs — Eat). Dipakai oleh: PlayingState.cs (tombol B). Keluar: B/Esc/X (MenuClosePressed) →
//   PlayingState.
// Materi PBO: inheritance + override, komposisi, type pattern `is Food food`, switch expression +
//   relational pattern + aritmetika enum, expression-bodied property, mesin kecil drag & drop
//   (klik/seret/lepas dengan ambang jarak kuadrat).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// MVP 9: mode lihat tas (tombol B). Dunia tetap tergambar di belakang, jam berhenti.
/// Pilih slot (klik / arah / 1..9), X makan atau periksa barang, B/Esc keluar.
/// Mouse: tahan klik di barang lalu seret ke slot lain (tas atau toolbar di bawah) untuk menyusun.
/// Barang tetap di slot asalnya selama diseret; baru pindah saat dilepas, jadi tidak ada yang bisa hilang.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] BackpackState : GameState — mode tas mengganti mode bermain lewat ChangeState, bukan menumpuk di PlayingState.
// [MATERI 11 — Model, View, Controller] BackpackState = Controller tas: membaca input & memutasi Inventory (Model), BackpackMenu menggambar (View).
public class BackpackState : GameState
{
    // Komposisi: BackpackMenu dibuat dari Game.Assets (gambar ikon) dan menjadi "view" khusus tas.
    // _hover = indeks slot di bawah mouse (-1 = tidak ada) untuk sorotan & klik.
    private readonly BackpackMenu _menu;
    private int _hover = -1;

    private const int DragThresholdPixels = 5;   // geser sedikit saat klik = tetap dianggap klik
    // Tiga field ini menyimpan status seret: slot asal, titik awal klik, dan apakah sudah melewati ambang.
    // Semuanya private → aturan "barang tidak pindah sebelum dilepas" tidak bisa dilanggar dari luar.
    private int _pressedSlot = -1;
    private Point _pressedAt;
    private bool _dragging;

    /// <summary>Slot yang sedang diseret, atau -1.</summary>
    // Expression-bodied property: nilai dihitung saat dibaca. Dipakai BackpackMenu untuk menggambar
    // slot asal lebih redup, dan hanya bernilai != -1 kalau seret benar-benar aktif.
    private int DragFrom => _dragging ? _pressedSlot : -1;

    // Konstruktor: base(game) menyimpan Game; BackpackMenu butuh Assets untuk ikon barang.
    public BackpackState(Game game) : base(game)
    {
        _menu = new BackpackMenu(game.Assets);
    }

    // Dipanggil sekali oleh Game.ChangeState(new BackpackState(Game)) dari PlayingState (tombol B).
    // Jam di-Pause + pemain dihentikan; dunia di belakang hanya jadi latar statis.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }

    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Urutan Update penting:
    //   1. update toast & posisi hover,
    //   2. cek tombol keluar,
    //   3. tangani seret LEBIH DULU — selama mouse masih dipakai menyeret, klik tidak boleh ikut memilih slot,
    //   4. baru pilih slot (klik/arah/roda/angka),
    //   5. X/Enter = makan atau periksa barang terpilih.
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Inventory inventory = Game.Player.Inventory;
        Game.Toasts.Update(deltaSeconds);

        _hover = SlotUnderMouse(input.MousePosition, inventory.Capacity);

        // Keluar
        // Tiga jalan keluar: B (toggle), Esc, atau tombol tutup generik (MenuClosePressed = Esc/X).
        if (input.WasPressed(Keys.B) || input.WasPressed(Keys.Escape) || input.MenuClosePressed)
        {
            Game.PlaySound("ui_close");
            Game.ChangeState(new PlayingState(Game));
            return;
        }

        // Kalau HandleDrag true, mouse sedang menyeret: input lain di frame ini diabaikan.
        if (HandleDrag(input, inventory))
            return;

        // Pilih slot: klik, arah, roda mouse, angka 1..9 & 0
        // Klik hanya "mengangkat" kandidat seret kalau slotnya berisi barang; slot kosong tetap bisa dipilih.
        if (input.MouseDownPressed(MouseButtons.Left) && _hover >= 0)
        {
            inventory.Select(_hover);
            Game.PlaySound("select");
            _pressedSlot = inventory.GetSlot(_hover) != null ? _hover : -1;   // mungkin awal seretan
            _pressedAt = input.MousePosition;
            return;
        }
        if (input.MenuUpPressed) inventory.SelectNext(-1);
        if (input.MenuDownPressed) inventory.SelectNext(1);
        if (input.WheelDirection != 0) inventory.SelectNext(Math.Sign(input.WheelDirection));

        // Pemetaan tombol angka: slot 0..8 = D1..D9, slot 9 = D0. switch expression menghasilkan
        // Keys.None untuk slot di luar 0..9 (tas besar), jadi tidak ada tombol yang salah dipetakan.
        for (int i = 0; i < inventory.Capacity; i++)
        {
            Keys key = i switch
            {
                9 => Keys.D0,
                < 9 => Keys.D1 + i,
                _ => Keys.None,
            };
            if (key != Keys.None && input.WasPressed(key))
            {
                inventory.Select(i);
                Game.PlaySound("select");
                break;
            }
        }

        // X = periksa / makan (pakai logika Interact pemain; dunia di belakang tetap aman)
        // [MATERI 4 — Polymorphism] `item is Food food` = type test + cast runtime: hanya objek Food yang punya Eat(); Item biasa hanya menampilkan Description.
        // Item dihapus HANYA kalau Eat sukses — mencegah makanan hilang saat energi sudah penuh.
        if (input.InteractPressed || input.WasPressed(Keys.Enter))
        {
            Item? item = inventory.SelectedItem;
            if (item is Food food)
            {
                ActionResult result = food.Eat(Game.Player);
                if (result.Success)
                {
                    inventory.RemoveFromSlot(inventory.SelectedIndex, 1);
                    Game.PlaySound("eat");
                    Game.Toasts.Push(result.Message ?? $"+{food.EnergyRestore} energi", true);
                }
            }
            else if (item != null)
            {
                Game.Toasts.Push(item.Description, true);
            }
        }
    }

    /// <summary>Seret & lepas. True = mouse sedang dipakai menyeret (input lain diabaikan frame ini).</summary>
    // Alur seret (aman dari kehilangan barang):
    //   - MouseDown di slot berisi → catat _pressedSlot + titik awal, TAPI barang belum diambil.
    //   - Selama tombol ditahan dan gerakan melewati ambang 5 px → _dragging = true.
    //   - Tombol dilepas → baru Inventory.MoveSlot(from, to) dijalankan; kalau tidak jadi menyeret,
    //     tidak ada perubahan sama sekali.
    // Jarak dibandingkan sebagai dx*dx + dy*dy (kuadrat) agar tidak perlu Math.Sqrt tiap frame.
    private bool HandleDrag(InputManager input, Inventory inventory)
    {
        if (_pressedSlot < 0)
            return false;

        if (!_dragging && input.IsMouseHeld(MouseButtons.Left))
        {
            Point m = input.MousePosition;
            int dx = m.X - _pressedAt.X, dy = m.Y - _pressedAt.Y;
            _dragging = dx * dx + dy * dy > DragThresholdPixels * DragThresholdPixels;
        }

        if (input.IsMouseHeld(MouseButtons.Left))
            return _dragging;

        // Tombol dilepas: pindahkan kalau sedang menyeret ke slot lain
        int from = _pressedSlot;
        bool wasDragging = _dragging;
        _pressedSlot = -1;
        _dragging = false;
        if (!wasDragging)
            return false;

        // Hanya pindah kalau tujuan valid dan berbeda; MoveSlot menangani penggabungan/penukaran.
        if (_hover >= 0 && _hover != from)
        {
            inventory.MoveSlot(from, _hover);
            inventory.Select(_hover);
            Game.PlaySound("pop");
        }
        return true;
    }

    /// <summary>Slot tas di bawah mouse, atau slot toolbar (indeks sama dengan 12 slot pertama tas).</summary>
    // Toolbar dan tas memakai indeks slot yang sama (slot 0..11 tampil di toolbar), jadi hasil
    // HitTest grid tas dan HitTest toolbar bisa langsung dipakai untuk memilih/menyeret.
    private static int SlotUnderMouse(Point mouse, int capacity)
    {
        int slot = BackpackMenu.HitTest(mouse, capacity);
        if (slot >= 0)
            return slot;
        for (int i = 0; i < Hud.VisibleSlots(capacity); i++)
        {
            if (Hud.ToolbarSlotRect(i, capacity).Contains(mouse))
                return i;
        }
        return -1;
    }

    // Gambar dunia + HUD (toolbar tetap tampil karena tas dan toolbar adalah satu sistem slot),
    // lalu panel tas di atasnya, lalu toast. Posisi sorotan/seret diserahkan ke BackpackMenu.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);
        _menu.Draw(g, Game.Player.Inventory, Game.Player.Inventory.SelectedIndex, _hover, DragFrom, Game.Input.MousePosition);
        Game.Toasts.Draw(g);
    }
}
