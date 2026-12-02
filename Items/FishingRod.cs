namespace FarmGame.Items;

/// <summary>
/// Pancing: tahan C / klik kiri untuk mengisi tenaga lempar, lepas untuk melempar kail.
/// Semua urutan memancing diurus FishingState, jadi hasil di sini "tertunda" (Defer):
/// energi baru dibayar saat kail masuk air, daya tahan saat ikan tertangkap.
/// </summary>
public class FishingRod : Tool
{
    public FishingRod() : base("fishing_rod", "Pancing", "Tahan C untuk mengisi tenaga, lepas untuk melempar kail ke air.", GameConfig.RodDurability)
    {
    }

    public override int EnergyCost => 4;

    protected override ActionResult ApplyEffect(ActionContext context)
    {
        context.Services.StartFishing();
        return ActionResult.Defer();
    }
}
