// =====================================================================
// SUMMARY — ItemStack.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: SATU tumpukan barang di dalam satu slot wadah (tas, kotak kirim):
//   pasangan "jenis item + jumlah". Jumlah dijaga selalu 1..MaxStack.
// Ketergantungan: memakai Item (Items/Item.cs); dipakai oleh ItemContainer.cs (array slotnya),
//   Inventory.cs (tas pemain), dan UI drag & drop (Core/States/ShippingBinState.cs).
// Materi PBO: komposisi (has-a), enkapsulasi (private set), invariant (aturan yang selalu benar).
// =====================================================================
//
// KONSEP UTAMA — STACK (tumpukan barang):
// (1) Apa itu: ItemStack = EKSEMPLAR barang di dunia game: satu jenis item berjumlah N buah.
//     Bedakan dengan Item (Items/Item.cs) yang hanya JENIS-nya (cetak biru, tanpa jumlah).
// (2) Cara kerja: ItemStack "memiliki" (has-a / komposisi) satu referensi Item + satu angka Quantity.
//     Banyak slot boleh menunjuk objek Item yang SAMA (mis. satu objek "Bibit Parsnip"),
//     sementara tiap slot punya jumlahnya sendiri — hemat memori, dan perubahan jenis cukup satu tempat.
// (3) Mengapa dipakai: kalau tas menyimpan `List<Item>`, 40 parsnip = 40 entri terpisah.
//     Dengan stack: 40 parsnip = 1 slot berisi Quantity 40 (persis perilaku Stardew Valley).
// (4) Penerapan di kode ini: ItemContainer menyimpan `ItemStack?[]` — tiap slot berisi null (kosong)
//     atau satu ItemStack. Menggabung dua tumpukan = menambah Quantity, bukan membuat objek baru.
// (5) Mini contoh: Tas: [ Parsnip x12 ] [ null ] [ Kapak x1 ]
//     Kapak hanya x1 karena Tool.MaxStack = 1 (lihat Items/Tool.cs) → tidak bisa digabung.
//     Kalau stack tidak ada: slot untuk 999 parsnip = 999 slot — tas 12 slot jadi tidak berguna.
namespace FarmGame.Items;

/// <summary>Satu tumpukan barang: jenis item + jumlah. Jumlah selalu 1..MaxStack.</summary>
public class ItemStack
{
    // Komposisi (has-a): satu tumpukan MEMILIKI satu jenis Item. Get-only: jenis tumpukan tidak
    // boleh berubah setelah dibuat (gabung/pecah tumpukan ditangani di ItemContainer, bukan di sini).
    public Item Item { get; }

    // `private set` = enkapsulasi: siapa pun boleh MEMBACA jumlah, tapi hanya method di class ini
    // (Add/Remove) yang boleh MENGUBAH. Semua perubahan lewat satu pintu, jadi aturan
    // "jumlah selalu 0..MaxStack" (invariant) tidak mungkin dilanggar dari luar.
    public int Quantity { get; private set; }   // hanya berubah lewat Add / Remove

    // Tiga computed property (dihitung saat dibaca, tidak disimpan):
    // SpaceLeft = sisa ruang tumpukan ini
    public int SpaceLeft => Item.MaxStack - Quantity;
    // IsEmpty = habis → slot-nya bisa dikosongkan pemanggil
    public bool IsEmpty => Quantity <= 0;
    // TotalSellValue = nilai jual seluruh tumpukan
    public int TotalSellValue => Item.GetSellPrice() * Quantity;

    // Constructor biasa (bukan base apapun): ItemStack bukan bagian hierarki Item,
    // ia hanya MEMEGANG Item — itu bedanya komposisi dengan inheritance (pewarisan).
    public ItemStack(Item item, int quantity)
    {
        Item = item;
        Quantity = quantity;
    }

    // Bisa digabung kalau sejenis DAN masih ada ruang. Dipanggil TryAdd() di Items/ItemContainer.cs.
    public bool CanMerge(Item other) => Item.IsSameKind(other) && SpaceLeft > 0;

    /// <summary>Tambah sebanyak mungkin. Mengembalikan SISA yang tidak muat.</summary>
    public int Add(int amount)
    {
        // Math.Min = masukkan sebanyak yang diminta ATAU sisa ruang, mana yang lebih kecil.
        // Sisanya dikembalikan ke pemanggil (TryAdd akan mencari slot kosong untuk sisanya).
        int added = Math.Min(amount, SpaceLeft);
        Quantity += added;
        return amount - added;
    }

    /// <summary>Kurangi. Mengembalikan jumlah yang benar-benar diambil.</summary>
    public int Remove(int amount)
    {
        // Cermin dari Add: ambil sebanyak yang diminta ATAU seluruh isi, mana yang lebih kecil.
        // Quantity bisa mencapai 0 (IsEmpty); slot jadi null ditangani ItemContainer.RemoveFromSlot.
        int removed = Math.Min(amount, Quantity);
        Quantity -= removed;
        return removed;
    }
}
