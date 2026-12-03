// =====================================================================
// SUMMARY — IDayUpdatable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda yang berubah saat ganti hari (tanaman tumbuh 1 hari,
//   tanah mengering, tunggul tumbuh jadi pohon lagi). Teori interface lengkap: lihat
//   Interfaces/ActionContext.cs.
// Ketergantungan: memakai GameDate (Core/); DIIMPLEMENTASIKAN oleh TreeStump &
//   HoeDirt (World/Objects/BreakableScenery.cs, World/Objects/HoeDirt.cs); DIPANGGIL oleh
//   GameLocation.OnNewDay (`obj is IDayUpdatable dayUpdatable`), yang dipicu lokasi
//   Farm/Forest/Town saat tidur.
// Materi PBO: interface & kontrak, polymorphism via interface, interface segregation.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak: sesuatu yang berubah saat ganti hari (tanaman tumbuh, tanah mengering).</summary>
public interface IDayUpdatable
{
    // Dipanggil sekali saat hari berganti; tanggal baru diberikan sebagai parameter supaya benda
    // bisa menghitung (mis. tanaman bertambah 1 hari kedewasaan). Pemanggilnya World/GameLocation.cs
    // menyaring benda dengan `is IDayUpdatable` — pola polymorphism via interface (IBreakable.cs).
    void OnNewDay(GameDate newDate);
}
