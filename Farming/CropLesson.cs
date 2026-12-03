// =====================================================================
// SUMMARY — CropLesson.cs
// Jenis: class data + enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Data satu minigame bercocok tanam dari Content/Data/lessons.json (judul, tujuan,
//   fakta, jumlah aksi, gerakan). Enum LessonWidgetKind memetakan satu nilai JSON ke satu widget;
//   CropId kosong menandakan pelajaran hama (event), bukan panen.
// Ketergantungan: memakai HazardKind (Farming/HazardKind.cs); dipakai oleh Farming/LessonDatabase.cs,
//   Farming/LessonWidget.Create(), ketujuh *Widget.cs, Core/States/CropLessonState.cs.
// Materi PBO: enum, auto-property dengan nilai awal, computed property (Kind/IsEvent/PestKind),
//   association data (CropId / Pest), Model (MVC).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>Gerakan tangan yang dipakai sebuah minigame. Satu nilai = satu kelas turunan LessonWidget.</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Enum = tipe nilai bernama; tiap anggota adalah satu gerakan, dipetakan ke satu widget di LessonWidget.Create().
public enum LessonWidgetKind
{
    Pull,    // cabut: goyang kiri-kanan dulu, lalu tarik (parsnip ke atas, jagung ke bawah)
    Cut,     // potong: sabet tangkai tepat di garisnya (kembang kol, labu)
    Twist,   // putar: pegang buah lalu putar pelan sampai lepas (tomat)
    Pick,    // petik: klik yang benar di tanaman, biarkan yang salah (terong, cabai, kale, jamur)
    Scrub,   // gosok: usap pelan sampai bersih (gali kentang, kutu daun)
    Snail,   // ambil bekicot dari sela daun, masukkan ember
    Shoo     // usir burung sebelum sampai ke tanaman
}

/// <summary>
/// Data satu minigame bercocok tanam, dibaca dari Content/Data/lessons.json.
/// Satu pelajaran = cara memanen satu tanaman, atau cara menangani satu jenis hama.
/// Pertama kali = pelajaran lengkap (cara main, fakta, bintang). Setelahnya = versi cepat tiap panen.
/// </summary>
// [MATERI 11 — Model, View, Controller] MODEL: CropLesson hanya data aturan main; Controller-nya Core/States/CropLessonState.cs, View-nya UI/CropLessonView.cs.
public class CropLesson
{
    // Properti `string` ber-initializer: nilai pengganti disediakan JSON; `int Count` default 1 lewat initializer di bawah.
    public string Id { get; set; } = "";
    public string CropId { get; set; } = "";   // "" = pelajaran hama (berlaku untuk semua tanaman)
    public string Pest { get; set; } = "";     // aphid | snail | crow | mold (hanya pelajaran hama)
    public string Widget { get; set; } = "Pick";
    public string Title { get; set; } = "";
    public string Goal { get; set; } = "";
    public string Fact { get; set; } = "";
    public string Tip { get; set; } = "";

    /// <summary>Berapa kali aksi harus berhasil (buah dipetik, tangkai dipotong, burung diusir...).</summary>
    public int Count { get; set; } = 1;

    /// <summary>Pull: true = ditarik ke bawah (tongkol jagung), false = ke atas (umbi).</summary>
    public bool PullDown { get; set; }

    /// <summary>Berapa kali boleh salah. Lewat dari ini = tetap selesai dengan 1 bintang.</summary>
    public int WrongAllowed { get; set; } = 2;

    // Computed property: string di JSON ("Pull", "cut", ...) diterjemahkan ke enum; fallback = Pick.
    // LessonWidget.Create() memakai Kind ini untuk memilih widget konkret (polimorfisme).
    public LessonWidgetKind Kind =>
        Enum.TryParse(Widget, ignoreCase: true, out LessonWidgetKind kind) ? kind : LessonWidgetKind.Pick;

    // IsEvent = pelajaran HAMA (berlaku untuk semua tanaman), dibedakan dari pelajaran PANEN yang punya CropId.
    public bool IsEvent => CropId.Length == 0;

    // Sama seperti Kind, tapi untuk hama; dipakai LessonDatabase._byPest & PickWidget.IsMold.
    public HazardKind PestKind =>
        Enum.TryParse(Pest, ignoreCase: true, out HazardKind kind) ? kind : HazardKind.None;
}
