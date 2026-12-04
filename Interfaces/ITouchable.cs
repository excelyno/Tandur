// =====================================================================
// SUMMARY — ITouchable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda yang bereaksi saat dilewati/diinjak (rumput liar & bunga
//   bergoyang, daun beterbangan).
// Ketergantungan: memakai Character (Entities/Character.cs); diimplementasikan oleh GrassTuft &
//   Flowers (World/Objects/Scenery.cs); dipanggil dari World/GameLocation.cs saat karakter
//   bergerak dan tile barunya berisi benda `is ITouchable`.
// Materi PBO: interface & kontrak — lihat Interfaces/ActionContext.cs.
// =====================================================================
namespace FarmGame.Interfaces;

// Mirip IBumpable (lihat Interfaces/IBumpable.cs), bedanya dipicu MELEWATI/menginjak tile,
// bukan menabrak penghalang.
/// <summary>Kontrak (MVP 5): benda yang bisa diinjak dan bereaksi (rumput liar & bunga bergoyang, daun beterbangan).</summary>
public interface ITouchable
{
    // Serupa dengan OnBumped (Interfaces/IBumpable.cs): kejadian masuk yang dipanggil pihak lain;
    // bedanya hanya kejadian "diinjak dilewati" vs "ditabrak terhalang".
    void OnTouched(Character by);
}
