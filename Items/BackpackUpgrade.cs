// =====================================================================
// SUMMARY — BackpackUpgrade.cs
// Jenis: class, turunan langsung Item (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: jasa upgrade tas Bu Sari (MVP 9) yang "menyamar" sebagai barang supaya
//   bisa tampil di etalase toko. Saat dibeli, Shop memanggil Inventory.Expand() — objek ini
//   TIDAK pernah benar-benar masuk tas. Konsep interface (IUsable/IEdible) tidak dipakai di sini.
// Ketergantungan: mewarisi Item (Items/Item.cs); dipakai Data/ItemRegistry.cs dan Shops/Shop.cs
//   (BuyBackpack memanggil Inventory.Expand, lihat Items/Inventory.cs).
// Materi PBO: inheritance + override property, "pseudo-item" (objek non-barang diperlakukan
//   sebagai barang lewat polymorphism).
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// MVP 9: jasa perbesar tas dari Bu Sari (3 level: 12 -> 18 -> 24 slot).
/// Bukan barang: saat "dibeli", Shop memanggil Apply() — tas pemain langsung bertambah.
/// Sprite tetap pakai ikon tas (backpack_small/backpack_large) supaya ada gambarnya di etalase.
/// </summary>
public class BackpackUpgrade : Item
{
    public int ExtraSlots { get; }
    public string Sprite { get; }

    public BackpackUpgrade(string id, string name, string description, int extraSlots, int price, string sprite)
        : base(id, name, description, price)
    {
        ExtraSlots = extraSlots;
        Sprite = sprite;
    }

    public override ItemCategory Category => ItemCategory.Tool;   // kelompok "perlengkapan"
    public override int MaxStack => 1;
    // IsSellable false = tidak bisa DIJUAL kembali; BasePrice-nya dipakai sebagai harga BELI di toko.
    // SpriteKey menimpa rumus default Item: ikon tas khusus, bukan ikon kategori.
    public override bool IsSellable => false;
    public override string SpriteKey => Sprite;
}
