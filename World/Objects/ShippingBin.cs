// =====================================================================
// SUMMARY — ShippingBin.cs
// Jenis: class ShippingBin : WorldObject, IInteractable, IShippingContainer
//   (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kotak kirim di kebun. Tombol X membuka menu untuk MEMASUKKAN barang; barang
//   belum terjual saat itu. Penjualan terjadi otomatis saat pemain tidur: Game.EndDay →
//   Game.ProcessAllShipments → ProcessShipment(), lalu uang masuk dompet dan kotak dikosongkan.
// Ketergantungan: mewarisi WorldObject; mengimplementasikan IInteractable & IShippingContainer
//   (teori interface: Interfaces/ActionContext.cs); memakai ItemContainer/Item/Wallet,
//   ShipmentLine, GameConfig; dipakai World/Locations/Farm.cs, Core/Game.cs,
//   Core/States/ShippingBinState.cs, Saving/SaveSystem.cs.
// Materi PBO: multiple interface, komposisi (has-a ItemContainer), encapsulation, aturan domain,
//   LINQ GroupBy/Sum, polymorphism via interface, MVC (Model ↔ Controller).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Kotak pengiriman. Pemain memasukkan barang lewat menu (X), lalu barang DIJUAL malam hari saat tidur.
/// Isi kotak disimpan di ItemContainer supaya bisa dilihat, ditarik kembali, dan dibatasi jumlah slotnya.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Dua interface sekaligus: IInteractable (tombol X) dan IShippingContainer (dijual saat tidur) — lihat Interfaces/ActionContext.cs.
public class ShippingBin : WorldObject, IInteractable, IShippingContainer
{
    // Constructor chaining: `base(tile)` dulu, baru kontainer dibuat dengan kapasitas dari
    // GameConfig. Isi kotak disimpan di sini, bukan di state/menu.
    public ShippingBin(Point tile) : base(tile)
    {
        Contents = new ItemContainer(GameConfig.ShippingBinSize);
    }

    public override Size SizeInTiles => new(2, 1);
    public override string SpriteKey => "bin";

    /// <summary>Gambar 8 piksel lebih tinggi dari hitbox (tutup kotak menonjol ke atas).</summary>
    public override RectangleF SpriteBounds => new(Position.X, Position.Y - 8, 32, 24);
    public override RectangleF CollisionBox => new(Position.X + 1, Position.Y + 2, 30, 13);

    /// <summary>Isi kotak. Hanya barang yang bisa dijual yang boleh masuk.</summary>
    // [MATERI 6 — Association, Composition, dan Aggregation] `ShippingBin HAS-A ItemContainer`: kotak memiliki wadah barang; menu hanya meminjam referensinya untuk drag & drop.
    public ItemContainer Contents { get; }

    /// <summary>Aturan kotak: alat & barang tanpa harga jual tidak boleh dimasukkan.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Aturan ditempatkan di Model, bukan di UI: siapa pun yang memasukkan barang wajib bertanya ke Accepts.
    public bool Accepts(Item item) => item.IsSellable;

    public bool CanInteract(Player player) => true;

    public string InteractLabel(Player player) => "Buka kotak";

    /// <summary>X di depan kotak membuka menu tas & kotak (drag & drop).</summary>
    // [MATERI 11 — Model, View, Controller] ShippingBin = Model; ia tidak menggambar menu. Lewat IGameServices ia meminta Game membuat Controller (ShippingBinState) + View (ShippingBinMenu).
    public ActionResult Interact(ActionContext context)
    {
        context.Services.OpenShippingBin(this);
        return ActionResult.None();
    }

    /// <summary>Dipanggil saat ganti hari: jual semua isi, bayar ke dompet, kosongkan kotak.</summary>
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Game memanggil method ini lewat `IShippingContainer` (OfType<>), jadi kotak tambahan di lokasi lain otomatis ikut terjual.
    public List<ShipmentLine> ProcessShipment(Wallet wallet)
    {
        List<ShipmentLine> report = new();

        // Gabungkan barang sejenis jadi satu baris laporan
        // GroupBy/Sum adalah LINQ dari class library .NET; `var` disimpulkan compiler dari hasil GroupBy.
        foreach (var group in Contents.Stacks.GroupBy(stack => stack.Item.Id))
        {
            string name = group.First().Item.Name;
            int quantity = group.Sum(stack => stack.Quantity);
            int total = group.Sum(stack => stack.TotalSellValue);
            report.Add(new ShipmentLine(name, quantity, total));

            if (total > 0)
                wallet.Earn(total);
        }

        // Barang benar-benar hilang dari kotak hanya setelah dibayar; laporan dikembalikan
        // untuk DaySummary. Game.ProcessAllShipments menggabungkan laporan antar kotak.
        Contents.Clear();
        return report;
    }
}
