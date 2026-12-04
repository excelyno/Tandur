// =====================================================================
// SUMMARY — JsonDataFile.cs
// Jenis: static class utilitas pembaca JSON (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: membaca semua file data JSON (crops, fish, npcs, quests, mail, lessons)
//   dengan aturan baca yang sama dan aturan error yang sama (semua masalah dilempar
//   sebagai GameDataException yang pesannya mudah dibaca).
// Ketergantungan: memakai System.Text.Json (serialisasi bawaan .NET), File/Path (System.IO),
//   GameDataException (Data/GameDataException.cs); dipakai oleh Data/CropDatabase.cs,
//   Data/FishDatabase.cs, Data/NpcDatabase.cs, Quests/QuestLog.cs, Social/MailSystem.cs,
//   Farming/LessonDatabase.cs.
// Materi PBO: GENERIC TYPE <T> (penjelasan PENUH di bawah), static class, serialisasi/
//   DESERIALIZASI JSON (penjelasan PENUH di bawah), File I/O, try/catch, custom exception.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
// MATERI UTAMA 1: GENERIC TYPE <T>
// (1) APA ITU: generic = tipe "berlubang". Method ReadList<T> punya lubang T yang diisi saat
//     dipanggil: ReadList<CropData> menghasilkan List<CropData>, ReadList<NpcData> → List<NpcData>.
// (2) CARA KERJA: compiler mengecek tipe secara ketat (type-safe); saat deserialisasi, nama
//     properti di JSON dicocokkan ke nama property di class T, termasuk tipe datanya.
// (3) MENGAPA DIPAKAI: TANPA generic dibutuhkan satu method per jenis data (ReadCrops,
//     ReadFish, ...) atau kembalian object lalu di-cast manual (rawan salah). Dengan satu
//     method generic, enam file data berbeda dibaca dengan kode yang sama persis.
// (4) DI FILE INI: `List<T>? list` menyimpan hasil deserialisasi, diperiksa null/kosong
//     dulu sebelum dikembalikan.
// MATERI UTAMA 2: SERIALIZASI JSON (System.Text.Json)
// (1) Serialisasi = objek C# → teks JSON; DESERIALIZASI = teks JSON → objek C# (yang dipakai
//     di sini: JsonSerializer.Deserialize<List<T>>).
// (2) JsonSerializerOptions mengatur aturan baca supaya file data enak ditulis manusia:
//     PropertyNameCaseInsensitive (huruf besar/kecil nama properti tidak dipedulikan),
//     ReadCommentHandling.Skip (komentar // di dalam JSON dilewati), AllowTrailingCommas
//     (koma terakhir sebelum ] diperbolehkan), dan JsonStringEnumConverter ("Spring" di
//     JSON otomatis jadi nilai enum Season.Spring).
// (3) `static readonly Options` dibuat SEKALI dan dipakai ulang — membuat options itu
//     berbiaya, jadi tidak perlu dibuat ulang setiap kali membaca file.
// MATERI UTAMA 3: FILE I/O (System.IO)
// - File.Exists → cek keberadaan file dulu; File.ReadAllText(path) → baca seluruh isi file
//   menjadi satu string; Path.GetFileName → nama file saja (untuk pesan error).
// =====================================================================
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FarmGame.Data;

/// <summary>
/// Membaca file JSON berisi daftar data (crops.json, fish.json) dengan aturan yang SAMA:
/// boleh ada komentar //, koma di akhir, nama properti tidak peka huruf besar/kecil, musim ditulis "Spring".
/// Semua masalah file diubah jadi GameDataException yang mudah dibaca.
/// </summary>
// static class: tidak bisa di-new; semua anggotanya static, cukup dipanggil
// JsonDataFile.ReadList<T>(...) dari mana saja.
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static class` = kumpulan method utilitas; tidak perlu dibuat object.
public static class JsonDataFile
{
    // static readonly = dibuat SEKALI untuk seluruh aplikasi (semua database memakai aturan baca
    // yang sama) dan tidak pernah diganti ulang. JsonSerializerOptions = "pengaturan" serializer.
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,                 // "daysToMature" = DaysToMature
            ReadCommentHandling = JsonCommentHandling.Skip,     // boleh ada komentar //
            AllowTrailingCommas = true,
        };
        options.Converters.Add(new JsonStringEnumConverter()); // "Spring" -> Season.Spring
        return options;
    }

    public static List<T> ReadList<T>(string path)
    {
        // Fail-fast: file hilang = error data, bukan return List kosong (kalau List kosong
        // dibolehkan diam-diam, game berjalan "normal" tanpa satu tanaman pun — sulit dilacak).
        if (!File.Exists(path))
            throw new GameDataException("File data tidak ditemukan: " + path);

        string fileName = Path.GetFileName(path);
        List<T>? list;
        try
        {
            // Baca seluruh isi file jadi satu string, lalu deserialisasi → List<T>.
            // [MATERI 7 — Abstract Class, Interface, dan Class Library] `JsonSerializer` berasal dari class library BCL System.Text.Json — dipakai, bukan ditulis ulang.
            list = JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Options);
        }
        catch (JsonException ex)
        {
            // Error format JSON bawaan (JsonException) DIBUNGKUS menjadi GameDataException:
            // pesannya seragam, menyebut nama file, dan bisa ditangkap catch khusus di Program.cs.
            throw new GameDataException($"{fileName}: format JSON salah ({ex.Message}).");
        }

        // Kosong/tidak ada data juga dianggap error (fail-fast), bukan diam-diam sukses.
        if (list == null || list.Count == 0)
            throw new GameDataException(fileName + ": tidak ada data.");
        return list;
    }
}
