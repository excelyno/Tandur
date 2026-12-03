// =====================================================================
// SUMMARY — Crop.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Jantung siklus tanaman. Menyimpan state harian (DaysGrown, IsDead), menghitung
//   tahap gambar (Stage), menentukan kematangan (IsReady), dan menangani panen ulang (AfterHarvest).
//   BUKAN GameObject: tanaman ini "tinggal" di dalam HoeDirt (komposisi), jadi tidak punya posisi.
// Ketergantungan: memakai CropData (Farming/CropData.cs, data dari crops.json) dan Season; dipakai
//   oleh World/Objects/HoeDirt.cs (field Crop; AdvanceDay tiap pagi, AfterHarvest saat panen),
//   Saving/SavedObjectFactory.cs (konstruktor daysGrown/isDead), dan minigame lewat Crop.Data.
// Materi PBO: komposisi (has-a CropData), enkapsulasi (private set + invariant), computed property,
//   state machine (if/else harian), constructor chaining, Model (MVC).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Satu tanaman yang sedang tumbuh. BUKAN GameObject: ia tinggal di dalam HoeDirt (komposisi),
/// jadi tidak punya posisi sendiri.
/// Tahap gambar: 0 = bibit, 1..3 = tumbuh, 4 = siap panen.
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `Crop` = class: cetakan objek dengan atribut (Data, DaysGrown, IsDead) dan method (AdvanceDay, AfterHarvest).
public class Crop
{
    // `const` = nilai tetap yang dikenal saat compile; dipakai Stage & SpriteKey sebagai tahap terakhir.
    public const int StageCount = 5;

    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI (HAS-A): Crop memiliki CropData, bukan mewarisinya. Data dipinjam dari CropDatabase (Data/CropDatabase.cs); konsep sama: HoeDirt memiliki Crop (World/Objects/HoeDirt.cs).
    // `{ get; }` = hanya bisa dibaca dari luar, referensi data tidak bisa ditukar setelah dibuat.
    public CropData Data { get; }
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: luar hanya MEMBACA; hanya konstruktor, AdvanceDay, dan AfterHarvest yang boleh mengubah — di sinilah invariant dijaga.
    public int DaysGrown { get; private set; }
    // Tanaman mati bersifat terminal: sekali IsDead true tidak ada jalur kode yang mengembalikannya ke hidup.
    public bool IsDead { get; private set; }

    // Computed property: tidak punya field sendiri, dihitung ulang tiap dibaca dari DaysGrown + Data.
    // INVARIANT: tanaman mati TIDAK pernah "siap", walaupun DaysGrown sudah melewati DaysToMature.
    public bool IsReady => !IsDead && DaysGrown >= Data.DaysToMature;

    public Crop(CropData data)
    {
        Data = data;
    }

    /// <summary>MVP 5: tanaman dari file simpanan (sudah tumbuh beberapa hari).</summary>
    // Constructor chaining: `: this(data)` memanggil konstruktor pertama dulu, lalu constructor ini
    // menimpa state dari save. Konsep: lihat World/Objects/HoeDirt.cs (constructor `: base(tile)`).
    public Crop(CropData data, int daysGrown, bool isDead) : this(data)
    {
        DaysGrown = daysGrown;
        IsDead = isDead;
    }

    /// <summary>Tahap gambar 0..4 berdasarkan berapa hari sudah tumbuh.</summary>
    // Full property dengan `get` berisi if/else = STATE MACHINE tahap visual, urutannya penting:
    // (1) sudah matang → tahap 4 (cepat, menang dengan "siap panen" sebelum hitungan lain);
    // (2) hari ke-0 → tahap 0 (bibit baru ditanam);
    // (3) sisanya dibagi rata ke 1, 2, 3. `span` dipakai pembagi, Math.Max(1, ...) mencegah bagi nol
    //     kalau DaysToMature = 1 (data valid minimal 1 menurut CropDatabase).
    public int Stage
    {
        get
        {
            if (IsReady) return StageCount - 1;   // 4 = siap panen
            if (DaysGrown == 0) return 0;         // 0 = baru ditanam

            // Hari tumbuh dibagi rata ke tahap 1, 2, 3
            int span = Math.Max(1, Data.DaysToMature - 1);
            return 1 + (DaysGrown - 1) * 3 / span;
        }
    }

    /// <summary>Contoh "crop_parsnip_2" atau "crop_dead".</summary>
    // SpriteKey dikirim ke Renderer lewat HoeDirt.Draw(); kunci komposisi: id data + tahap gambar.
    public string SpriteKey => IsDead ? "crop_dead" : $"crop_{Data.Id}_{Stage}";

    /// <summary>Dipanggil HoeDirt tiap pagi. Tumbuh 1 hari kalau kemarin disiram.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] STATE MACHINE HARIAN, urutan if/else tidak boleh ditukar:
    //   (1) IsDead                → return (kematian terminal, tidak bisa diselamatkan);
    //   (2) musim tidak cocok     → IsDead = true (tanaman lua musim mati, boundary dari CropData.CanGrowIn);
    //   (3) disiram && belum siap → DaysGrown++ (satu hari pertumbuhan per siraman).
    // INVARIANT: tanpa air tidak tumbuh; setelah IsReady tidak bertambah lagi; DaysGrown tidak pernah negatif.
    // Dipanggil HoeDirt.OnNewDay dengan IsWatered KEMARIN (air direset SETELAH ini), rujuk World/Objects/HoeDirt.cs.
    public void AdvanceDay(bool wasWatered, Season season)
    {
        if (IsDead)
            return;

        if (!Data.CanGrowIn(season))
        {
            IsDead = true;   // ganti ke musim yang tidak cocok -> mati
            return;
        }

        if (wasWatered && !IsReady)
            DaysGrown++;
    }

    /// <summary>
    /// Setelah dipanen: tanaman berbuah lagi (tomat, kale, jagung) mundur beberapa hari,
    /// atau hilang sama sekali (kentang, parsnip). HoeDirt yang memutuskan mana yang dipakai.
    /// </summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] INVARIANT regrow: Math.Max(0, ...) menjamin umur tidak pernah negatif. HoeDirt.DoHarvest() memanggil ini hanya kalau Data.Regrows; kalau tidak, Crop di-null-kan (lihat World/Objects/HoeDirt.cs).
    public void AfterHarvest()
    {
        DaysGrown = Math.Max(0, DaysGrown - Data.RegrowDays);
    }
}
