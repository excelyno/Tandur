// =====================================================================
// SUMMARY — Fish.cs
// Jenis: class, turunan Food (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: ikan hasil memancing (MVP 3). Karena anak Food, otomatis bisa dimakan
//   (Eat() diwarisi); karena Item di ujung hierarki, otomatis bisa dijual (BasePrice > 0).
// Ketergantungan: mewarisi Food (Items/Food.cs) -> Item (Items/Item.cs); memakai FishData
//   (Data/FishDatabase.cs). Dipakai FishingState (hasil tangkapan) & Data/ItemRegistry.cs.
// Materi PBO: inheritance bertingkat, override property abstract (EnergyRestore).
// =====================================================================
namespace FarmGame.Items;

/// <summary>Ikan hasil memancing (MVP 3): bisa dijual dan dimakan. Datanya dari fish.json.</summary>
public class Fish : Food
{
    public FishData Data { get; }

    public Fish(FishData data)
        : base(data.Id, data.Name, $"Ikan segar. Pulihkan {data.EnergyRestore} energi kalau dimakan.", data.SellPrice)
    {
        Data = data;
    }

    public override ItemCategory Category => ItemCategory.Fish;

    // Mengisi kewajiban abstract EnergyRestore milik Food dengan angka dari data JSON.
    public override int EnergyRestore => Data.EnergyRestore;
}
