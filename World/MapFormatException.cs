// =====================================================================
// SUMMARY — MapFormatException.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: custom exception (pengecualian khusus) untuk kegagalan file
//   map — tidak ada, kosong, atau formatnya salah. Dilempar MapLoader dan
//   GameLocation.AddBuilding; ditangkap spesifik di Program.cs.
// Ketergantungan: mewarisi System.Exception (bawaan .NET); dipakai oleh
//   World/MapLoader.cs dan World/GameLocation.cs.
// Materi PBO: custom exception — TEORI LENGKAP (kenapa & cara membuat) lihat
//   Data/GameDataException.cs; file ini contoh penerapannya.
// =====================================================================
namespace FarmGame.World;

/// <summary>
/// Error khusus kalau file map tidak ada atau formatnya salah.
/// Mewarisi Exception bawaan .NET, jadi bisa ditangkap secara spesifik di Program.
/// </summary>
// Custom exception: class sendiri yang mewarisi Exception, sehingga error map punya
// "tipe" spesifik — `catch (MapFormatException ex)` di Program.cs hanya menangkap
// error map dan menampilkan pesannya, tanpa menelan bug lain yang kebetulan ikut
// melempar Exception. Teori lengkap custom exception: lihat Data/GameDataException.cs.
public class MapFormatException : Exception
{
    // `: base(message)` meneruskan pesan ke constructor Exception bawaan,
    // jadi di catch, ex.Message berisi teks yang dilempar MapLoader.
    public MapFormatException(string message) : base(message)
    {
    }
}
