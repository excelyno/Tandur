// =====================================================================
// SUMMARY — SoundPlayer.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Pemutar efek suara (MVP 6): memuat semua file WAV dari Assets/SFX sekali saat
//   game mulai, mengelompokkan varian ("hoe", "hoe_2", "hoe_3" → grup "hoe"), lalu Play() memutar
//   satu varian acak (tidak sama dengan yang terakhir) plus debounce 30 ms anti klik dobel.
// Ketergantungan: memakai class library .NET: System.Media.SoundPlayer (API platform untuk WAV),
//   System.Text.RegularExpressions, System.IO (Path/Directory), koleksi Dictionary/List, Random;
//   dipakai Core/Game.cs (field Sounds; Game.PlaySound() → PlayVaried) yang diekspos lewat
//   Interfaces/IGameServices.cs, sehingga Items/Tool.cs, World/Objects/*, dan States/* bisa memutar suara.
// Materi PBO: enkapsulasi (semua state private; kegagalan audio ditelan try/catch agar game tetap jalan),
//   komposisi (field berupa Dictionary/List berisi objek), constructor initialization,
//   penggunaan class library BCL (System.Media, System.IO, Regex).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
using System.Media;
using System.Text.RegularExpressions;

namespace FarmGame.Rendering;

/// <summary>
/// Pemutar efek suara (MVP 6): file WAV kecil di Assets/SFX
/// (dibuat Tools/procedural_audio.py, lihat DOKUMENTASI_AUDIO.md).
///
/// Setiap suara punya beberapa varian berakhiran angka: "hoe", "hoe_2", "hoe_3".
/// Semua varian itu dikelompokkan, lalu satu dipilih acak setiap kali diputar
/// supaya pengulangan tidak terdengar seperti robot.
/// File dimuat sekali saat game mulai; nama yang tidak ada = diabaikan (tidak crash).
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Class pemutar suara biasa (bukan static) karena
// menyimpan state per instance. Catatan: namanya BENTROK dengan System.Media.SoundPlayer dari BCL —
// karena itu di dalam file dipanggil dengan nama lengkap "System.Media.SoundPlayer" (fully qualified).
public class SoundPlayer
{
    /// <summary>Akhiran varian: "hoe_2" -> "hoe".</summary>
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Regex dari class library BCL: pola @"_(\d+)$"
    // mencari akhiran "_angka" untuk mengelompokkan varian; RegexOptions.Compiled = pola dikompilasi sekali agar cepat.
    private static readonly Regex VariantSuffix = new(@"_(\d+)$", RegexOptions.Compiled);

    // [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: class ini MEMILIKI koleksi objek lain
    // sebagai field — Dictionary key → pemutar suara, key → daftar nama varian, key → varian terakhir.
    private readonly Dictionary<string, System.Media.SoundPlayer> _sounds = new();
    private readonly Dictionary<string, List<string>> _variants = new();
    private readonly Dictionary<string, string> _lastVariant = new();
    private readonly Random _rng = new();
    private long _lastPlayed;          // cegah 2 suara sama berturut-turut dalam 0,03 detik (klik dobel)
    private string _lastRequested = "";

    // Konstruktor: semua pemuatan aset dilakukan di sini, sekali saat objek dibuat (Core/Game.cs) —
    // game loop tidak pernah membaca file lagi. Kalau folder tidak ada, konstruktor langsung selesai
    // (dictionary kosong → HasAny false, game tetap jalan tanpa suara).
    public SoundPlayer()
    {
        // [MATERI 7 — Abstract Class, Interface, dan Class Library] System.IO (Path.Combine, Directory.Exists,
        // Directory.GetFiles): class library BCL untuk File I/O — membaca daftar file .wav lalu membuat satu
        // pemutar (System.Media.SoundPlayer, API platform) untuk tiap file.
        string folder = Path.Combine(AppContext.BaseDirectory, "Assets", "SFX");
        if (!Directory.Exists(folder))
            return;

        foreach (string file in Directory.GetFiles(folder, "*.wav"))
        {
            string key = Path.GetFileNameWithoutExtension(file) ?? file;
            _sounds[key] = new System.Media.SoundPlayer(file);

            // "hoe" dan "hoe_2"/"hoe_3" masuk ke grup yang sama.
            string baseName = VariantSuffix.Replace(key, "");
            if (baseName.Length == 0)
                baseName = key;

            if (!_variants.TryGetValue(baseName, out List<string>? list))
            {
                list = new List<string>();
                _variants[baseName] = list;
            }
            list.Add(key);
        }

        foreach (List<string> list in _variants.Values)
            list.Sort(StringComparer.Ordinal);
    }

    // Property read-only expression-bodied: true bila ada suara yang berhasil dimuat (dipakai untuk cek cepat).
    public bool HasAny => _sounds.Count > 0;

    /// <summary>Putar suara by name ("hoe", "coin", ...). Aman dipanggil dari mana saja.</summary>
    // Method publik utama. Urutan: guard clause (belum ada suara → batal), debounce 30 ms untuk nama yang
    // sama beruntun, lalu cari grup varian; nama yang tidak dikenal hanya diabaikan (tidak melempar exception).
    public void Play(string name)
    {
        if (_sounds.Count == 0)
            return;

        long now = Environment.TickCount64;
        if (now - _lastPlayed < 30 && name == _lastRequested)
            return;
        _lastRequested = name;
        _lastPlayed = now;

        if (!_variants.TryGetValue(name, out List<string>? options) || options.Count == 0)
        {
            if (_sounds.TryGetValue(name, out System.Media.SoundPlayer? single))
                PlayPlayer(single);
            return;
        }

        string key = PickVariant(name, options);
        if (_sounds.TryGetValue(key, out System.Media.SoundPlayer? player))
            PlayPlayer(player);
    }

    /// <summary>Nama lama dipertahankan supaya pemanggil PlaySound() tidak berubah.</summary>
    // Adapter nama lama: satu baris yang meneruskan ke Play(); kode pemanggil lama tidak perlu diubah.
    public void PlayVaried(string name) => Play(name);

    /// <summary>Pilih varian acak, tapi jangan yang barusan diputar.</summary>
    // Acak tapi anti pengulangan: kalau index yang kena = varian terakhir (dan ada >1 pilihan), geser sekali
    // ke index lain dengan arithmetic modular — jadi varian sama tidak pernah keluar dua kali berturut-turut.
    private string PickVariant(string name, List<string> options)
    {
        string? last = _lastVariant.TryGetValue(name, out string? previous) ? previous : null;

        int index = _rng.Next(options.Count);
        if (options.Count > 1 && options[index] == last)
            index = (index + 1 + _rng.Next(options.Count - 1)) % options.Count;

        string key = options[index];
        _lastVariant[name] = key;
        return key;
    }

    // [MATERI 5 — Enkapsulasi (Encapsulation)] Penanganan error dipusatkan di satu method private: kegagalan
    // perangkat audio (misal speaker sibuk) ditangkap catch dan diabaikan — gameplay tidak boleh crash karena suara.
    private static void PlayPlayer(System.Media.SoundPlayer player)
    {
        try
        {
            player.Play();   // async internal SoundPlayer: tidak memblok game loop
        }
        catch
        {
            // suara gagal diputar (perangkat sibuk): abaikan, game tetap jalan
        }
    }
}
