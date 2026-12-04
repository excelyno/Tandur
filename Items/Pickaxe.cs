// =====================================================================
// SUMMARY — Pickaxe.cs
// Jenis: class, turunan BreakingTool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: beliung — memecah batu/kerikil (via BreakingTool) DAN punya efek tambahan:
//   meratakan tanah dicangkul yang kosong (membatalkan cangkulan).
// Ketergantungan: mewarisi BreakingTool (Items/BreakingTool.cs); memakai HoeDirt (World/Objects).
//   Dipakai Data/ItemRegistry.cs.
// Materi PBO: inheritance, override virtual + base (memperluas perilaku induk, bukan mengganti).
// =====================================================================
namespace FarmGame.Items;

/// <summary>Beliung: memecah batu dan kerikil. Juga bisa meratakan tanah dicangkul yang kosong.</summary>
public class Pickaxe : BreakingTool
{
    public Pickaxe() : base("pickaxe", "Beliung", "Memecah batu. Meratakan tanah yang dicangkul.", GameConfig.PickaxeDurability)
    {
    }

    public override ToolKind Kind => ToolKind.Pickaxe;
    public override int EnergyCost => 3;

    protected override EffectKind GetUseEffect(ActionContext context) => EffectKind.StoneChips;

    /// <summary>Tidak ada batu? Ratakan tanah dicangkul yang tidak ada tanamannya.</summary>
    // Contoh polymorphism `override + base`: coba perilaku khusus dulu (hilangkan HoeDirt kosong);
    // kalau tidak cocok juga, teruskan ke versi induk (base) yang memberi pesan gagal.
    protected override ActionResult ApplyToOther(ActionContext context)
    {
        if (context.Location.GetObjectAt(context.TargetTile) is HoeDirt dirt && !dirt.HasCrop)
        {
            context.Location.Remove(dirt);
            return ActionResult.Ok();
        }
        return base.ApplyToOther(context);
    }
}
