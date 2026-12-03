// =====================================================================
// SUMMARY — FishingRod.cs
// Jenis: class, turunan Tool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: pancing — alat paling "tipis": Use() hanya memulai minigame memancing.
//   Semua urutan sesungguhnya (bayar energi, daya tahan, ikan) diurus FishingState (Core/States).
// Ketergantungan: mewarisi Tool (Items/Tool.cs); memakai IGameServices.StartFishing() dan
//   ActionResult.Defer() (Interfaces/). Dipakai Data/ItemRegistry.cs & Core/States/FishingState.cs.
// Materi PBO: inheritance, override abstract method, kerja sama dengan state pattern via Defer.
// =====================================================================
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
        // Defer() = "aksi ditunda": Tool.Use() melihat result.Deferred lalu TIDAK mengambil energi
        // dan TIDAK memakai daya tahan sekarang — FishingState yang membayarnya di waktu yang tepat.
        return ActionResult.Defer();
    }
}
