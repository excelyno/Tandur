// =====================================================================
// SUMMARY — ItemContainer.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: wadah barang berbasis slot: induk dari Inventory (tas pemain) dan dipakai
//   langsung oleh kotak kirim (Core/States/ShippingBinState.cs). Semua aturan isi/keluar barang
//   ditulis SEKALI di sini supaya tas dan wadah lain berperilaku sama.
// Ketergantungan: memakai Item (Items/Item.cs) dan ItemStack (Items/ItemStack.cs); diwarisi oleh
//   Inventory.cs; dipakai oleh Core/States/ShippingBinState.cs dan Saving/SaveSystem.cs.
// Materi PBO: enkapsulasi (field privat + method pintu), array & nullable array, virtual method,
//   protected member, komposisi, LINQ dasar (Count/OfType/Sum), polymorphism (override Clear).
// =====================================================================
//
// KONSEP — ENKAPSULASI DI FILE INI (paling kentara di seluruh folder Items/):
// Field `ItemStack?[] _slots` bersifat PRIVATE: dari luar, satu-satunya cara mengubah isi wadah
// adalah lewat method class ini (TryAdd, RemoveFromSlot, SetSlot, MoveSlot, dst.). Dengan begitu
// aturan "slot kosong = null", "gabung sejenis dulu", dan "hapus slot kalau habis" dijamin selalu
// dijalankan — tidak ada kode lain yang bisa "membobol" array dan membiarkan data kacau.
// Konsep komposisinya: ItemContainer HAS-A deretan ItemStack (lihat Items/ItemStack.cs).
namespace FarmGame.Items;

/// <summary>
/// Wadah barang berbasis slot (array). Kelas induk tas, kotak kirim, dan peti penyimpanan nanti.
/// Aturan penyimpanan ditulis SEKALI di sini: gabung ke tumpukan sejenis dulu, baru pakai slot kosong.
/// Slot kosong = null. Isi hanya bisa diubah lewat method kelas ini (enkapsulasi).
/// </summary>
public class ItemContainer
{
    // Field privat inti wadah: array yang tiap elemennya `ItemStack?` (nullable reference type —
    // compiler mengingatkan kalau lupa cek null). Slot kosong = elemen null (bukan objek "kosong").
    private ItemStack?[] _slots;

    public int Capacity => _slots.Length;

    /// <summary>Jumlah slot yang terisi (bukan jumlah barang).</summary>
    // LINQ Count dengan kondisi (lambda `stack => stack != null`): hitung elemen non-null.
    // Dari System.Linq (otomatis via implicit usings).
    public int UsedSlots => _slots.Count(stack => stack != null);

    public bool IsFull => UsedSlots >= Capacity;

    /// <summary>Semua tumpukan yang ada, dari slot kiri ke kanan. Slot kosong dilewati.</summary>
    // `IEnumerable<ItemStack>` = urutan yang bisa di-foreach. OfType<ItemStack>() = saring LINQ:
    // ambil hanya elemen yang bukan null (slot kosong otomatis terlewat).
    public IEnumerable<ItemStack> Stacks => _slots.OfType<ItemStack>();

    /// <summary>Total nilai jual semua isi (dipakai kotak kirim untuk perkiraan pendapatan).</summary>
    // Sum = akumulasi LINQ: jumlahkan hasil TotalSellValue tiap tumpukan.
    public int TotalSellValue => Stacks.Sum(stack => stack.TotalSellValue);

    public ItemContainer(int capacity)
    {
        // new ItemStack?[capacity] = array ukuran tetap; semua elemen otomatis null (slot kosong semua).
        _slots = new ItemStack?[capacity];
    }

    // Baca satu slot dengan penjagaan batas (out of range -> null, bukan crash).
    // Bentuk `kondisi ? a : b` = ternary (if singkat satu baris).
    public ItemStack? GetSlot(int index) =>
        index >= 0 && index < _slots.Length ? _slots[index] : null;

    /// <summary>Taruh tumpukan langsung di slot tertentu (dari file simpanan atau saat pindah drag).</summary>
    public void SetSlot(int index, ItemStack? stack)
    {
        if (index >= 0 && index < _slots.Length)
            _slots[index] = stack;
    }

    /// <summary>Kosongkan semua slot. Inventory menimpa method ini untuk mereset pilihan slot.</summary>
    // `virtual` = boleh ditimpa turunan; Inventory override lalu memanggil base.Clear().
    // Array.Clear(_slots) = isi ulang seluruh array dengan nilai default (null) -> semua slot kosong.
    public virtual void Clear() => Array.Clear(_slots);

    /// <summary>
    /// Masukkan barang. Isi dulu tumpukan sejenis, baru slot kosong.
    /// Mengembalikan SISA yang tidak muat (0 = semua masuk).
    /// </summary>
    public int TryAdd(Item item, int quantity = 1)
    {
        // `= 1` = nilai default parameter: TryAdd(item) sama dengan TryAdd(item, 1).
        int remaining = quantity;

        // TAHAP 1: isi tumpukan sejenis yang masih ada ruang (biar slot tidak terpecah-pecah).
        // stack.Add() mengembalikan sisa yang tidak muat -> jadi nilai `remaining` berikutnya.
        foreach (ItemStack? stack in _slots)
        {
            if (remaining == 0) break;
            if (stack != null && stack.CanMerge(item))
                remaining = stack.Add(remaining);
        }

        // TAHAP 2: masih bersisa? pakai slot kosong. Satu slot baru diisi maksimal MaxStack
        // (mis. 40 bibit jadi satu ItemStack x40, bukan 40 slot).
        for (int i = 0; i < Capacity && remaining > 0; i++)
        {
            if (_slots[i] == null)
            {
                int put = Math.Min(remaining, item.MaxStack);
                _slots[i] = new ItemStack(item, put);
                remaining -= put;
            }
        }

        // Sisa terakhir = yang tidak muat (tas penuh). Pemanggil yang memutuskan (buang/gagal).
        return remaining;
    }

