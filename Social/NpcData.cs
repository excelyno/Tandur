// =====================================================================
// SUMMARY — NpcData.cs
// Jenis: class data + enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: cetakan data warga hasil deserialisasi npcs.json (nama, peran, dialog harian,
//   dialog akrab, dan daftar hadiah yang disukai/dibenci). Dipakai Npc untuk bicara & menerima hadiah.
// Ketergantungan: memakai Item.Matches (Items/) di TasteOf; dibaca lewat JsonDataFile oleh
//   Data/NpcDatabase.cs; dipakai oleh Entities/Npc.cs, World/Locations/Town.cs, UI/JournalMenu.cs.
// Materi PBO: class/property/enum (tipe data), komposisi List di dalam objek, method penilaian,
//   Model dalam MVC (data tanpa tampilan).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Social;

/// <summary>Seberapa suka warga pada sebuah hadiah.</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `enum` = tipe berisi konstanta bernama; nilainya dipetakan ke poin di Relationships.PointsForGift.
public enum GiftTaste
{
    Love,
    Like,
    Neutral,
    Hate
}

/// <summary>Data satu warga, dibaca dari Content/Data/npcs.json.</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Properti dicocokkan dengan kunci JSON oleh
//   JsonDataFile; pembaca & pencarian ada di Data/NpcDatabase.cs.
// [MATERI 6 — Association, Composition, dan Aggregation] Dialog & selera hadiah adalah List di dalam objek warga.
// [MATERI 11 — Model, View, Controller] Model: Npc memakai datanya, JournalMenu menampilkan hasilnya.
public class NpcData
{
    public string Id { get; set; } = "";        // "darto" (juga nama sprite "npc_darto_...")
    public string Name { get; set; } = "";      // "Pak Darto"
    public string Role { get; set; } = "";      // "Kepala Desa Tandur"
    public List<string> DailyLines { get; set; } = new();
    public List<string> HeartLines { get; set; } = new();   // kalimat khusus kalau sudah akrab
    public List<string> Loves { get; set; } = new();
    public List<string> Likes { get; set; } = new();
    public List<string> Hates { get; set; } = new();

    public GiftTaste TasteOf(Item item)
    {
        if (Loves.Any(item.Matches)) return GiftTaste.Love;
        if (Hates.Any(item.Matches)) return GiftTaste.Hate;
        if (Likes.Any(item.Matches)) return GiftTaste.Like;
        return GiftTaste.Neutral;
    }
}
