// =====================================================================
// SUMMARY — Produce.cs
// Jenis: class, turunan Food (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: hasil panen (parsnip, kentang, ...). Anak Food → bisa dimakan;
//   sebagai Item harganya > 0 → bisa dijual di kotak kirim. Data-driven seperti Seed.
// Ketergantungan: mewarisi Food (Items/Food.cs) -> Item (Items/Item.cs); memakai CropData
//   (Data/CropDatabase.cs). Dipakai Farming/Crop.cs (saat panen) & Data/ItemRegistry.cs.
// Materi PBO: inheritance, override property abstract, komposisi data.
// =====================================================================
namespace FarmGame.Items;

/// <summary>Hasil panen: bisa dijual (karena Item) DAN bisa dimakan (karena Food).</summary>
public class Produce : Food
{
    public CropData Data { get; }

    public Produce(CropData data)
        : base(data.Id, data.Name, $"Hasil panen. Pulihkan {data.EnergyRestore} energi kalau dimakan.", data.SellPrice)
    {
        Data = data;
    }

    public override ItemCategory Category => ItemCategory.Produce;

    // Harga beli bibit = SellPrice hasil panen; keduanya berbagi satu CropData.
    public override int EnergyRestore => Data.EnergyRestore;
}
