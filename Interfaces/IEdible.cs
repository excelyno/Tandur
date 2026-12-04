// =====================================================================
// SUMMARY — IEdible.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak item yang bisa dimakan untuk memulihkan energi. Player tidak
//   perlu tahu jenis makanannya — cukup `SelectedItem is IEdible food` lalu food.Eat(...)
//   (teori interface lengkap: lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai Player, ActionResult; DIIMPLEMENTASIKAN oleh Food (abstract,
//   Items/Food.cs: `class Food : Item, IEdible`) → turunannya Produce, Fish, Forageable;
//   DIPANGGIL oleh Player.cs (makan dari tas) dan BackpackState.cs (menu tas).
// Materi PBO: interface & kontrak, polymorphism via interface, interface segregation.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak: item yang bisa dimakan untuk memulihkan energi.</summary>
public interface IEdible
{
    int EnergyRestore { get; }

    ActionResult Eat(Player eater);
}
