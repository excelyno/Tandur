// =====================================================================
// SUMMARY — CropDatabase.cs
// Jenis: class database in-memory (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: memuat semua data tanaman dari JSON SEKALI saat game mulai, memvalidasi
//   isinya, lalu menyajikannya sebagai Dictionary ber-key Id tanaman.
// Ketergantungan: memakai JsonDataFile.ReadList<T> (Data/JsonDataFile.cs), CropData
//   (Farming/CropData.cs), GameDataException (Data/GameDataException.cs); dipakai oleh
//   Core/Game.cs (properti Crops), Data/ItemRegistry.cs, Farming/LessonDatabase.cs,
//   Tests/LessonWidgetTests.cs.
// Materi PBO: komposisi data, Dictionary, validasi fail-fast, generic method
//   (lihat Data/JsonDataFile.cs), custom exception (lihat Data/GameDataException.cs).
// =====================================================================
namespace FarmGame.Data;

/// <summary>Kumpulan semua data tanaman. Dibaca SEKALI dari crops.json saat game mulai.</summary>
public class CropDatabase
{
    // Kamus id → data tanaman. Dictionary memberi pencarian by id hampir seketi (O(1)),
    // cocok karena Game sering meminta tanaman lewat id-nya.
    private readonly Dictionary<string, CropData> _crops = new();

    /// <summary>Semua tanaman (hanya bisa dibaca).</summary>
    // Expression-bodied property (`=>`): langsung mengembalikan _crops.Values.
    // IReadOnlyCollection = bisa diforeach TAPI tidak bisa ditambah/dihapus dari luar,
    // jadi isi database terlindungi dari perubahan yang tidak disengaja.
    public IReadOnlyCollection<CropData> All => _crops.Values;

    // Membaca file saat objek dibuat. path-nya dari Core/Game.cs:
    // DataPath("crops.json") = <folder aplikasi>/Content/Data/crops.json.
    public CropDatabase(string path)
    {
        string fileName = Path.GetFileName(path);

        // Validasi setiap tanaman
        // FAIL FAST: data yang salah ditolak SEKARANG (saat game mulai), bukan saat pemain
        // menanam — kalau tidak, bug data baru terlihat di tengah permainan. Semua error
        // dilempar sebagai GameDataException (lihat Data/GameDataException.cs).
        // ReadList<T> = generic method pembaca JSON: lihat Data/JsonDataFile.cs.
        foreach (CropData crop in JsonDataFile.ReadList<CropData>(path))
        {
            if (crop.DaysToMature <= 0)
                throw new GameDataException($"{fileName}: '{crop.Id}' daysToMature harus lebih dari 0.");
            if (crop.Seasons.Count == 0)
                throw new GameDataException($"{fileName}: '{crop.Id}' belum punya musim tanam.");
            // Cegah id kembar: kalau dua tanaman bernama sama, Dictionary akan diam-diam
            // menimpa satu sama lain — lebih baik gagal jelas di sini.
            if (_crops.ContainsKey(crop.Id))
                throw new GameDataException($"{fileName}: id tanaman '{crop.Id}' ganda.");

            _crops.Add(crop.Id, crop);
        }
    }

    // Akses by id dengan pesan error yang jelas — lebih berguna daripada membiarkan
    // Dictionary melempar KeyNotFoundException yang tidak menyebut konteksnya.
    public CropData Get(string id)
    {
        if (!_crops.ContainsKey(id))
            throw new GameDataException($"Tanaman '{id}' tidak ada di crops.json.");
        return _crops[id];
    }
}
