// =====================================================================
// SUMMARY — ShippingBinState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menu kotak kirim: pindahkan barang antara tas (kiri) dan kotak (kanan) dengan drag &
//   drop mouse atau keyboard (WASD pilih, Q/E ganti panel, C pindah, Shift = semua). ATURAN DESAIN penting:
//   barang yang masuk kotak BELUM terjual — uang baru diterima saat tidur (Game.EndDay di Core/Game.cs).
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, Notify, Toasts,
//   ShippingBinMenu, ChangeState), ShippingBin (World/Objects/ShippingBin.cs — Accepts, Contents),
//   Inventory/ItemContainer/ItemStack (sistem item), private nested class DragState. Dipakai oleh:
//   Game.OpenShippingBin() (Core/Game.cs) — dipanggil ShippingBin.cs lewat IGameServices. Keluar:
//   Esc/X → Close() → PlayingState.
// Materi PBO: inheritance + override, komposisi, NESTED PRIVATE CLASS (DragState) + sealed, nullable tuple
//   `(bool,int)?`, invariant "barang tidak pernah hilang" (ReturnDrag/ReturnStack), static method.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode kotak kirim: kiri tas, kanan isi kotak. Jam berhenti selama menu terbuka.
///
/// Mouse : tahan klik kiri di slot lalu lepas di slot tujuan (drag & drop).
///         klik kanan = pindah seluruh tumpukan ke panel seberang.
/// Keyboard: WASD/panah pilih slot, Q/E ganti panel, C pindah 1, Shift+C pindah semua, X/Esc tutup.
///
/// Aturan penting: barang hanya MASUK kotak, tidak langsung terjual. Penjualan terjadi saat tidur.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] ShippingBinState : GameState — kotak kirim adalah mode sementara; Game hanya mengenal tipe GameState.
// [MATERI 11 — Model, View, Controller] ShippingBinState = Controller: memindahkan item antar container (Model), ShippingBinMenu menggambar dua panel (View).
public class ShippingBinState : GameState
{
    // _bin = kotak yang dibuka (objek dunia), _bag = tas pemain. Keduanya referensi, bukan salinan.
    // _focusBin = panel mana yang dipakai keyboard; _selected = indeks slot di panel fokus.
    // _hover = slot di bawah mouse (null = di luar grid); _drag = barang yang sedang dipegang mouse.
    private readonly ShippingBin _bin;
    private readonly Inventory _bag;

    private bool _focusBin;                 // true = pilihan keyboard di grid kotak
    private int _selected;                  // indeks slot di panel yang sedang fokus
    private (bool InBin, int Index)? _hover; // slot di bawah mouse
    private DragState? _drag;               // barang yang sedang dipegang mouse

    // Konstruktor menyimpan kotak dan tas. _bag diambil dari Game.Player.Inventory supaya state
    // tidak perlu mencari pemain berulang kali. Tidak ada validasi di sini: pemanggil (Game) sudah
    // memastikan kotak berasal dari dunia yang aktif.
    public ShippingBinState(Game game, ShippingBin bin) : base(game)
    {
        _bin = bin;
        _bag = game.Player.Inventory;
    }

    // Dipanggil sekali oleh Game.ChangeState(new ShippingBinState(this, bin)) di Game.OpenShippingBin.
    // Jam di-Pause + pemain dihentikan; dunia di belakang hanya latar.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame: toast → posisi hover → cek tutup → mouse → keyboard.
    // Esc/X menutup; kalau ada barang yang sedang diseret, ReturnDrag() mengembalikannya ke slot asal
    // LEBIH DULU — mencegah barang "hilang" karena state dibuang saat masih di tangan mouse.
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Game.Toasts.Update(deltaSeconds);

        _hover = ShippingBinMenu.HitTest(input.MousePosition, _bag.Capacity, _bin.Contents.Capacity);

        if (input.WasPressed(Keys.Escape) || input.WasPressed(Keys.X))
        {
            ReturnDrag();
            Close();
            return;
        }

