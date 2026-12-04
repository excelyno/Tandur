// =====================================================================
// SUMMARY — Food.cs
// Jenis: abstract class, anak dari Item, mengimplementasikan interface IEdible
//   (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: induk semua barang yang bisa DIMAKAN (hasil panen, ikan, barang liar).
//   Cara makan (cek energi penuh -> pulihkan energi) ditulis sekali di sini.
// Ketergantungan: mewarisi Item (Items/Item.cs); mengimplementasikan IEdible (Interfaces/IEdible.cs);
//   memakai Player & Stamina (Entities/). Diwarisi oleh Produce.cs, Fish.cs, Forageable.cs.
// Materi PBO: abstract class, interface, abstract property, template serupa Tool.Use().
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Induk semua barang yang bisa dimakan (hasil panen, ikan).
/// Cara makan ditulis SEKALI di sini; turunan cukup bilang berapa energinya.
/// </summary>
public abstract class Food : Item, IEdible
{
    // Sama seperti Tool: SATU induk class (Item) + SATU interface (IEdible, lihat Interfaces/IEdible.cs).
    // Kontrak IEdible menuntut EnergyRestore + Eat() — EnergyRestore dibuat abstract di sini,
    // dan Eat() langsung diisi sekali untuk semua makanan (cukup diwariskan, tidak perlu override).
    protected Food(string id, string name, string description, int basePrice)
        : base(id, name, description, basePrice)
    {
    }

    /// <summary>Energi yang pulih kalau dimakan. WAJIB diisi turunan.</summary>
    // Abstract: angka energinya beda-beda per makanan (parsnip vs ikan) — tiap turunan mengisi
    // dari datanya sendiri (Data.EnergyRestore atau field sendiri).
    public abstract int EnergyRestore { get; }

    // Method dari kontrak IEdible. Pola persis template method ala Tool.Use() tapi sederhana:
    // urutan tetap (cek dulu, baru efek) ditulis di sini, angkanya dari turunan.
    public ActionResult Eat(Player eater)
    {
        if (eater.Stamina.Current >= eater.Stamina.Max)
            return ActionResult.Fail("Energimu sudah penuh.");

        eater.Stamina.Restore(EnergyRestore);
        return ActionResult.Ok($"Makan {Name}. +{EnergyRestore} energi");
    }
}
