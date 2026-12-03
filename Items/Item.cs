// =====================================================================
// SUMMARY — Item.cs
// Jenis: abstract class — induk (base class) SELURUH jenis barang di game (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mendefinisikan "jenis barang" beserta identitasnya (id, nama, deskripsi, harga,
//   kategori). Barang dipakai tas, toko, kotak kirim, quest, dan penyimpanan. Jumlah barang TIDAK
//   disimpan di sini — jumlah ada di ItemStack (lihat Items/ItemStack.cs).
// Ketergantungan: memakai ItemCategory (Items/ItemCategory.cs); induk dari Tool.cs, Food.cs,
//   Seed.cs, Resource.cs, BackpackUpgrade.cs. Dipakai oleh ItemContainer.cs/Inventory.cs (lewat ItemStack)
//   dan Data/ItemRegistry.cs (pabrik barang dari id).
// Materi PBO: abstract class, inheritance (pewarisan), polymorphism (abstract & virtual member),
//   enkapsulasi (property get-only), nullable type (float?), expression-bodied member.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
//
// KONSEP UTAMA — ABSTRACT CLASS (kelas abstrak):
// (1) Apa itu: class yang TIDAK bisa dibuat objeknya langsung — `new Item(...)` = error kompilasi.
// (2) Cara kerja: keyword `abstract` menandai class sebagai "cetak biru tidak lengkap". Ia wajib
//     diwarisi, dan member yang `abstract` WAJIB diisi oleh setiap turunan (dipaksa oleh compiler).
// (3) Mengapa dipakai di sini: semua barang berbagi data yang SAMA (id, nama, harga — cukup ditulis
//     sekali), tapi tiap barang WAJIB punya kategori berbeda — persis pola "pewarisan sifat + kewajiban".
// (4) Penerapan di kode ini: `Category` abstract di sini, lalu Axe wajib menulis `Category => Tool`,
//     Seed wajib `Category => Seed`, dst. Lupa menulis = program tidak bisa dikompilasi.
// (5) Kalau tidak dipakai: Item jadi class biasa → bisa lahir barang "tanpa kategori" dan compiler
//     tidak mengingatkan kalau ada jenis barang baru yang lupa mengisi Category.
//
// HIERARKI INHERITANCE ITEM (semua jalur berawal dari class ini):
//
//                              Item (abstract)
//                                 |
//      +-------------+------------+-------------+----------------------+
//      |             |            |             |                      |
//    Tool        Food          Seed         Resource            BackpackUpgrade
// (abstract)  (abstract)   (bibit, IUsable) (kayu, batu)       (upgrade tas, MVP 9)
//      |             |
//      |             +--- Produce, Fish, Forageable   (semuanya bisa dimakan: IEdible)
//      |
//      +--- Hoe, WateringCan, FishingRod            (alat "aksi tunggal")
//      +--- BreakingTool (abstract)
//                +--- Axe, Pickaxe                  (alat pemukul: punya ToolKind)
//
// Interface yang diimplementasikan (konsep interface dijelaskan penuh di folder Interfaces/):
//   Tool + semua turunannya -> IUsable  (punya Use() yang dieksekusi ke tile depan pemain)
//   Food + semua turunannya -> IEdible  (punya Eat() dan EnergyRestore)
//   Seed                    -> IUsable  (ditanam ke tanah, jumlahnya berkurang per pakai)
//
// KONSEP UTAMA — POLYMORPHISM METHOD (polimorfisme: satu panggilan, banyak perilaku):
// - `virtual`  : induk memberi nilai/isi DEFAULT; turunan BOLEH menimpanya dengan `override`.
//                Contoh di sini: MaxStack default 999, lalu Tool menimpanya jadi 1.
// - `abstract` : induk tidak memberi isi sama sekali; turunan WAJIB mengisi.
//                Contoh di sini: Category.
// - Manfaat: kode lain cukup memegang variabel bertipe `Item` lalu memanggil `item.Category` /
//   `item.MaxStack` — C# otomatis menjalankan versi milik class aslinya saat runtime.
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Kelas induk SEMUA barang yang bisa masuk tas.
/// Item = "jenis barang". Jumlahnya disimpan terpisah di ItemStack.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Item adalah AKAR hierarki barang: Tool, Food, Seed, Resource, BackpackUpgrade mewarisinya.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract` = `new Item(...)` dilarang; hanya subclass konkret yang bisa dibuat.
public abstract class Item
{
    // ---- Identitas barang. Property get-only: ada `get` tanpa `set`, artinya bisa DIBACA siapa pun
    // ---- tapi hanya boleh diisi SEKALI dari constructor. Ini enkapsulasi: identitas barang tidak
    // ---- boleh "bermutasi" setelah dibuat (kalau bisa diubah, tas/quest bisa jadi tidak konsisten).
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `{ get; }` = get-only: identitas barang hanya diisi constructor, luar tidak bisa mengganti.
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public int BasePrice { get; }   // harga jual per buah (0 = tidak bisa dijual)
    /// <summary>Kategori barang. WAJIB diisi turunan.</summary>
    // Property ABSTRACT: tidak punya isi (hanya deklarasi). Setiap turunan WAJIB menimpanya dengan
    // `public override ItemCategory Category => ...`. Inilah "kewajiban" dari abstract class.
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract` member: tiap barang WAJIB menentukan kategorinya sendiri.
    public abstract ItemCategory Category { get; }

    /// <summary>Maksimal jumlah dalam satu slot. Alat menimpanya menjadi 1.</summary>
    // Property VIRTUAL + expression-bodied (`=>` = bentuk pendek property yang isinya satu ekspresi
    // read-only). Default 999; Tool menimpanya jadi 1 (alat tidak ditumpuk) — itu polymorphism.
    public virtual int MaxStack => 999;

    // Virtual lagi: default "bisa dijual jika harganya > 0". BackpackUpgrade menimpanya jadi false.
    public virtual bool IsSellable => BasePrice > 0;

    /// <summary>Nama gambar, contoh "tool_hoe", "seed_parsnip_seeds", "produce_parsnip".</summary>
    // Computed property: nilai dihitung saat dibaca, tidak disimpan di memori. Enum di-ToString()
    // lalu di-ToLower() ("Seed" jadi "seed") supaya cocok dengan nama file gambar sprite.
    // BackpackUpgrade menimpa property ini (ikon tas, bukan ikon kategori).
    public virtual string SpriteKey => Category.ToString().ToLower() + "_" + Id;

    /// <summary>Isi bar kecil di ikon (0..1), misalnya sisa air. null = tidak ada bar.</summary>
    // `float?` = nullable float: nilainya float ATAU null. null dipakai sebagai sinyal
    // "barang ini tidak punya bar meter" — bukan nilai 0 yang salah arti.
    public virtual float? MeterRatio => null;

    /// <summary>Warna bar meter di toolbar. Default biru (air).</summary>
    // Color = System.Drawing.Color (otomatis tersedia lewat implicit usings proyek WinForms).
    public virtual Color MeterColor => Color.DeepSkyBlue;

    // Constructor protected: hanya turunan yang boleh memanggilnya (lewat `: base(...)` di
    // constructor anak). Sejalan dengan abstract: tidak ada jalur membuat `Item` langsung.
    // Semua property get-only di atas diisi TEPAT SEKALI di sini.
    protected Item(string id, string name, string description, int basePrice)
    {
        Id = id;
        Name = name;
        Description = description;
        BasePrice = basePrice;
    }

    // Virtual method: default harga jual = harga dasar. Turunan boleh menimpa kalau harga dinamis
    // (mis. kualitas ikan). Konsep virtual/override: lihat catatan polymorphism di header atas.
    public virtual int GetSellPrice() => BasePrice;

    /// <summary>
    /// MVP 4: cocok dengan pola dari data JSON? Pola = id ("parsnip") atau kategori ("category:fish").
    /// Dipakai quest ("bawakan 3 ikan apa saja") dan selera hadiah warga.
    /// </summary>
    public bool Matches(string pattern)
    {
        // Pola dua bentuk: "category:fish" (kategori apa pun) atau id spesifik ("parsnip").
        const string prefix = "category:";
        if (pattern.StartsWith(prefix))
            // `[prefix.Length..]` = range index: potong string dari indeks itu sampai akhir
            // ("category:fish" -> "fish"). OrdinalIgnoreCase = perbandingan tanpa peduli besar/kecil huruf.
            return string.Equals(Category.ToString(), pattern[prefix.Length..], StringComparison.OrdinalIgnoreCase);
        return Id == pattern;
    }

    /// <summary>Dua item bisa ditumpuk kalau Id-nya sama.</summary>
    // Membandingkan Id (nilai), bukan objeknya: dua objek Item berbeda dengan id sama tetap "sejenis".
    // Bandingkan dengan RemoveExact() di Items/ItemContainer.cs yang justru butuh objek yang SAMA.
    public bool IsSameKind(Item other) => other.Id == Id;
}
