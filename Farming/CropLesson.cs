namespace FarmGame.Farming;

/// <summary>Gerakan tangan yang dipakai sebuah minigame. Satu nilai = satu kelas turunan LessonWidget.</summary>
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
public class CropLesson
{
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

    public LessonWidgetKind Kind =>
        Enum.TryParse(Widget, ignoreCase: true, out LessonWidgetKind kind) ? kind : LessonWidgetKind.Pick;

    public bool IsEvent => CropId.Length == 0;

    public HazardKind PestKind =>
        Enum.TryParse(Pest, ignoreCase: true, out HazardKind kind) ? kind : HazardKind.None;
}
