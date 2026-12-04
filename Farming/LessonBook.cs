// =====================================================================
// SUMMARY — LessonBook.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "Buku Tani" — menyimpan bintang (0..3) per id minigame. Nilai 0 tetap dicatat
//   (= sudah pernah dilihat) supaya tutorial tidak muncul terus. Menyediakan Grade/GradeName yang
//   memberi bonus panen, plus ToSave/Restore untuk file simpanan. Bintang lama tidak pernah turun.
// Ketergantungan: memakai Dictionary<string,int> dan LINQ; dipakai oleh Core/Game.cs (properti Lessons),
//   Core/States/CropLessonState.cs (Record), Saving/SaveSystem.cs (ToSave/Restore), UI/JournalMenu.cs,
//   World/Objects/HoeDirt.cs (HarvestAmount membaca Grade).
// Materi PBO: enkapsulasi (field private + IReadOnlyDictionary), invariant (Clamp/Max), computed
//   property (TotalStars/MaxStars/Grade), komposisi dictionary, Model (MVC).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Catatan bintang pemain untuk setiap minigame (Buku Tani).
/// 0 bintang tetap dicatat = "sudah pernah dilihat", supaya tutorial tidak muncul terus.
/// </summary>
// [MATERI 5 — Enkapsulasi (Encapsulation)] State disembunyikan di field private; dunia luar hanya memakai method Record/StarsFor dan properti baca-saja.
public class LessonBook
{
    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: Buku memiliki Dictionary<string,int> — pasangan (id pelajaran → bintang). Konsep Dictionary sama: Data/CropDatabase.cs, Farming/LessonDatabase.cs.
    private readonly Dictionary<string, int> _stars = new();

    // IReadOnlyDictionary = bisa dibaca tapi tidak bisa diubah dari luar; konsep sama: CropDatabase.All.
    public IReadOnlyDictionary<string, int> Stars => _stars;

    public int TotalStars => _stars.Values.Sum();

    public int MaxStars => Math.Max(1, _stars.Count) * 3;

    /// <summary>0 = Tunas, 1 = Bibit, 2 = Muda, 3 = Ahli. Mulai Muda, panen dapat +1 buah. (13 pelajaran x 3 = 39 bintang)</summary>
    public int Grade
    {
        get
        {
            int total = TotalStars;
            if (total >= 24) return 3;
            if (total >= 19) return 2;
            if (total >= 11) return 1;
            return 0;
        }
    }

    public string GradeName => Grade switch
    {
        3 => "Ahli Tani",
        2 => "Petani Muda",
        1 => "Bibit Harapan",
        _ => "Tunas Baru"
    };

    public int StarsFor(string lessonId) => _stars.GetValueOrDefault(lessonId);

    public bool HasSeen(string lessonId) => _stars.ContainsKey(lessonId);

    /// <summary>Simpan bintang. Bintang lama tidak pernah turun (latihan tidak menghapus hasil terbaik).</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] INVARIANT dua lapis: Math.Clamp membatasi 0..3, Math.Max memastikan hasil terbaik lama tidak tertimpa nilai lebih rendah.
    public void Record(string lessonId, int stars)
    {
        int clamped = Math.Clamp(stars, 0, 3);
        if (_stars.TryGetValue(lessonId, out int old))
            _stars[lessonId] = Math.Max(old, clamped);
        else
            _stars[lessonId] = clamped;
    }

    public void Restore(Dictionary<string, int>? stars)
    {
        _stars.Clear();
        if (stars == null)
            return;
        foreach (var (id, value) in stars)
            _stars[id] = Math.Clamp(value, 0, 3);
    }

    public Dictionary<string, int> ToSave() => new(_stars);
}
