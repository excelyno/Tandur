// =====================================================================
// SUMMARY — IBreakable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda dunia yang bisa dipukul hancur dengan alat tertentu —
//   memisahkan logika "memukul" dari jenis alat maupun jenis benda (teori interface lengkap:
//   lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai ToolKind, ActionContext, ActionResult; DIIMPLEMENTASIKAN oleh
//   BreakableScenery (abstract, World/Objects/BreakableScenery.cs) → Tree, Pine, Rock, Twig,
//   Pebble; DIPANGGIL oleh BreakingTool.cs (`is IBreakable target && target.RequiredTool == Kind`)
//   dan Game.cs (petunjuk cursor "alat berguna di sini").
// Materi PBO: interface & kontrak, polymorphism via interface, interface segregation.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak: benda dunia yang bisa dipukul sampai hancur dengan alat tertentu (pohon, batu).</summary>
public interface IBreakable
{
    // Alat apa yang wajib dipakai (Axe untuk pohon, Pickaxe untuk batu). Di interface hanya tanda
    // tangan; setiap kelas pengimplementasi (pohon, batu, ...) mengembalikan nilainya sendiri.
    ToolKind RequiredTool { get; }

    /// <summary>Satu pukulan. Pukulan terakhir menghancurkan benda dan memberi bahan ke tas.</summary>
    // Satu pukulan; kelas pengimplementasi menentukan sendiri efeknya (hp berkurang, hancur,
    // memberi kayu/batu ke tas pemain). Mengembalikan ActionResult (lihat Interfaces/ActionResult.cs)
    // agar penebang tahu berhasil/tidak tanpa mengenal detail kelas yang dipukul.
    ActionResult TakeHit(ActionContext context);
}
