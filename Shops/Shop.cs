// =====================================================================
// SUMMARY — Shop.cs
// Jenis: abstract class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak & aturan beli bersama semua toko (cek tas → bayar → barang masuk tas).
//   Turunan hanya menentukan isi etalase lewat GetStock(); aturan tas/bayar ditulis sekali di sini.
// Ketergantungan: memakai ShopEntry, GameDate, Player (Inventory/Wallet), ItemRegistry, Item,
//   BackpackUpgrade, GameConfig, ActionResult; diwariskan ke SeedShop (Shops/SeedShop.cs);
//   dipakai oleh Core/States/ShopState.cs (Controller), UI/ShopMenu.cs (View), Core/Game.cs.
// Materi PBO: abstract class/member, protected constructor, inheritance, polymorphism (dynamic dispatch),
//   enkapsulasi aturan transaksi, komposisi objek Player, private helper.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Shops;

/// <summary>
/// Kelas induk semua toko. Aturan beli SAMA untuk semua toko (cek tas -> bayar -> masuk tas),
/// yang beda hanya ISI tokonya: turunan wajib mengisi GetStock().
/// MVP 2: SeedShop. Nanti: toko alat, toko hewan, dll.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract class`: tidak bisa di-new; hanya
//   turunan konkret (SeedShop) yang dipakai, tapi semua toko berbagi kode Buy di sini.
public abstract class Shop
{
    // get-only = hanya dibaca setelah konstruktor; identitas toko tidak bisa diubah saat game berjalan.
    public string Name { get; }
    public string OwnerName { get; }
    public int OpenTime { get; }    // menit sejak 00:00, contoh 9 * 60 = 09:00
    public int CloseTime { get; }

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `protected`: hanya turunan yang boleh
    //   memanggil konstruktor ini — Shop sendiri tidak bisa di-new.
    protected Shop(string name, string ownerName, int openTime, int closeTime)
    {
        Name = name;
        OwnerName = ownerName;
        OpenTime = openTime;
        CloseTime = closeTime;
    }

    /// <summary>Barang yang dijual hari ini (boleh beda tiap musim). WAJIB diisi turunan.</summary>
    // [MATERI 3 — Inheritance dan Class Diagram] method abstract = kontrak: setiap turunan WAJIB mengisinya.
    // [MATERI 4 — Polymorphism] Saat ShopState memanggil `_shop.GetStock(date)`, yang berjalan adalah
    //   override toko asli (SeedShop) — dynamic dispatch, bukan versi abstract.
    public abstract List<ShopEntry> GetStock(GameDate date);

    public bool IsOpen(int timeOfDay) => timeOfDay >= OpenTime && timeOfDay < CloseTime;

    /// <summary>Teks jam buka, contoh "09:00 - 17:00".</summary>
    public string HoursText => $"{OpenTime / 60:00}:{OpenTime % 60:00} - {CloseTime / 60:00}:{CloseTime % 60:00}";

    /// <summary>
    /// Beli barang. Urutan penting: cek tas DULU, baru ambil uang,
    /// supaya uang tidak hilang kalau barangnya tidak muat.
    /// </summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Seluruh urutan transaksi disembunyikan di sini:
    //   pemanggil (ShopState) hanya melihat Bool/ActionResult, tidak perlu tahu cara bayar.
    // [MATERI 6 — Association, Composition, dan Aggregation] Buy memakai objek milik Player:
    //   Inventory (cek muat & simpan) dan Wallet (bayar) — delegasi, bukan mengubah field langsung.
    public ActionResult Buy(ShopEntry entry, int quantity, Player buyer, ItemRegistry items)
    {
        // MVP 9: upgrade tas bukan barang — dibeli = tas langsung diperbesar
        if (entry.Item is BackpackUpgrade pack)
            return BuyBackpack(pack, buyer);

        // Objek baru dibuat dari Id contoh: entry.Item hanya untuk nama/gambar, bukan dipindah ke
        // tas (kalau dipindah, etalase kehilangan contohnya).
        Item item = items.Create(entry.Item.Id);   // objek baru, bukan contoh di etalase

        // Alat (MaxStack 1) tidak bisa dibeli bertumpuk: beli 5 via Shift = tetap 1 buah
        quantity = Math.Clamp(quantity, 1, item.MaxStack);
        int total = entry.Price * quantity;

        // Urutan penting: cek muat DULU, baru bayar — kalau tas penuh uang tidak boleh hilang.
        if (!buyer.Inventory.CanFit(item, quantity))
            return ActionResult.Fail("Tas penuh!");

        if (!buyer.Wallet.TrySpend(total))
            return ActionResult.Fail("Uangmu tidak cukup.");

        buyer.Inventory.TryAdd(item, quantity);
        return ActionResult.Ok($"Beli {quantity}x {item.Name} (-{total}g)");
    }

    /// <summary>MVP 9: beli upgrade tas. Cek level (tidak bisa loncat / beli dua kali), bayar, lalu perbesar.</summary>
    // private helper: aturan upgrade tidak dipakai di luar Shop (enkapsulasi). Validasi berlapis:
    //   level saat ini, tidak boleh loncat, uang cukup — baru Expand mengubah kapasitas tas.
    private ActionResult BuyBackpack(BackpackUpgrade pack, Player buyer)
    {
        Inventory inv = buyer.Inventory;
        int targetLevel = pack.Id == "backpack_l2" ? 2 : 1;

        if (inv.BackpackLevel >= targetLevel)
            return ActionResult.Fail("Tasmu sudah setingkat ini atau lebih besar.");

        // Lompatan langsung ke level 2 tanpa level 1 juga ditolak (slot harus konsisten)
        if (targetLevel == 2 && inv.Capacity < GameConfig.BackpackL1Slots)
            return ActionResult.Fail("Beli Tas Besar dulu sebelum Tas Raksasa.");

        if (!buyer.Wallet.TrySpend(pack.BasePrice))
            return ActionResult.Fail("Uangmu tidak cukup.");

        inv.Expand(pack.ExtraSlots, targetLevel);
        return ActionResult.Ok($"{pack.Name}! Tas sekarang {inv.Capacity} slot (-{pack.BasePrice}g)");
    }
}
