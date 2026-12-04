// =====================================================================
// SUMMARY — ObjectSave.cs
// Jenis: class data (DTO) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "foto" satu benda dunia di file simpanan: jenis (Kind), tile (X/Y), angka tambahan
//   (umur tunggul, hari tumbuh, ...) dan teks id. Menjadi jembatan antara ISaveable.ToSave() dan
//   SavedObjectFactory.Create() — objek hidup tidak pernah ditulis langsung ke JSON.
// Ketergantungan: memakai Point (BCL/System.Drawing) dan Dictionary (BCL); dipakai oleh SaveData.Locations,
//   SaveSystem.Capture/RestoreObjects, SavedObjectFactory.Create, kontrak ISaveable.ToSave(), serta
//   World/Objects (BreakableScenery, TreeStump, Forage, HoeDirt).
// Materi PBO: DTO, property dengan initializer, constructor overload + optional parameter, komposisi
//   (Dictionary sebagai anggota), computed property, lookup aman (GetValueOrDefault).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Saving;

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] DTO: class yang hanya membawa data; bentuknya sengaja datar agar JsonSerializer bisa menulisnya tanpa konfigurasi khusus.
/// <summary>
/// Satu benda dunia di file simpanan: jenisnya, tile-nya, dan angka-angka tambahan (umur tunggul, hari tumbuh, ...).
/// Bentuknya sengaja sederhana supaya file JSON mudah dibaca manusia.
/// </summary>
public class ObjectSave
{
    // Kind dipakai SavedObjectFactory sebagai kunci switch ("tree", "stump", "hoedirt", ...).
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    // [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: ObjectSave memiliki Dictionary<string,int> untuk data tambahan; kunci bebas per jenis benda, jadi tidak perlu satu class per jenis.
    public Dictionary<string, int> Data { get; set; } = new();
    public string Text { get; set; } = "";   // id tanaman / id barang liar

    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] Constructor eksplisit kosong tetap diperlukan agar System.Text.Json punya jalur membuat objek saat deserialisasi.
    public ObjectSave()
    {
    }

    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] Constructor overload dengan `text = ""` (optional parameter): pemanggil boleh mengirim 2 atau 3 argumen.
    public ObjectSave(string kind, Point tile, string text = "")
    {
        Kind = kind;
        X = tile.X;
        Y = tile.Y;
        Text = text;
    }

    // Computed property: Point dibentuk ulang dari X/Y, bukan disimpan dua kali (menghindari data dobel di JSON).
    public Point Tile => new(X, Y);

    // [MATERI 5 — Enkapsulasi (Encapsulation)] GetValueOrDefault mengembalikan 0 untuk kunci yang belum ada (misal save dari versi lama), jadi tidak perlu try/catch di setiap pemanggil.
    public int Get(string key) => Data.GetValueOrDefault(key);
}
