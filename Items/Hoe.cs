// =====================================================================
// SUMMARY — Hoe.cs
// Jenis: class, turunan Tool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: cangkul — mengubah tanah biasa jadi bedeng (HoeDirt), pintu masuk ke
//   sistem bertani: tanpa dicangkul, bibit tidak bisa ditanam.
// Ketergantungan: mewarisi Tool (Items/Tool.cs); memakai GameLocation/Tile (World/), HoeDirt
//   (World/Objects), ActionContext & ActionResult (Interfaces/). Dipakai Data/ItemRegistry.cs.
// Materi PBO: inheritance, override abstract method (ApplyEffect), loop foreach + array literal.
// =====================================================================
namespace FarmGame.Items;

/// <summary>Cangkul tua warisan kakek: daya tahannya rendah, penggantinya dibeli di toko.</summary>
public class Hoe : Tool
{
    public Hoe() : base("hoe", "Cangkul Tua", "Cangkul warisan kakek. Sudah uzur — buat cangkul baru di toko Bu Sari.", GameConfig.HoeDurability)
    {
    }

    public override int EnergyCost => 2;

    protected override EffectKind GetUseEffect(ActionContext context) => EffectKind.Dirt;

    // Isi "lubang" ApplyEffect() dari template method Tool.Use() — urutan cek energi & daya tahan
    // sudah diurus induk, di sini cukup logika cangkulnya.
    protected override ActionResult ApplyEffect(ActionContext context)
    {
        Point target = context.TargetTile;
        // `Tile?` = nullable: GetTile bisa null kalau koordinat di luar peta.
        Tile? tile = context.Location.Map.GetTile(target.X, target.Y);

        if (tile == null || !tile.IsTillable)
            return ActionResult.Fail("Tanah ini tidak bisa dicangkul.");

        if (!context.Location.IsTileFree(target))
            return ActionResult.Fail("Ada sesuatu di tanah ini.");

        // Tambah objek bedeng ke lokasi; penyiraman & tanam nanti terjadi pada objek HoeDirt ini.
        context.Location.Add(new HoeDirt(target));

        // MVP 6: petak tetangga ikut ganti gambar (bedeng menyambung), jadi nama gambarnya dihitung ulang
        Point t = target;
        foreach (Point around in new[] { new Point(t.X, t.Y - 1), new Point(t.X, t.Y + 1), new Point(t.X - 1, t.Y), new Point(t.X + 1, t.Y) })
        {
            if (context.Location.GetObjectAt(around) is HoeDirt dirt)
                dirt.InvalidateSprite();
        }
        return ActionResult.Ok();
    }
}
