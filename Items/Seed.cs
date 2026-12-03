// =====================================================================
// SUMMARY — Seed.cs
// Jenis: class, anak dari Item, mengimplementasikan interface IUsable
//   (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: bibit. SATU class untuk SEMUA jenis bibit — bedanya hanya data CropData
//   yang dibawa (data-driven design): id, nama, harga, musim, lama tumbuh, semuanya dari JSON.
// Ketergantungan: mewarisi Item (Items/Item.cs); mengimplementasikan IUsable (Interfaces/IUsable.cs);
//   memakai CropData (Data/CropDatabase.cs) dan Crop (Farming/Crop.cs). Dipakai ItemRegistry & Shop.
// Materi PBO: inheritance, interface, komposisi (has-a data), pattern matching `is not`.
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Bibit. SATU kelas untuk semua jenis bibit; bedanya hanya di CropData.
/// Ditanam ke HoeDirt yang kosong, kalau musimnya cocok.
/// </summary>
public class Seed : Item, IUsable
{
    // Komposisi: satu bibit MEMBAWA satu paket data tanamannya. Satu class ini melayani
    // semua jenis bibit (parsnip, kentang, ...) — menambah bibit baru = tambah data JSON, bukan class baru.
    public CropData Data { get; }

    // Datanya diteruskan ke constructor Item; deskripsi bahkan dirangkai dari data.
    // Harga jual bibit = setengah harga beli (aturan ekonomi game), jadi argumen terakhir dibagi 2.
    public Seed(CropData data)
        : base(data.SeedId, data.SeedName,
               $"Tanam di tanah yang dicangkul. Panen dalam {data.DaysToMature} hari.",
               data.SeedPrice / 2)   // bibit dijual setengah harga beli
    {
        Data = data;
    }

    public override ItemCategory Category => ItemCategory.Seed;

    public bool ConsumesOnUse => true;   // bibit berkurang 1 setiap ditanam

    // Kontrak IUsable (lihat Interfaces/IUsable.cs). Berbeda dengan Tool yang punya daya tahan,
    // bibit "dipakai habis": property di atas yang memberi tahu pemanggil untuk mengurangi jumlah.
    public ActionResult Use(ActionContext context)
    {
        if (context.Location.GetObjectAt(context.TargetTile) is not HoeDirt dirt)
            return ActionResult.Fail("Bibit harus ditanam di tanah yang sudah dicangkul.");

        if (dirt.HasCrop)
            return ActionResult.Fail("Sudah ada tanaman di sini.");

        if (!Data.CanGrowIn(context.Services.Date.Season))
            return ActionResult.Fail($"{Data.Name} tidak bisa tumbuh di musim ini.");

        // new Crop(Data) = tanaman dibuat dari data yang sama; bagian bertani ada di Farming/Crop.cs.
        dirt.Plant(new Crop(Data));
        context.Services.SpawnEffect(EffectKind.Dirt, Tool.TileCenter(context.TargetTile));
        context.Services.PlaySound("plant");
        return ActionResult.Ok();
    }
}
