// =====================================================================
// SUMMARY — WateringCan.cs
// Jenis: class, turunan Tool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: penyiram — dua mode dalam satu alat: menghadap air = isi ulang (gratis),
//   menghadap bedeng = siram (habiskan air + energi + daya tahan).
// Ketergantungan: mewarisi Tool (Items/Tool.cs); memakai HoeDirt, IWaterSource (Interfaces/),
//   Tile/TileType (World/), GameConfig. Dipakai Data/ItemRegistry.cs & SaveSystem (RestoreWater).
// Materi PBO: inheritance, override property & method (polymorphism bertingkat), komposisi
//   (isi air punya state sendiri), pattern matching `is not`.
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Penyiram: menyiram HoeDirt (pakai air dan energi),
/// atau diisi ulang di tile air (gratis energi).
/// </summary>
public class WateringCan : Tool
{
    // Kapasitas diisi langsung saat deklarasi (property initializer) dari GameConfig.
    public int Capacity { get; } = GameConfig.WateringCanCapacity;
    // State tambahan milik penyiram saja (tidak ada di Tool): sisa air. private set = hanya class ini.
    public int WaterLeft { get; private set; }

    public WateringCan() : base("watering_can", "Penyiram", "Menyiram tanaman. Isi ulang di sungai, kolam, atau sumur.", GameConfig.CanDurability)
    {
        WaterLeft = Capacity;
    }

    public override int EnergyCost => 2;

    /// <summary>Isi ulang = cipratan; siram = tetesan air.</summary>
    // Ternary satu baris: hasil tergantung mode yang sedang aktif.
    protected override EffectKind GetUseEffect(ActionContext context) =>
        IsFacingWater(context) ? EffectKind.Splash : EffectKind.Water;

    /// <summary>Bar biru di toolbar = sisa air.</summary>
    // Menimpa MeterRatio milik Tool (yang isinya bar daya tahan): inilah polymorphism —
    // panggilan `item.MeterRatio` di UI otomatis menampilkan bar AIR untuk penyiram.
    public override float? MeterRatio => (float)WaterLeft / Capacity;

    /// <summary>Mengisi ulang air tidak memakan daya tahan; hanya menyiram yang memakai.</summary>
    // "Lubang" virtual ShouldSpendDurability dari Tool.Use() — diisi aturan khas penyiram.
    protected override bool ShouldSpendDurability(ActionContext context) => !IsFacingWater(context);

    /// <summary>Mengisi air di kolam tidak memakai energi.</summary>
    // Menimpa GetEnergyCost: template Tool.Use() tetap memanggil method yang sama,
    // tapi biayanya sekarang dinamis (0 saat isi ulang). Itu tujuan pattern-nya.
    protected override int GetEnergyCost(ActionContext context)
    {
        if (IsFacingWater(context))
            return 0;
        return EnergyCost;
    }

    // "Lubang" ApplyEffect dari Tool.Use(): semua urutan cek sudah diurus induk, di sini
    // dua cabang perilaku: mode isi ulang vs mode menyiram.
    protected override ActionResult ApplyEffect(ActionContext context)
    {
        // Menghadap air: isi ulang
        if (IsFacingWater(context))
        {
            if (WaterLeft == Capacity)
                return ActionResult.Fail("Penyiram sudah penuh.");

            WaterLeft = Capacity;
            return ActionResult.Ok("Penyiram terisi penuh.");
        }

        // Menghadap tanah: siram
        // `is not HoeDirt dirt` = pattern matching terbalik: kalau objeknya BUKAN bedeng, gagal;
        // kalau iya, variabel `dirt` siap dipakai di bawah tanpa cast manual.
        if (context.Location.GetObjectAt(context.TargetTile) is not HoeDirt dirt)
            return ActionResult.Fail("Tidak ada yang perlu disiram di sini.");

        if (WaterLeft <= 0)
            return ActionResult.Fail("Penyiram kosong. Isi ulang di kolam.");

        if (!dirt.Water())
            return ActionResult.Fail("Tanah ini sudah disiram hari ini.");

        WaterLeft--;
        return ActionResult.Ok();
    }

    /// <summary>MVP 5: isi penuh (sumur). False kalau sudah penuh.</summary>
    public bool Refill()
    {
        if (WaterLeft == Capacity)
            return false;
        WaterLeft = Capacity;
        return true;
    }

    /// <summary>MVP 5: dari file simpanan.</summary>
    public void RestoreWater(int amount) => WaterLeft = Math.Clamp(amount, 0, Capacity);

    /// <summary>Air di depan: tile air, atau sumur / air mancur (MVP 5).</summary>
    // Cek dua sumber air: objek yang mengimplementasikan IWaterSource (sumur — interface,
    // lihat Interfaces/IWaterSource.cs) ATAU tile bertipe Water di peta.
    private bool IsFacingWater(ActionContext context)
    {
        if (context.Location.GetObjectAt(context.TargetTile) is IWaterSource)
            return true;
        Tile? tile = context.Location.Map.GetTile(context.TargetTile.X, context.TargetTile.Y);
        return tile != null && tile.Type == TileType.Water;
    }
}
