// =====================================================================
// SUMMARY — ToolKind.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menyebut JENIS alat pemukul yang dibutuhkan untuk menghancurkan sebuah
//   benda dunia. Penghubung bertipe antara BreakingTool (Items/BreakingTool.cs) dan
//   IBreakable.RequiredTool (Interfaces/IBreakable.cs): pohon butuh Axe, batu butuh Pickaxe.
// Ketergantungan: dipakai oleh BreakingTool.cs, Axe.cs, Pickaxe.cs, dan objek dunia IBreakable.
// Materi PBO: enum sebagai pembeda yang aman (konsep enum: lihat Items/ItemCategory.cs).
// =====================================================================
namespace FarmGame.Items;

/// <summary>Alat apa yang dibutuhkan untuk menghancurkan sebuah benda (IBreakable).</summary>
public enum ToolKind
{
    Axe,       // kapak: pohon, ranting
    Pickaxe    // beliung: batu, kerikil
}
