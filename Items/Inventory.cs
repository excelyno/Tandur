// =====================================================================
// SUMMARY — Inventory.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: TAS pemain: kumpulan slot barang + slot mana yang sedang dipegang (toolbar).
// Ketergantungan: mewarisi ItemContainer (Items/ItemContainer.cs) yang menyimpan struktur datanya
//   (array slot) dan seluruh operasi tambah/kurang; dipakai oleh Player (Entities), Core/Game.cs,
//   Core/States/ShippingBinState.cs (drag & drop ke kotak kirim), Saving/SaveSystem.cs, dan HUD.
// Materi PBO: inheritance (pewarisan), override + base, enkapsulasi (private set), operator modulo.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation
// =====================================================================
//
// KONSEP UTAMA — STRUKTUR DATA INVENTORY (daftar slot):
// (1) Apa itu: inventori = ARRAY SLOT berukuran tetap (awal 12, bisa diperbesar jadi 18/24).
//     Tiap slot berisi null (kosong) atau satu ItemStack — jenis item + jumlah (lihat Items/ItemStack.cs).
// (2) Cara kerja: array slotnya PUNYA ItemContainer (kelas induk) dalam field privat
//     `ItemStack?[] _slots` — tidak bisa diakses langsung dari luar (enkapsulasi). Inventory
//     mewarisinya dan hanya MENAMBAH logika "slot mana yang sedang dipilih" (toolbar).
// (3) Operasi tambah/kurang item — semuanya ditulis SEKALI di induk (Items/ItemContainer.cs),
//     jadi tas dan wadah lain (kotak kirim) berbagi aturan yang sama:
//       - Tambah : TryAdd(item, qty) -> isi tumpukan sejenis dulu, baru slot kosong;
//                  mengembalikan SISA yang tidak muat (tas penuh).
//       - Kurang : RemoveFromSlot(index, qty) -> kurangi jumlah; kalau habis, slot jadi null.
//                  RemoveMatching(pattern, amount) -> ambil barang tertentu dari kiri ke kanan.
//       - Cek    : CanFit (muat tidaknya), CountMatching (ada berapa), TotalSellValue (nilai jual semua isi).
//       - Susun  : MoveSlot / TakeSlot / SetSlot untuk drag & drop di UI.
//     Inventory tidak perlu menulis ulang satu barispun — itulah keuntungan inheritance (pewarisan).
// (4) Mengapa array slot, bukan List biasa: posisi slot penting (toolbar 1-12, drag & drop,
//     penyimpanan ke file JSON butuh urutan tetap), slot kosong harus "menyisakan lubang",
//     dan tiap slot punya batas jumlah sendiri (MaxStack milik Item-nya).
// (5) Kalau tidak ada class ini: Player harus memegang array + index terpilih sendiri, dan
//     logika toolbar tersebar di banyak file — mudah tidak konsisten dengan isi tas.
namespace FarmGame.Items;

/// <summary>
/// Tas pemain. Isi & aturan penyimpanan diwarisi dari ItemContainer;
/// kelas ini hanya menambah "slot mana yang sedang dipegang" (toolbar).
/// MVP 1: 12 slot sekaligus jadi toolbar. Slot kosong = null.
/// MVP 9: bisa DIPERBESAR lewat upgrade dari Bu Sari (12 -> 18 -> 24 slot); isi tas tetap aman.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Inventory mewarisi ItemContainer (yang menyimpan List<ItemStack>).
// [MATERI 6 — Association, Composition, dan Aggregation] Tas MEMILIKI kumpulan ItemStack; isi tas adalah komposisi objek.
public class Inventory : ItemContainer
{
    // Index slot yang sedang dipegang (0..Capacity-1). `private set`: hanya method class ini
    // (Select/SelectNext/Clear/Expand) yang boleh memindahkan pilihan — pemain lewat input
    // memanggil method itu, bukan mengubah angkanya langsung (enkapsulasi).
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: slot terpilih hanya berubah lewat method tas, tidak bisa diubah dari luar.
    public int SelectedIndex { get; private set; }

    // Dua computed property: barang yang sedang dipegang. Rantai `?.` (null-conditional):
    // kalau slot terpilih kosong (null), SelectedStack = null, dan SelectedItem juga null
    // tanpa perlu if penuh. Dipakai Game.cs saat menentukan aksi tombol C / klik kiri.
    public ItemStack? SelectedStack => GetSlot(SelectedIndex);
    public Item? SelectedItem => SelectedStack?.Item;

    /// <summary>Level tas sekarang: 0 = standar, 1 = besar, 2 = paling besar. Untuk disimpan & cek upgrade.</summary>
    public int BackpackLevel { get; private set; }

    // Constructor mewarisi constructor induk lewat `: base(capacity)` — Inventory tidak punya
    // field sendiri selain index/level, jadi cukup meneruskan kapasitas ke ItemContainer.
    public Inventory(int capacity) : base(capacity)
    {
    }

    /// <summary>MVP 5: kosongkan tas lalu reset pilihan ke slot pertama.</summary>
    // override: menimpa Clear() milik ItemContainer, tapi TETAP menjalankan versi induk dulu
    // lewat `base.Clear()` (kosongkan semua slot) — baru menambah reset pilihan milik Inventory.
    // [MATERI 4 — Polymorphism] `override` mengganti Clear milik ItemContainer; pemanggil cukup tahu tipe ItemContainer.
    public override void Clear()
    {
        base.Clear();
        SelectedIndex = 0;
    }

    /// <summary>
    /// MVP 9: perbesar tas sebanyak 'extraSlots'. Isi tas tidak hilang — slot lama tetap, baru slot kosong.
    /// Ini mengganti array internal, jadi ItemContainer perlu dukungan khusus.
    /// </summary>
    public void Expand(int extraSlots, int level)
    {
        // Grow() = method protected milik ItemContainer: hanya bisa dipanggil dari dalam hierarki
        // inheritance ini (itulah arti protected). Array lama diganti array lebih besar, isi tetap.
        Grow(extraSlots);
        // level tidak boleh turun
        BackpackLevel = Math.Max(BackpackLevel, level);
        if (SelectedIndex >= Capacity)
            // jaga pilihan tetap dalam batas slot baru
            SelectedIndex = Capacity - 1;
    }

    public void Select(int index)
    {
        // Validasi batas: index tidak valid diabaikan diam-diam (input pemain bisa apa saja).
        if (index >= 0 && index < Capacity)
            SelectedIndex = index;
    }

    /// <summary>Geser pilihan slot (+1 ke kanan, -1 ke kiri). Di ujung berputar ke sisi lain.</summary>
    public void SelectNext(int direction)
    {
        // Trik modulo (sisa bagi): (11 + 1) % 12 = 0 -> dari slot terakhir balik ke pertama;
        // (0 - 1 + 12) % 12 = 11 -> dari slot pertama lompat ke terakhir. % selalu hasil >= 0
        // di C# karena kedua operand positif.
        SelectedIndex = (SelectedIndex + direction + Capacity) % Capacity;
    }
}
