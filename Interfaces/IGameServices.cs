// =====================================================================
// SUMMARY — IGameServices.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "menu layanan" yang boleh diminta item & objek dunia dari game: membuat
//   item, membaca tanggal/jam, minta tidur, buka toko/kotak kirim, warp antarlokasi, dialog,
//   toast, partikel, suara, surat, minigame. Semua lewat SATU interface, tanpa kenal kelas Game.
// Ketergantungan: mengenalkan ItemRegistry, GameDate, Shop, ShippingBin, QuestLog, MailSystem,
//   LessonBook, Tool, Crop, EffectKind, dst. (tipe datanya, bukan logikanya); DIIMPLEMENTASIKAN
//   oleh Game (Core/Game.cs: `public class Game : IGameServices`); sampai ke objek dunia lewat
//   location.Services dan context.Services (Interfaces/ActionContext.cs).
// Materi PBO: dependency inversion, service locator, polymorphism via interface (teori
//   interface lengkap: lihat Interfaces/ActionContext.cs).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>
/// Layanan game yang boleh dipakai item dan objek dunia TANPA mereka kenal kelas Game.
/// Contoh: HoeDirt butuh membuat item hasil panen, Seed butuh tahu musim, pintu butuh minta tidur,
/// meja toko butuh tahu jam dan membuka menu toko.
/// Game yang mengimplementasikan interface ini.
/// </summary>
// MATERI: DEPENDENCY INVERSION + SERVICE LOCATOR (versi dari sisi interface ini).
// (1) Apa: prinsip "modul tingkat tinggi tidak boleh bergantung pada modul tingkat rendah;
//     keduanya bergantung pada ABSTRAKSI (interface)". Item alat/bibit (tingkat rendah) dan
//     Game (tingkat tinggi) sama-sama "menghadap" ke interface ini, bukan saling menembus.
// (2) Cara kerja di sini: interface mendefinisikan DAFTAR LAYANAN (method & data di bawah) →
//     Game MENYEDIAKAN semuanya dengan menulis `class Game : IGameServices` (Core/Game.cs) →
//     objek dunia menerima referensi DALAM BENTUK IGameServices dan memanggil layanannya,
//     mis. BreakingTool.cs memanggil context.Services.ShowPickup(...).
// (3) SIAPA YANG MENGIMPLEMENTASIKAN & KENAPA: hanya Game. Ia adalah satu-satunya pemilik
//     "kekuatan game" (jam, peta, UI, suara). Item dan objek dunia butuh sebagian kecil
//     kekuatan itu (Seed butuh musim, HoeDirt butuh ItemRegistry untuk buah panen, pintu
//     butuh WarpTo, meja toko butuh jam + OpenShop). Tanpa interface ini mereka harus
//     menerima kelas Game utuh — bisa memanggil SEMUA punya Game (membolongkan encapsulation)
//     dan semua file saling memegang semua file. Dengan interface, objek dunia hanya
//     "melihat menu", tidak pernah melihat dapurnya.
// (4) SERVICE LOCATOR: objek dunia tidak dilayani satu per satu; ia memegang SATU objek
//     IGameServices (dari location.Services / context.Services) dan MINTA layanan saat
//     perlu, seperti mencari di satu loket informasi. Inilah varian "service locator" dari
//     dependency inversion. Versi lengkap alurnya (Game → state → location → objek) sudah
//     dibahas di Core/Game.cs, blok "KONSEP UTAMA 2" — lihat di sana.
// (5) Kalau tidak dipakai: mengubah layanan (mis. ganti cara memutar suara) menyentuh semua
//     objek; dengan interface, hanya Game yang berubah, kontrak tetap.
public interface IGameServices
{
    // Cara membaca interface ini: property get-only = DATA yang boleh dibaca;
    // method void/bernilai kembali = PERINTAH ("tolak lakukan ini"). Tiap anggota = satu layanan.
    // "Pabrik" item: Create("hoe") membuat objek item baru dari data JSON (Data/ItemRegistry.cs).
    ItemRegistry Items { get; }
    // Tanggal hari ini di game (musim & hari) — dipakai bibit untuk cek musim tanam.
    GameDate Date { get; }

