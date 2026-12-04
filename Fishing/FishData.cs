// =====================================================================
// SUMMARY — FishData.cs
// Jenis: class data (DTO / plain data class) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menyimpan satu baris data ikan dari Content/Data/fish.json (harga, musim,
//   difficulty, ukuran, fakta, gaya melawan) dan menyediakan cara membuat gaya serta mengundi ukuran.
//   Ini bagian Model: tidak tahu cara menggambar dan tidak menyimpan objek game hidup.
// Ketergantungan: memakai FishBehavior (Fishing/FishBehavior.cs), Season (Systems/Season.cs), Random (BCL);
//   dipakai oleh Data/FishDatabase.cs, Data/ItemRegistry.cs, Items/Fish.cs, Core/States/FishingState.cs,
//   Fishing/ReelFight.cs (lewat CreateBehavior), UI/FishingView.cs (kartu tangkapan).
// Materi PBO: DTO, property dengan initializer, komposisi (string Behavior -> objek FishBehavior),
//   method pembantu, enum Season, Random.
// Materi kuliah (referensi): 1 Pengenalan Dasar C#; 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Fishing;

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Class data polos: semua information disimpan sebagai property public dengan initializer (nilai awal saat objek dibuat).
/// <summary>Data satu jenis ikan, dibaca dari Content/Data/fish.json. Ikan baru = baris JSON baru.</summary>
public class FishData
{
    // Setiap property = satu kolom JSON. `= ""` mencegah null sehingga deserialisasi tidak meledak.
    public string Id { get; set; } = "";            // "carp" (juga Id item, sprite "fish_carp")
    public string Name { get; set; } = "";          // "Ikan Mas"
    public int SellPrice { get; set; }
    // tenaga yang dikembalikan kalau ikan dimakan
    public int EnergyRestore { get; set; }
    public int Difficulty { get; set; }             // 1 (gampang) .. 5 (susah)
    // [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: FishData "memiliki" List<Season> (anggota berupa objek lain), bukan mewarisi Season.
    public List<Season> Seasons { get; set; } = new();
    // Teks gaya ini nanti diterjemahkan jadi objek FishBehavior oleh CreateBehavior().
    public string Behavior { get; set; } = "calm";  // gaya melawan: calm | dart | jumper | diver (lihat FishBehavior)
    public int MinSize { get; set; } = 10;          // ukuran terkecil (cm)
    public int MaxSize { get; set; } = 30;          // ukuran terbesar (cm)
    public string Fact { get; set; } = "";          // satu fakta singkat untuk anak, tampil di kartu tangkapan

    // Contains = anggota List: musim tersedia kalau muncul di daftar ini.
    public bool IsAvailableIn(Season season) => Seasons.Contains(season);

    // [MATERI 6 — Association, Composition, dan Aggregation] Delegasi ke pabrik FishBehavior: data teks -> objek perilaku; FishingState memakainya saat Bite: `new ReelFight(Fish.CreateBehavior(), Fish.Difficulty)`.
    /// <summary>Objek gaya melawan baru untuk satu kali tarik-ulur.</summary>
    public FishBehavior CreateBehavior() => FishBehavior.FromName(Behavior);

    // [MATERI 1 — Pengenalan Dasar C#] `Random.Next(min, max + 1)` menghasilkan bilangan bulat dengan batas atas INKLUSIF, jadi +1 diperlukan.
    /// <summary>Ukuran acak ikan yang baru tertangkap (cm).</summary>
    public int RollSize(Random rng) => rng.Next(MinSize, MaxSize + 1);
}
