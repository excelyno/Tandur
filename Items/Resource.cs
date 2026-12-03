// =====================================================================
// SUMMARY — Resource.cs
// Jenis: class, turunan langsung Item (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: bahan mentah (MVP 3): kayu dari pohon, batu dari bebatuan. Contoh class
//   turunan PALING SEDERHANA: hanya wajib mengisi Category, sisanya semua diwarisi dari Item.
// Ketergantungan: mewarisi Item (Items/Item.cs). Dipakai Data/ItemRegistry.cs (id "wood"/"stone").
// Materi PBO: inheritance — biaya mewarisi sangat kecil, keuntungan konsistensi besar.
// =====================================================================
namespace FarmGame.Items;

/// <summary>Bahan mentah (MVP 3): kayu dari pohon, batu dari bebatuan. Bisa dijual murah.</summary>
public class Resource : Item
{
    // Constructor hanya meneruskan data ke `base(...)` — tidak punya perilaku tambahan.
    public Resource(string id, string name, string description, int basePrice)
        : base(id, name, description, basePrice)
    {
    }

    // Satu-satunya kewajiban abstract dari Item. Bisa dijual karena BasePrice-nya > 0 dari data.
    public override ItemCategory Category => ItemCategory.Resource;
}
