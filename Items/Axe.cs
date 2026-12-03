// =====================================================================
// SUMMARY — Axe.cs
// Jenis: class, turunan BreakingTool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kapak — satu-satunya alat yang bisa menebang pohon & ranting (hasil: kayu).
// Ketergantungan: mewarisi BreakingTool (Items/BreakingTool.cs) yang mewarisi Tool -> Item;
//   memakai GameConfig (durability) dan ToolKind. Dipakai Data/ItemRegistry.cs & toko Bu Sari.
// Materi PBO: inheritance, override member abstract, constructor chaining `: base(...)`.
// =====================================================================
namespace FarmGame.Items;

/// <summary>Kapak: menebang pohon dan membersihkan ranting. Hasilnya kayu.</summary>
public class Axe : BreakingTool
{
    // Constructor tanpa parameter: semua data pasti, cukup diteruskan ke `base(...)` —
    // id "axe", nama, deskripsi, dan daya tahan dari GameConfig (angka rata di satu tempat).
    public Axe() : base("axe", "Kapak", "Menebang pohon dan ranting.", GameConfig.AxeDurability)
    {
    }

    // Mengisi dua "kewajiban" abstract dari induk (Tool.Kind & Tool.EnergyCost):
    // karena sudah diisi, Axe bisa di-new() dan dipakai. Urutan Use() dijamin Tool.Use().
    public override ToolKind Kind => ToolKind.Axe;
    public override int EnergyCost => 3;

    protected override EffectKind GetUseEffect(ActionContext context) => EffectKind.WoodChips;
}
