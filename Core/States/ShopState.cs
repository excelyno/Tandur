// =====================================================================
// SUMMARY — ShopState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menu toko (meja toko Bu Sari): pilih barang (W/S/mouse), beli 1 (C/Enter/klik kiri)
//   atau 5 sekaligus (tahan Shift), keluar (X/Esc/klik kanan). Stok disaring sesuai musim hari ini. Dunia
//   tetap tergambar di belakang, jam berhenti.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, Date, Player.Wallet,
//   Toasts, ShopMenu, ChangeState), Shop + ShopEntry (Shops/Shop.cs — logika beli & uang ada di sana),
//   ActionResult. Dipakai oleh: Game.OpenShop() (Core/Game.cs) — dipanggil World/Objects/ShopCounter.cs
//   lewat IGameServices. Keluar: → PlayingState.
// Materi PBO: inheritance + override, komposisi (state berparameter: has-a Shop), modulo untuk seleksi
//   berputar, delegasi transaksi ke Shop, named argument & optional input Shift (IsRunning).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode belanja: dunia tetap tergambar, menu toko di atasnya, jam berhenti.
/// W/S pilih barang, C/Enter beli 1 (tahan Shift = beli 5), X/Esc/klik kanan keluar.
/// Mouse: arahkan ke baris (sorot biru), klik kiri = pilih & beli baris itu.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] ShopState : GameState — toko adalah mode sementara; Game tetap memanggil Update/Draw lewat tipe GameState.
// [MATERI 11 — Model, View, Controller] ShopState = Controller toko: membaca input & memanggil Shop.Buy (Model), ShopMenu menggambar (View).
public class ShopState : GameState
{
    private const int BulkAmount = 5;

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `Shop` adalah abstract class: ShopState hanya tahu kontrak GetStock/Buy, tidak peduli toko konkretnya (SeedShop dll).
    // [MATERI 4 — Polymorphism] `_shop.GetStock(...)` dan `_shop.Buy(...)` memanggil override milik toko ASLI (dynamic dispatch), bukan versi abstract.
    // _shop = referensi ke toko yang dibuka (diberikan Game.OpenShop). _stock = etalase hari ini,
    // diambil sekali saat Enter; _selected = baris keyboard, _hover = baris di bawah mouse (-1 = tidak ada).
    private readonly Shop _shop;
    private List<ShopEntry> _stock = new();
    private int _selected;
    private int _hover = -1;

    // Konstruktor menerima toko dari pemanggil. ShopState tidak membuat toko sendiri — toko adalah
    // objek dunia yang sudah ada (komposisi), sehingga stok & aturannya tetap milik toko tersebut.
    public ShopState(Game game, Shop shop) : base(game)
    {
        _shop = shop;
    }

    // Dipanggil sekali oleh Game.ChangeState(new ShopState(this, shop)) di Game.OpenShop.
    // Jam di-Pause, pemain dihentikan, lalu etalase diambil sesuai tanggal hari ini (musim).
    // GetStock dipanggil di sini (bukan tiap frame) supaya daftar barang stabil selama menu terbuka.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
        _stock = _shop.GetStock(Game.Date);   // isi toko sesuai musim hari ini
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame. Urutan: toast → hover → cek keluar → navigasi → beli.
    // Navigasi memakai modulo supaya pilihan berputar (bawah dari baris terakhir kembali ke atas).
    // `input.IsRunning` dipinjam sebagai status Shift: Shift memang tombol lari saat bermain, dan di
    // menu artinya "beli banyak" — tidak perlu field baru.
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Game.Toasts.Update(deltaSeconds);

        _hover = ShopMenu.HitTestRow(input.MousePosition, _stock.Count, _selected);

        if (input.WasPressed(Keys.Escape) || input.WasPressed(Keys.X) || input.MouseDownPressed(MouseButtons.Right))
        {
            Game.PlaySound("ui_close");
            Game.ChangeState(new PlayingState(Game));
            return;
        }

        if (_stock.Count == 0)
            return;

        // Pilih baris (berputar di ujung)
        if (input.MenuUpPressed)
            _selected = (_selected - 1 + _stock.Count) % _stock.Count;
        if (input.MenuDownPressed)
            _selected = (_selected + 1) % _stock.Count;

        // Klik kiri di baris = pilih baris itu lalu beli
        if (input.MouseDownPressed(MouseButtons.Left))
        {
            if (_hover >= 0)
            {
                _selected = _hover;
                Buy(input.IsRunning ? BulkAmount : 1);
            }
            return;
        }

        // Tiga tombol konfirmasi; Shift (IsRunning) menentukan jumlah. Enter/Space juga dipakai
        // menu lain, jadi pemain tidak perlu mengingat tombol khusus toko.
        bool confirm = input.WasPressed(Keys.C) || input.WasPressed(Keys.Enter) || input.WasPressed(Keys.Space);
        if (confirm)
            Buy(input.IsRunning ? BulkAmount : 1);   // Shift = beli banyak
    }

    // Delegasi transaksi ke Shop.Buy: ia yang mengecek tas, memotong uang, dan menambah barang
    // (urutan aman: cek tas dulu baru bayar — lihat Shops/Shop.cs). State hanya menampilkan hasilnya.
    private void Buy(int amount)
    {
        ActionResult result = _shop.Buy(_stock[_selected], amount, Game.Player, Game.Items);
        if (result.Message != null)
            Game.Toasts.Push(result.Message, result.Success);
    }

    // Gambar dunia + HUD, lalu panel toko (nama toko, daftar harga, uang pemain, sorotan baris).
    // State tidak menggambar detail panel; ShopMenu yang tahu tata letaknya.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);
        Game.ShopMenu.Draw(g, _shop, _stock, _selected, Game.Player.Wallet.Gold, _hover);
        Game.Toasts.Draw(g);
    }
}
