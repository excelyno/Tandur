// =====================================================================
// SUMMARY — SaveData.cs
// Jenis: class data (DTO) + satu class pendamping SlotSave (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: seluruh isi save.json dalam bentuk data polos (angka/teks/list/dictionary) supaya
//   mudah diserialisasi System.Text.Json dan tetap dibaca manusia. Menyimpan nomor versi, waktu,
//   pemain, tas, pertemanan, quest, surat, kotak kirim, dan objek dunia per lokasi.
// Ketergantungan: memakai ObjectSave (Saving/ObjectSave.cs), List/Dictionary (BCL); dipakai oleh
//   SaveSystem.Save/Capture (mengisi) dan SaveSystem.Read/Apply (membaca).
// Materi PBO: DTO, property initializer, versi skema, komposisi (List<SlotSave>, Dictionary<...>),
//   sentinel -1 sebagai penanda "bukan ini", nullable.
// Materi kuliah (referensi): 1 Pengenalan Dasar C#; 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Saving;

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Class DTO: kumpulan property publik, tanpa method bisnis; SaveSystem yang melakukan terjemahan ke/from objek game.
/// <summary>
/// Isi file simpanan (MVP 5). Hanya data polos (angka, teks, daftar) supaya mudah diubah jadi JSON
/// dan mudah dibaca manusia. Objek game TIDAK disimpan langsung; SaveSystem yang menerjemahkan.
/// </summary>
public class SaveData
{
    // Versi = nomor skema; penomoran ini memberi tahu fitur apa yang sudah ada di file lama (lihat komentar asli).
    public int Version { get; set; } = 6;   // 2 = kotak kirim per slot, 3 = bintang, 4 = seed hutan, 5 = daya tahan alat, 6 = upgrade tas
    public string SavedAt { get; set; } = "";

    // Seed dunia (bentuk hutan prosedural). 0 = simpanan lama sebelum MVP 7.
    public int WorldSeed { get; set; }

    // Waktu
    public int Year { get; set; } = 1;
    public string Season { get; set; } = "Spring";
    public int Day { get; set; } = 1;
    public int TimeOfDay { get; set; }

    // Pemain
    public string Location { get; set; } = "";
    public int TileX { get; set; }
    public int TileY { get; set; }
    public string Facing { get; set; } = "Down";
    public int Gold { get; set; }
    public int Stamina { get; set; }
    public int SelectedSlot { get; set; }
    public int BackpackLevel { get; set; }        // MVP 9: level tas (0 = standar 12 slot)
    // [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: SaveData memiliki List<SlotSave>, bukan mewarisinya; tiap slot adalah objek data tersendiri.
    public List<SlotSave> Inventory { get; set; } = new();

    // Dictionary memetakan id ke nilai, List menyimpan urutan.
    // Warga, quest, surat
    public Dictionary<string, int> Friendship { get; set; } = new();
    public List<string> TalkedToday { get; set; } = new();
    public List<string> GiftedToday { get; set; } = new();
    public List<string> ActiveQuests { get; set; } = new();
    public List<string> CompletedQuests { get; set; } = new();
    public List<string> ReadMail { get; set; } = new();
    public List<string> UnreadMail { get; set; } = new();

    // Kotak kirim dan dunia
    public List<SlotSave> ShippingBin { get; set; } = new();
    // [MATERI 6 — Association, Composition, dan Aggregation] Dictionary bertingkat: nama lokasi -> daftar ObjectSave; SaveSystem.RestoreObjects memakainya untuk membangun ulang tiap lokasi.
    public Dictionary<string, List<ObjectSave>> Locations { get; set; } = new();

    // Minigame bercocok tanam: id minigame -> bintang (0..3)
    public Dictionary<string, int> LessonStars { get; set; } = new();
}

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Class pendamping: satu slot tas ATAU satu tumpukan di kotak kirim, dipakai dua kali oleh SaveData.
/// <summary>Satu slot tas / satu tumpukan di kotak kirim.</summary>
public class SlotSave
{
    public int Slot { get; set; }
    public string Item { get; set; } = "";
    public int Quantity { get; set; }
    // [MATERI 5 — Enkapsulasi (Encapsulation)] -1 = "bukan penyiram": sentinel menggantikan nullable int di JSON; SaveSystem.FromSlot hanya memulihkan bila >= 0.
    public int Water { get; set; } = -1;           // isi penyiram (-1 = bukan penyiram)
    public int Durability { get; set; } = -1;      // sisa daya tahan alat (MVP 8; -1 = bukan alat / penuh)
}