    /// <summary>Apakah 'quantity' buah item ini muat? Wadah tidak diubah.</summary>
    public bool CanFit(Item item, int quantity)
    {
        // Simulasi tanpa mengubah apa pun (pure): hitung total ruang yang bisa dipakai
        // (slot kosong = se-MaxStack, tumpukan sejenis = sisa ruangnya), lalu bandingkan.
        int space = 0;
        foreach (ItemStack? stack in _slots)
        {
            if (stack == null)
                space += item.MaxStack;
            else if (stack.CanMerge(item))
                space += stack.SpaceLeft;
        }
        return space >= quantity;
    }

    /// <summary>Jumlah semua barang yang cocok dengan pola (id atau "category:...").</summary>
    public int CountMatching(string pattern)
    {
        // pattern dipahami oleh Item.Matches() (lihat Items/Item.cs): id atau "category:...".
        // Dipakai quest ("bawakan 3 ikan") untuk mengecek isi tas.
        int total = 0;
        foreach (ItemStack? stack in _slots)
        {
            if (stack != null && stack.Item.Matches(pattern))
                total += stack.Quantity;
        }
        return total;
    }

    /// <summary>Ambil 'amount' barang yang cocok, dari slot kiri ke kanan. Cek CountMatching dulu.</summary>
    public void RemoveMatching(string pattern, int amount)
    {        for (int i = 0; i < Capacity && amount > 0; i++)
        {
            ItemStack? stack = _slots[i];
            if (stack == null || !stack.Item.Matches(pattern))
                continue;

            int take = Math.Min(amount, stack.Quantity);
            RemoveFromSlot(i, take);
            amount -= take;
        }
    }

    /// <summary>Kurangi isi slot. Kalau habis, slot jadi kosong.</summary>
    public void RemoveFromSlot(int index, int quantity)
    {
        // Operasi kurang item yang paling dasar (dipakai RemoveMatching dan UI).
        ItemStack? stack = GetSlot(index);
        if (stack == null)
            return;

        stack.Remove(quantity);
        if (stack.IsEmpty)
            // tumpukan habis -> slot kembali kosong (aturan dijaga di sini)
            _slots[index] = null;
    }

    /// <summary>
    /// Susun ulang (drag & drop di tas): slot tujuan kosong = pindah, sejenis = gabung
    /// (sisa yang tidak muat tetap di asal), beda jenis = tukar tempat.
    /// </summary>
    public void MoveSlot(int from, int to)
    {
        // Tiga kasus drag & drop: (a) tujuan kosong -> pindah, (b) sejenis & muat -> gabung,
        // (c) beda jenis -> tukar tempat. Semua dicek valid dulu sebelum menyentuh array.
        ItemStack? moving = GetSlot(from);
        if (moving == null || from == to || to < 0 || to >= _slots.Length)
            return;

        // KASUS B: gabung — target.Add() mengembalikan sisa; yang muat dibuang dari asal.
        ItemStack? target = _slots[to];
        if (target != null && target.Item.IsSameKind(moving.Item) && target.SpaceLeft > 0)
        {
            int left = target.Add(moving.Quantity);
            moving.Remove(moving.Quantity - left);
            if (moving.IsEmpty)
                _slots[from] = null;
            return;
        }

        // KASUS A/C: pindah atau tukar — cukup saling ganti referensi (murah, tidak menyalin objek).
        _slots[to] = moving;
        _slots[from] = target;
    }

    /// <summary>Ambil seluruh isi slot (misalnya untuk drag & drop atau memasukkan ke kotak).</summary>
    public ItemStack? TakeSlot(int index)
    {
        if (index < 0 || index >= _slots.Length)
            return null;

        ItemStack? stack = _slots[index];
        _slots[index] = null;
        return stack;
    }

    /// <summary>
    /// MVP 8: buang SATU tumpukan yang bertepatan dengan objek tertentu (bukan sekadar id).
    /// Dipakai saat alat hancur: alat hancur dihapus dari tas. True = ada yang dibuang.
    /// </summary>
    public bool RemoveExact(Item item)
    {
        // ReferenceEquals = "objek yang SAMA persis di memori", bukan sekadar id sama.
        // Dibedakan dari RemoveMatching supaya hanya tumpukan yang memegang objek Tool itu
        // (yang hancur tadi) yang dibuang, bukan alat lain sejenis.
        for (int i = 0; i < _slots.Length; i++)
        {
            if (ReferenceEquals(_slots[i]?.Item, item))
            {
                _slots[i] = null;
                return true;
            }
        }
        return false;
    }

    /// <summary>MVP 9: perbesar wadah, isi slot lama tetap. Hanya dipakai Inventory untuk upgrade tas.</summary>
    // protected = hanya class ini DAN turunannya (Inventory) yang boleh memanggil — orang luar
    // tidak bisa "menyusup" memperbesar wadah seenaknya.
    protected void Grow(int extraSlots)
    {
        if (extraSlots <= 0)
            return;
        var bigger = new ItemStack?[Capacity + extraSlots];
        // salin isi lama ke array baru; array baru menggantikan yang lama (referensi diganti)
        Array.Copy(_slots, bigger, _slots.Length);
        _slots = bigger;
    }
}
