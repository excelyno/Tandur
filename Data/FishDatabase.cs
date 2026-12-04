// =====================================================================
// SUMMARY — FishDatabase.cs
// Jenis: class database in-memory + pemilih acak berbobot (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: memuat semua data ikan dari JSON saat game mulai, memvalidasinya, dan
//   memilih ikan yang menggigit kail secara acak (ikan mudah lebih sering muncul).
// Ketergantungan: memakai JsonDataFile.ReadList<T> (Data/JsonDataFile.cs), FishData
//   (Fishing/FishData.cs), GameDataException, LINQ (Where/Sum/Any/ToList), Season;
//   dipakai oleh Core/Game.cs (properti Fish) dan Data/ItemRegistry.cs (membuat item Fish).
// Materi PBO: komposisi data, validasi fail-fast, undian berbobot (weighted random), LINQ,
//   const, nullable return.
// =====================================================================
namespace FarmGame.Data;

/// <summary>Kumpulan semua data ikan dari fish.json, plus cara memilih ikan yang menggigit kail.</summary>
public class FishDatabase
{
    // const = konstanta compile-time: nilainya tertanam saat kompilasi dan tidak bisa berubah.
    public const int MinDifficulty = 1;
    public const int MaxDifficulty = 5;

    // List (bukan Dictionary seperti CropDatabase) karena urutan data dipakai untuk undian
    // berbobot di PickRandom; pencarian by id tidak dibutuhkan di sini.
    private readonly List<FishData> _fish = new();

    public IReadOnlyList<FishData> All => _fish;

    public FishDatabase(string path)
    {
        string fileName = Path.GetFileName(path);

        foreach (FishData fish in JsonDataFile.ReadList<FishData>(path))
        {
            if (fish.Difficulty < MinDifficulty || fish.Difficulty > MaxDifficulty)
                throw new GameDataException($"{fileName}: '{fish.Id}' difficulty harus {MinDifficulty}..{MaxDifficulty}.");
            if (fish.Seasons.Count == 0)
                throw new GameDataException($"{fileName}: '{fish.Id}' belum punya musim.");
            if (fish.MinSize <= 0 || fish.MaxSize < fish.MinSize)
                throw new GameDataException($"{fileName}: '{fish.Id}' ukuran harus 0 < minSize <= maxSize.");
            // Fail-fast seperti di Data/CropDatabase.cs: semua kesalahan data ketahuan saat
            // game mulai. CreateBehavior dipanggil di sini supaya gaya ikan yang salah ketik
            // melempar GameDataException SEKARANG, bukan saat pertama kali memancing.
            fish.CreateBehavior();   // gaya salah ketik -> GameDataException sekarang, bukan saat memancing
            if (_fish.Any(other => other.Id == fish.Id))
                throw new GameDataException($"{fileName}: id ikan '{fish.Id}' ganda.");

            _fish.Add(fish);
        }
    }

    // UNDIAN BERBOBOT (weighted random): tiap ikan punya bobot (MaxDifficulty + 1 - difficulty),
    // jadi difficulty 1 lima kali lebih sering daripada difficulty 5. Caranya:
    // jumlah semua bobot, undi angka 0..total-1, lalu kurangi bobot satu ikan per ikan sampai
    // angka undian "habis" — ikan tempat angkanya habis itulah yang terpilih.
    // `available[^1]` = elemen terakhir (index from end, tanda ^) — jaring pengaman.
    // Tipe balikan `FishData?` (nullable): bisa null kalau tidak ada ikan yang musim ini.
    /// <summary>
    /// Pilih ikan acak yang ada di musim ini. Ikan susah lebih jarang menggigit:
    /// peluang = (6 - difficulty), jadi difficulty 1 lima kali lebih sering dari difficulty 5.
    /// Null kalau tidak ada ikan di musim ini.
    /// </summary>
    public FishData? PickRandom(Season season, Random rng)
    {
        List<FishData> available = _fish.Where(fish => fish.IsAvailableIn(season)).ToList();
        if (available.Count == 0)
            return null;

        int totalWeight = available.Sum(Weight);
        int roll = rng.Next(totalWeight);
        foreach (FishData fish in available)
        {
            roll -= Weight(fish);
            if (roll < 0)
                return fish;
        }
        return available[^1];
    }

    private static int Weight(FishData fish) => MaxDifficulty + 1 - fish.Difficulty;
}
