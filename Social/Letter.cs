// =====================================================================
// SUMMARY — Letter.cs
// Jenis: class data (entity) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: satu surat dari mail.json: hari datang, pengirim, isi (Pages), lampiran (Items),
//   dan uang. Menjadi isi antrean MailSystem, lalu dibaca kotak surat di dunia.
// Ketergantungan: memakai QuestItemReward (lampiran); dipakai oleh Social/MailSystem.cs,
//   World/Objects/Interactives.cs (kotak surat: ambil surat + bagi lampiran), Saving/SaveSystem.cs (lewat MailSystem).
// Materi PBO: class/property (model data), komposisi (List di dalam objek), deserialisasi JSON via JsonDataFile.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Social;

/// <summary>Satu surat dari mail.json. Datang pada hari tertentu (hitungan hari sejak mulai, hari 1 = hari pertama).</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `Letter` = class data; satu object dibuat dari satu entri mail.json.
// [MATERI 6 — Association, Composition, dan Aggregation] Pages/Items adalah List di dalam surat: komposisi, bukan pewarisan.
// [MATERI 11 — Model, View, Controller] Model: MailSystem mengatur antreannya, Interactives/UI yang menampilkan isinya.
public class Letter
{
    // Id dipakai MailSystem untuk cek "pernah datang / sudah dibaca"; Day dibandingkan dengan
    // MailSystem.DayNumber(date). Nilai awal "" dan new() menyiapkan properti sebelum diisi
    // deserialisasi System.Text.Json (aturan baca ada di Data/JsonDataFile.cs).
    public string Id { get; set; } = "";
    public int Day { get; set; }
    public string From { get; set; } = "";
    public List<string> Pages { get; set; } = new();
    public List<QuestItemReward> Items { get; set; } = new();
    public int Gold { get; set; }
}
