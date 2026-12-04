// =====================================================================
// SUMMARY — CropData.cs
// Jenis: class data / POCO (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Data satu jenis tanaman hasil deserialisasi Content/Data/crops.json. Hanya
//   berisi properti data dan turunan hitungan (SeedId, Regrows, Hazard, CanGrowIn) — bukan logika
//   yang mengubah keadaan. Menambah tanaman = menambah baris JSON, bukan membuat kelas baru.
// Ketergantungan: memakai List<Season> dan HazardKind (Farming/HazardKind.cs); dipakai oleh
//   Data/CropDatabase.cs, Farming/Crop.cs (Crop.Data), Farming/LessonDatabase.cs dan minigame.
// Materi PBO: class & auto-property dengan initializer, komposisi (List<Season>), computed property,
//   Model (data) dalam MVC.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Data satu jenis tanaman, dibaca dari Content/Data/crops.json.
/// Menambah tanaman baru = menambah baris JSON, BUKAN membuat kelas baru.
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `CropData` = cetakan data: setiap baris JSON di crops.json menjadi satu objek (dibaca di Data/CropDatabase.cs).
public class CropData
{
    // Auto-property dengan initializer "" mencegah null. `set` PUBLIC memang diperlukan System.Text.Json
    // untuk mengisi objek saat deserialisasi; setelah itu objek ini hanya dibaca (lihat Farming/Crop.cs).
    public string Id { get; set; } = "";            // "parsnip" (juga Id item hasil panen)
    public string Name { get; set; } = "";          // "Parsnip"
    public string SeedName { get; set; } = "";      // "Bibit Parsnip"
    public int SeedPrice { get; set; }              // harga beli bibit (toko di MVP 2)
    public int SellPrice { get; set; }              // harga jual hasil panen
    public int DaysToMature { get; set; }           // berapa hari disiram sampai siap panen
    public int EnergyRestore { get; set; }          // energi kalau dimakan
    // [MATERI 6 — Association, Composition, dan Aggregation] CropData HAS-A List<Season>: "memiliki beberapa musim tanam". Kumpulan objek (bukan satu objek) = komposisi; dipakai CanGrowIn di bawah.
    public List<Season> Seasons { get; set; } = new();

    /// <summary>0 = sekali panen lalu tanaman hilang. Lebih dari 0 = berbuah lagi setelah N hari.</summary>
    // 0 dipakai HoeDirt.DoHarvest() untuk Menghapus Crop dari petak; > 0 memanggil Crop.AfterHarvest().
    public int RegrowDays { get; set; }

    /// <summary>Hama yang bisa datang: "" / "aphid" / "snail" / "crow" / "mold".</summary>
    public string Pest { get; set; } = "";

    /// <summary>Id item bibit, contoh "parsnip_seeds".</summary>
    // Expression-bodied property: hasil dihitung dari Id, tidak perlu field sendiri.
    public string SeedId => Id + "_seeds";

    /// <summary>Panen berulang (tomat, cabai, kale, jagung) atau sekali habis (kentang, labu).</summary>
    public bool Regrows => RegrowDays > 0;

    // Try-pattern string → enum: kalau "pest" di JSON salah ketik, hasilnya None (bukan exception saat main).
    // Pola validasi fail-fast yang lebih ketat ada di Data/CropDatabase.cs & Farming/LessonDatabase.cs.
    public HazardKind Hazard =>
        Enum.TryParse(Pest, ignoreCase: true, out HazardKind kind) ? kind : HazardKind.None;

    // Dipakai Crop.AdvanceDay(): tanaman yang ditanam di luar musimnya mati, bukan sekadar berhenti tumbuh.
    public bool CanGrowIn(Season season) => Seasons.Contains(season);
}
