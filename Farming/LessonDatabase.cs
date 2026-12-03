// =====================================================================
// SUMMARY — LessonDatabase.cs
// Jenis: class database in-memory (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Memuat semua minigame dari Content/Data/lessons.json SEKALI saat game mulai,
//   memvalidasi isinya (id ganda, widget salah ketik, tanaman/hama tidak ada, dua pelajaran untuk
//   satu tanaman/hama), lalu mengindeksnya per tanaman dan per hama untuk pencarian cepat.
// Ketergantungan: memakai JsonDataFile.ReadList<T> (Data/JsonDataFile.cs), GameDataException
//   (Data/GameDataException.cs), CropLesson, CropDatabase (Data/CropDatabase.cs), HazardKind;
//   dipakai oleh Core/Game.cs (LessonData), Core/States/CropLessonState.cs, Tests/LessonWidgetTests.cs.
// Materi PBO: komposisi (List + dua Dictionary), generic + File I/O/JSON (Class Library), fail-fast
//   validation, custom exception, parsing enum.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Kumpulan minigame dari Content/Data/lessons.json. Dibaca SEKALI saat game mulai.
/// Dicek saat memuat: id ganda, tanaman/hama yang tidak ada, jenis gerakan salah ketik,
/// dan tanaman/hama yang punya dua pelajaran.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] File I/O + JSON via JsonDataFile.ReadList<T> (BCL System.Text.Json/System.IO); pola dan validasi sama seperti Data/CropDatabase.cs.
public class LessonDatabase
{
    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: database memiliki tiga koleksi: daftar lengkap + dua indeks Dictionary untuk pencarian O(1) by crop / by pest.
    private readonly Dictionary<string, CropLesson> _byCrop = new();
    private readonly Dictionary<HazardKind, CropLesson> _byPest = new();
    private readonly List<CropLesson> _all = new();

    public IReadOnlyList<CropLesson> All => _all;

    public LessonDatabase(string path, CropDatabase crops)
    {
        string fileName = Path.GetFileName(path);

        // File I/O/JSON: JsonDataFile.ReadList<T> (Data/JsonDataFile.cs) mengubah seluruh isi lessons.json
        // jadi List<CropLesson> sekali jalan. Validasi FAIL FAST di konstruktor: kesalahan data muncul
        // saat game mulai, bukan di tengah minigame (pola sama: Data/CropDatabase.cs).
        foreach (CropLesson lesson in JsonDataFile.ReadList<CropLesson>(path))
        {
            if (lesson.Id.Length == 0)
                throw new GameDataException($"{fileName}: ada minigame tanpa id.");
            if (_all.Any(other => other.Id == lesson.Id))
                throw new GameDataException($"{fileName}: id minigame '{lesson.Id}' ganda.");
            if (!Enum.TryParse(lesson.Widget, ignoreCase: true, out LessonWidgetKind _))
                throw new GameDataException($"{fileName}: minigame '{lesson.Id}' memakai widget '{lesson.Widget}' yang tidak dikenal.");

            _all.Add(lesson);

            if (lesson.IsEvent)
            {
                HazardKind pest = lesson.PestKind;
                if (pest == HazardKind.None)
                    throw new GameDataException($"{fileName}: minigame hama '{lesson.Id}' harus punya \"pest\" (aphid/snail/crow/mold).");
                if (!_byPest.TryAdd(pest, lesson))
                    throw new GameDataException($"{fileName}: hama '{lesson.Pest}' punya lebih dari satu minigame.");
                continue;
            }

            if (!crops.All.Any(crop => crop.Id == lesson.CropId))
                throw new GameDataException($"{fileName}: minigame '{lesson.Id}' memakai tanaman '{lesson.CropId}' yang tidak ada di crops.json.");
            if (!_byCrop.TryAdd(lesson.CropId, lesson))
                throw new GameDataException($"{fileName}: tanaman '{lesson.CropId}' punya lebih dari satu minigame.");
        }
    }

    /// <summary>Minigame panen untuk tanaman ini, atau null kalau tidak punya (langsung panen biasa).</summary>
    public CropLesson? ForCrop(string cropId) => _byCrop.GetValueOrDefault(cropId);

    /// <summary>Minigame untuk jenis hama ini, atau null (hama langsung hilang).</summary>
    public CropLesson? ForPest(HazardKind pest) => _byPest.GetValueOrDefault(pest);
}