        HandleMouse(input);
        HandleKeyboard(input);
    }

    // Gambar dunia + HUD tanpa toolbar (dua panel menutupi bawah layar), lalu panel kotak kirim
    // dan toast. _drag?.Stack = null-safe: Stack hanya dikirim kalau ada barang yang diseret.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        Game.ShippingBinMenu.Draw(g, _bin, _bag, _focusBin, _selected, _hover, _drag?.Stack, Game.Input.MousePosition);
        Game.Toasts.Draw(g);
    }

    // Satu-satunya pintu keluar: suara tutup + kembali ke mode bermain (PlayingState menyalakan jam).
    private void Close() { Game.PlaySound("ui_close"); Game.ChangeState(new PlayingState(Game)); }

    // ---------- Mouse ----------

    // Mouse punya dua keadaan: TIDAK menyeret (klik kiri = mulai seret, klik kanan = pindah semua)
    // dan SEDANG menyeret (lepas tombol kiri = jatuhkan). Selama menyeret, klik baru diabaikan.
    private void HandleMouse(InputManager input)
    {
        if (_drag == null)
        {
            // `_hover is { } hit` = pattern matching untuk nullable tuple: true hanya kalau _hover
            // punya nilai; `hit` adalah salinan nilainya. Shift + klik kiri = pindah semua.
            if (input.MouseDownPressed(MouseButtons.Left) && _hover is { } hit)
            {
                if (input.IsRunning)
                    QuickMove(hit);      // Shift + klik = pindah semua, sama seperti klik kanan
                else
                    BeginDrag(hit);
            }
            else if (input.MouseDownPressed(MouseButtons.Right) && _hover is { } right)
            {
                QuickMove(right);
            }
        }
        else if (input.MouseUpPressed(MouseButtons.Left))
        {
            DropAt(_hover);
        }
    }

    // Mulai seret: AMBIL tumpukan dari slot asal (TakeSlot) lalu simpan di DragState. Kalau slot kosong
    // (null), tidak ada yang diseret. Barang kini "di tangan" — bukan di tas/kotak — sampai DropAt
    // menaruhnya kembali. _focusBin/_selected ikut dipindah agar keyboard sinkron dengan mouse.
    private void BeginDrag((bool InBin, int Index) slot)
    {
        ItemContainer from = Container(slot.InBin);
        ItemStack? stack = from.TakeSlot(slot.Index);
        if (stack == null)
            return;

        _drag = new DragState(from, slot.Index, stack);
        _focusBin = slot.InBin;
        _selected = slot.Index;
    }

    /// <summary>Lepas barang di slot tujuan: kosong = taruh, sejenis = gabung, beda = tukar.</summary>
    // Semua cabang berakhir dengan barang kembali ke salah satu container — tidak ada cabang yang
    // membuang ItemStack. Itulah invariant "barang tidak bisa hilang" di mode ini.
    private void DropAt((bool InBin, int Index)? target)
    {
        DragState drag = _drag!;

        if (target == null)
        {
            ReturnDrag();
            return;
        }

        var (inBin, index) = target.Value;
        // Kotak hanya menerima barang yang bisa dijual; kalau tidak, barang kembali ke asal + pesan.
        if (inBin && !_bin.Accepts(drag.Stack.Item))
        {
            Game.Notify($"{drag.Stack.Item.Name} tidak bisa dijual.", false);
            ReturnDrag();
            return;
        }

        ItemContainer dest = Container(inBin);
        if (dest == drag.Source && index == drag.SourceIndex)
        {
            ReturnDrag();
            return;
        }

        string place = inBin ? "kotak" : "tas";
        ItemStack? existing = dest.GetSlot(index);

        // Tujuan kosong: taruh utuh.
        if (existing == null)
        {
            dest.SetSlot(index, drag.Stack);
            _drag = null;
            Game.Notify($"{drag.Stack.Quantity}x {drag.Stack.Item.Name} → {place}", true);
            return;
        }

        // Tujuan berisi barang SEJENIS: gabungkan. Add mengembalikan sisa yang tidak muat;
        // sisa itu dikembalikan ke slot asal supaya tidak hilang.
        if (existing.Item.IsSameKind(drag.Stack.Item))
        {
            int left = existing.Add(drag.Stack.Quantity);
            int moved = drag.Stack.Quantity - left;
            _drag = null;
            if (moved > 0)
                Game.Notify($"{moved}x {drag.Stack.Item.Name} → {place}", true);
            if (left > 0)
                ReturnStack(drag.Source, drag.SourceIndex, new ItemStack(drag.Stack.Item, left));
            return;
        }

        // Barang berbeda: tukar posisi (barang lama ikut terangkat ke tempat asal)
        dest.SetSlot(index, drag.Stack);
        _drag = null;
        ReturnStack(drag.Source, drag.SourceIndex, existing);
    }

    // Pindah SELURUH tumpukan tanpa menyeret: dari kotak ke tas atau sebaliknya. int.MaxValue =
    // "sebanyak mungkin"; MoveBetween akan memotongnya sesuai isi tumpukan.
    private void QuickMove((bool InBin, int Index) slot)
    {
        if (slot.InBin)
            MoveBetween(_bin.Contents, slot.Index, _bag, int.MaxValue, "tas");
        else
            MoveBetween(_bag, slot.Index, _bin.Contents, int.MaxValue, "kotak");
    }

    // ---------- Keyboard ----------

    // Keyboard hanya aktif kalau mouse TIDAK sedang menyeret (barang di tangan harus diselesaikan
    // dulu). Q/E = pindah fokus panel; WASD/panah = navigasi grid dengan modulo agar berputar;
    // C/Enter/Space = pindah 1 slot, Shift = pindah semua.
    private void HandleKeyboard(InputManager input)
    {
        if (_drag != null)
            return;   // saat barang dipegang mouse, keyboard diabaikan (Esc/X sudah ditangani)

        if (input.WasPressed(Keys.Q) || input.WasPressed(Keys.E))
        {
            _focusBin = !_focusBin;
            _selected = 0;
            return;
        }

        // Jumlah slot mengikuti panel yang fokus; cols = jumlah kolom grid untuk gerak atas/bawah.
        int count = _focusBin ? _bin.Contents.Capacity : _bag.Capacity;
        int cols = ShippingBinMenu.Columns;

        if (input.WasPressed(Keys.A) || input.WasPressed(Keys.Left))
            _selected = (_selected - 1 + count) % count;
        if (input.WasPressed(Keys.D) || input.WasPressed(Keys.Right))
            _selected = (_selected + 1) % count;
        if (input.WasPressed(Keys.W) || input.WasPressed(Keys.Up))
            _selected = (_selected - cols + count) % count;
        if (input.WasPressed(Keys.S) || input.WasPressed(Keys.Down))
            _selected = (_selected + cols) % count;

        bool confirm = input.WasPressed(Keys.C) || input.WasPressed(Keys.Enter) || input.WasPressed(Keys.Space);
        if (!confirm)
            return;

        int amount = input.IsRunning ? int.MaxValue : 1;
        if (_focusBin)
            MoveBetween(_bin.Contents, _selected, _bag, amount, "tas");
        else
            MoveBetween(_bag, _selected, _bin.Contents, amount, "kotak");
    }

    // ---------- Aturan pindah barang ----------

    // [MATERI 4 — Polymorphism] Method ini menerima `ItemContainer` (kelas dasar); argumennya bisa Inventory (turunan) atau isi kotak. Method yang sama bekerja untuk keduanya.
    private ItemContainer Container(bool inBin) => inBin ? _bin.Contents : _bag;

    /// <summary>Pindah sebagian/seluruh tumpukan. Sisa yang tidak muat tetap di tempat asal.</summary>
    // Alur aman: ambil dulu (TakeFrom) → coba taruh (TryAdd) → sisa dikembalikan (ReturnStack).
    // Kalau tujuan penuh, barang tidak pernah "lenyap": sisa kembali ke slot asal atau slot kosong lain.
    private void MoveBetween(ItemContainer from, int index, ItemContainer to, int amount, string toName)
    {
        ItemStack? stack = from.GetSlot(index);
        if (stack == null)
            return;

        if (to == _bin.Contents && !_bin.Accepts(stack.Item))
        {
            Game.Notify($"{stack.Item.Name} tidak bisa dijual.", false);
            return;
        }

        ItemStack? taken = TakeFrom(from, index, Math.Min(amount, stack.Quantity));
        if (taken == null)
            return;

        int left = to.TryAdd(taken.Item, taken.Quantity);
        int moved = taken.Quantity - left;

        if (moved > 0)
            Game.Notify($"{moved}x {taken.Item.Name} → {toName}", true);

        if (left > 0)
        {
            ReturnStack(from, index, new ItemStack(taken.Item, left));
            Game.Notify(toName == "kotak" ? "Kotak kirim penuh." : "Tas penuh.", false);
        }
    }

    // Ambil `amount` buah dari slot, kembalikan sebagai ItemStack BARU (objek nilai).
    // RemoveFromSlot mengurangi tumpukan asli; ItemStack baru inilah yang nanti dicoba dimasukkan.
    private static ItemStack? TakeFrom(ItemContainer container, int index, int amount)
    {
        ItemStack? stack = container.GetSlot(index);
        if (stack == null)
            return null;

        int take = Math.Min(amount, stack.Quantity);
        if (take <= 0)
            return null;

        Item item = stack.Item;
        container.RemoveFromSlot(index, take);
        return new ItemStack(item, take);
    }

    /// <summary>Kembalikan barang ke tempat asal (slot yang sama kalau masih kosong).</summary>
    // Prioritas: slot asal (agar posisi tidak berubah), lalu TryAdd ke slot kosong mana pun.
    // Kalau keduanya penuh, sisa benar-benar hilang — shortcut: tas/kotak tidak mungkin penuh
    // saat barang baru saja diambil dari sana, jadi kasus ini tidak terjadi pada alur normal.
    private static void ReturnStack(ItemContainer container, int preferredIndex, ItemStack stack)
    {
        if (container.GetSlot(preferredIndex) == null)
        {
            container.SetSlot(preferredIndex, stack);
            return;
        }
        container.TryAdd(stack.Item, stack.Quantity);
    }

    // Batal seret: barang kembali ke asal. Dipanggil saat Esc/X atau saat jatuh di luar grid.
    private void ReturnDrag()
    {
        if (_drag == null)
            return;
        DragState drag = _drag;
        _drag = null;
        ReturnStack(drag.Source, drag.SourceIndex, drag.Stack);
    }

    // Kelas kecil privat untuk menyimpan "barang yang sedang dipegang mouse": dari container mana,
    // slot berapa, dan tumpukannya. `sealed` = tidak boleh diwariskan (detail internal state).
    // [MATERI 6 — Association, Composition, dan Aggregation] DragState adalah objek bantu milik ShippingBinState; masa hidupnya hanya selama seret berlangsung.
    private sealed class DragState
    {
        public ItemContainer Source { get; }
        public int SourceIndex { get; }
        public ItemStack Stack { get; }

        public DragState(ItemContainer source, int sourceIndex, ItemStack stack)
        {
            Source = source;
            SourceIndex = sourceIndex;
            Stack = stack;
        }
    }
}
