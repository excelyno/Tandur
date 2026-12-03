// =====================================================================
// SUMMARY — ShopEntry.cs
// Jenis: class data (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: satu baris barang di etalase: objek contoh Item (nama/gambar/id), harga, dan
//   info singkat. Menjadi penghubung antara logika toko dan menu toko.
// Ketergantungan: memakai Item (Items/Item.cs); dipakai oleh Shops/Shop.cs (GetStock/Buy),
//   Shops/SeedShop.cs (menyusun stok), Core/States/ShopState.cs, UI/ShopMenu.cs.
// Materi PBO: class/property get-only (immutable setelah dibuat), komposisi (Item di dalam entry),
//   Model dalam MVC (data yang dilempar Controller ke View).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Shops;

/// <summary>Satu baris barang di toko: contoh item (untuk nama & gambar), harga, dan info singkat.</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] class data kecil: object ShopEntry dibuat per baris etalase.
// [MATERI 5 — Enkapsulasi (Encapsulation)] Properti get-only: nilai ditentukan konstruktor, tidak bisa diubah dari luar.
// [MATERI 6 — Association, Composition, dan Aggregation] Entry "memiliki" sebuah Item (komposisi).
// [MATERI 11 — Model, View, Controller] Model: ShopState melempar entry ke ShopMenu (View) untuk digambar.
public class ShopEntry
{
    public Item Item { get; }
    public int Price { get; }
    public string Info { get; }   // contoh "Panen 4 hari"

    // `item` adalah CONTOH (nama, gambar, Id), bukan barang yang dibeli: Shop.Buy membuat objek baru
    // lewat ItemRegistry.Create(entry.Item.Id) supaya tiap pembeli mendapat barangnya sendiri.
    public ShopEntry(Item item, int price, string info)
    {
        Item = item;
        Price = price;
        Info = info;
    }
}
