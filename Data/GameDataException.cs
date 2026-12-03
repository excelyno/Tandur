// =====================================================================
// SUMMARY — GameDataException.cs
// Jenis: class exception kustom, mewarisi Exception (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: penanda error DATA (file JSON hilang/rusak/isinya salah), dipisahkan dari
//   error bug program supaya mudah ditangkap dan pesannya enak dibaca.
// Ketergantungan: mewarisi System.Exception; dilempar oleh Data/JsonDataFile.cs, Data/*.cs
//   (database & ItemRegistry); ditangkap di Program.cs (`catch (GameDataException ex)`).
// Materi PBO: custom exception, INHERITANCE (pewarisan) dari Exception,
//   constructor chaining `base()`.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
// MATERI UTAMA: CUSTOM EXCEPTION
// (1) APA ITU: class error buatan sendiri yang mewarisi Exception — semua kemampuan exception
//     bawaan (property Message, StackTrace, bisa di-throw dan di-catch) ikut terbawa gratis.
// (2) CARA KERJA: `throw new GameDataException("...")` melempar objek ini ke atas sampai ada
//     yang menangkap. Kunci inheritance: `catch (GameDataException)` HANYA menangkap tipe ini,
//     sedangkan catch induk seperti `catch (Exception)` menangkap semuanya. Program.cs punya
//     catch khusus GameDataException, sehingga error data ditampilkan rapi, bukan crash.
// (3) MENGAPA DIPAKAI DI SINI: satu tipe = satu kategori masalah. try/catch bisa membedakan
//     "data salah" (tipe ini) dari "kode salah" (mis. NullReferenceException). Database boleh
//     melempar error ini dari mana saja tanpa perlu try/catch di setiap tempat.
// (4) DI FILE INI: satu-satunya anggota adalah constructor yang menerima pesan lalu
//     MENERUSKANNYA ke constructor induk lewat `: base(message)` (constructor chaining).
//     Tanpa `base(message)`, pesan tidak akan tersimpan di property Message milik Exception.
// (5) CONTOH MINI: Data/JsonDataFile.cs melempar ini saat crops.json tidak ada / formatnya
//     salah; CropDatabase melempar saat isi tidak valid; Program.cs menangkapnya dan
//     menampilkan pesan lalu keluar dengan rapi.
// =====================================================================
namespace FarmGame.Data;

/// <summary>Error khusus kalau file data (crops.json) hilang, rusak, atau isinya salah.</summary>
// [MATERI 3 — Inheritance dan Class Diagram] GameDataException mewarisi Exception: semua sifat exception bawaan ikut terbawa.
public class GameDataException : Exception
{
    public GameDataException(string message) : base(message)
    {
    }
}