    /// <summary>MVP 2: jam sekarang (menit sejak 00:00), untuk jam buka toko.</summary>
    int TimeOfDay { get; }

    /// <summary>Minta hari diakhiri (tidur).</summary>
    void RequestSleep();

    /// <summary>MVP 2: buka menu toko.</summary>
    void OpenShop(Shop shop);

    /// <summary>Buka menu kotak kirim (tas & isi kotak, drag & drop).</summary>
    void OpenShippingBin(ShippingBin bin);

    /// <summary>MVP 3: pindahkan pemain ke lokasi lain (pintu rumah).</summary>
    void WarpTo(string locationName, Point tile);

    /// <summary>MVP 3: mulai memancing (isi tenaga lempar ke arah hadap pemain).</summary>
    void StartFishing();

    // ---------- MVP 4: cerita & efek ----------

    /// <summary>Buku quest (warga bertanya: punya quest? quest selesai?).</summary>
    QuestLog Quests { get; }

    /// <summary>
    /// Tampilkan kotak dialog beberapa halaman. onFinished dipanggil setelah halaman terakhir.
    /// portrait = nama sprite wajah (boleh null).
    /// </summary>
    // `Action? onFinished` = CALLBACK (delegate): method yang dikirim pemanggil dan dipanggil
    // Game SETELAH dialog selesai — "telepon balik". `IReadOnlyList` = daftar yang boleh
    // DIBACA tapi tidak boleh diubah penerima (encapsulation di tanda tangan method).
    void ShowDialogue(string speaker, IReadOnlyList<string> pages, Action? onFinished = null, string? portrait = null);

    /// <summary>Pesan singkat di kiri bawah (toast).</summary>
    void Notify(string message, bool success = true);

    /// <summary>MVP 8: alat habis daya tahannya — hancur dan hilang dari tas pemain.</summary>
    void BreakTool(Tool tool);

    /// <summary>Efek partikel di posisi dunia (serpihan kayu, percikan air, ...).</summary>
    void SpawnEffect(EffectKind kind, Vector2 worldPosition);

    // ---------- MVP 5: umpan balik & surat ----------

    /// <summary>Ikon barang + "+6 Kayu" yang melayang naik dari posisi dunia ini.</summary>
    void ShowPickup(Item item, int amount, Vector2 worldPosition);

    /// <summary>Teks melayang biasa (contoh "+10 energi", "-1g").</summary>
    void ShowFloatingText(string text, Vector2 worldPosition, Color color);

    /// <summary>Layar bergetar sebentar (pohon tumbang).</summary>
    void ShakeCamera(float strength, float seconds);

    /// <summary>Putar efek suara ("hoe", "coin", "pop", ...). Aman jika suara tidak ada.</summary>
    void PlaySound(string name);

    /// <summary>Kotak surat pemain.</summary>
    MailSystem Mail { get; }

    /// <summary>Jam bertambah (duduk di bangku).</summary>
    void PassTime(int minutes);

    // ---------- Minigame bercocok tanam ----------

    /// <summary>Bintang & tingkat petani (Buku Tani).</summary>
    LessonBook Lessons { get; }

    /// <summary>
    /// Buka minigame panen tanaman ini (pertama kali = pelajaran lengkap, setelahnya = versi cepat).
    /// True = minigame terbuka dan `apply` dipanggil setelah selesai. False = tidak punya minigame, langsung panen.
    /// </summary>
    bool RunHarvestLesson(Crop crop, Action apply);

    /// <summary>Buka minigame hama. Tanaman digambar sesuai keadaannya sekarang (crop.SpriteKey).</summary>
    bool RunPestLesson(Crop crop, HazardKind pest, Action apply);
}
