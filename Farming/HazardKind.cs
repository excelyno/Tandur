// =====================================================================
// SUMMARY — HazardKind.cs
// Jenis: enum + static class helper (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Daftar hama tanaman (None/Aphid/Snail/Crow/Mold) dan tampilannya: nama manusia
//   (Name) serta warna titik penanda (DotColor). Hama tidak mematikan, tapi kalau dibiarkan 2 hari
//   panen berikutnya berkurang 1 buah.
// Ketergantungan: dipakai oleh Farming/CropData.cs (string Pest → Hazard), CropLesson.cs (PestKind),
//   LessonDatabase.cs (kunci _byPest), World/Objects/HoeDirt.cs (field Hazard), ScrubWidget/ShooWidget.
// Materi PBO: enum, static class & static method, switch expression, parsing string menjadi enum.
// Materi kuliah (referensi): 1 Pengenalan Dasar C#; 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation).
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Hama yang bisa menyerang tanaman. Dibaca dari crops.json ("pest": "aphid").
/// Hama TIDAK mematikan tanaman: kalau dibiarkan 2 hari, panen berkurang 1 buah.
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Enum memberi nama pada nilai; `None` = 0 = tidak ada hama (nilai awal saat tanaman sehat).
public enum HazardKind
{
    None,
    Aphid,   // kutu daun: tomat, terong
    Snail,   // bekicot: kentang, kale, labu
    Crow,    // burung: jagung
    Mold     // jamur: kembang kol
}

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static class`: tidak bisa di-new, hanya helper; dipanggil lewat nama tipe, mis. HazardInfo.Name(hazard) di HoeDirt.
// switch expression = if/else bertingkat ringkas: tiap arms memetakan satu nilai enum ke satu hasil. `_` = default.
public static class HazardInfo
{
    public static string Name(HazardKind kind) => kind switch
    {
        HazardKind.Aphid => "kutu daun",
        HazardKind.Snail => "bekicot",
        HazardKind.Crow => "burung",
        HazardKind.Mold => "jamur",
        _ => "hama"
    };

    /// <summary>Warna tanda di atas tanaman (biar anak mudah melihat).</summary>
    // Mapping kedua: enum → warna. Sama seperti Name(), tapi hasilnya System.Drawing.Color;
    // `Transparent` dipakai untuk None supaya tidak ada titik yang terlihat.
    public static Color DotColor(HazardKind kind) => kind switch
    {
        HazardKind.Aphid => System.Drawing.Color.FromArgb(90, 200, 90),
        HazardKind.Snail => System.Drawing.Color.FromArgb(210, 170, 110),
        HazardKind.Crow => System.Drawing.Color.FromArgb(60, 60, 80),
        HazardKind.Mold => System.Drawing.Color.FromArgb(235, 235, 235),
        _ => System.Drawing.Color.Transparent
    };
}
