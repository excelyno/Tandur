// =====================================================================
// SUMMARY — QuestData.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: DTO (data transfer object) untuk satu quest dari Content/Data/quests.json.
//   Quest baru = objek JSON baru, tanpa kelas/kode baru; QuestLog memakai objek ini sebagai Model.
// Ketergantungan: memakai tipe dasar BCL (string, List<>, int); dipakai oleh Quests/QuestLog.cs,
//   Core/Game.cs, Entities/Npc.cs, UI/JournalMenu.cs, World/Objects/Interactives.cs,
//   Saving/SaveSystem.cs (id quest disimpan sebagai teks).
// Materi PBO: class/object/property (DTO), komposisi (quest memiliki objective & reward),
//   enkapsulasi lewat property dengan nilai awal, computed property, konstanta const.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Quests;

/// <summary>Data satu quest dari Content/Data/quests.json. Quest baru = objek JSON baru, tanpa kode baru.</summary>
public class QuestData
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Giver { get; set; } = "";               // "" = mulai otomatis
    public List<string> Requires { get; set; } = new();  // quest yang harus selesai dulu
    public QuestObjective Objective { get; set; } = new();
    public List<string> StartText { get; set; } = new(); // diucapkan pemberi saat memberi quest
    public List<string> EndText { get; set; } = new();   // diucapkan saat quest selesai
    public QuestReward Reward { get; set; } = new();

    public bool IsAutomatic => Giver == "";
}

/// <summary>
/// Tujuan quest. Type "talk" = bicara dengan Npc. Type "bring" = bawakan Amount buah Item ke Npc.
/// Item boleh berupa id ("parsnip") atau kategori ("category:fish").
/// </summary>
public class QuestObjective
{
    public const string Talk = "talk";
    public const string Bring = "bring";

    public string Type { get; set; } = "";
    public string Npc { get; set; } = "";
    public string Item { get; set; } = "";
    public int Amount { get; set; }
}

public class QuestReward
{
    public int Gold { get; set; }
    public List<QuestItemReward> Items { get; set; } = new();
    public int Friendship { get; set; }   // poin pertemanan dengan warga tujuan
}

public class QuestItemReward
{
    public string Id { get; set; } = "";
    public int Amount { get; set; }
}
