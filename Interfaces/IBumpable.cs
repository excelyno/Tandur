// =====================================================================
// SUMMARY — IBumpable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda yang bereaksi saat DITABRAK karakter (semak bergoyang).
//   Interface 1 method saja — kemampuan sesempit mungkin, sesuai interface segregation
//   (teori interface lengkap: lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai Character (Entities/Character.cs); DIIMPLEMENTASIKAN oleh Bush
//   (World/Objects/Scenery.cs: `class Bush : Scenery, IBumpable`); DIPANGGIL dari
//   Character.cs saat gerak terhalang: `FindBlocker(wanted, this) is IBumpable bumped`.
// Materi PBO: interface & kontrak, polymorphism via interface, interface segregation.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak (MVP 5): benda yang bereaksi kalau ditabrak (semak bergoyang).</summary>
public interface IBumpable
{
    // Parameter `Character by` = siapa yang menabrak, supaya benda bisa bereaksi sesuai pelakunya.
    // Nama On... = konvensi "kejadian masuk": method ini dipanggil pihak lain SAAT kejadian terjadi;
    // benda ini pasif (hanya merespons), bukan yang memicunya.
    void OnBumped(Character by);
}
