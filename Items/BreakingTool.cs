// =====================================================================
// SUMMARY — BreakingTool.cs
// Jenis: abstract class, anak dari Tool (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: induk alat PEMUKUL (kapak, beliung). Menulis sekali logika "cari benda
//   IBreakable di tile depan yang cocok dengan alat ini, lalu pukul".
// Ketergantungan: mewarisi Tool (Items/Tool.cs); memakai IBreakable (Interfaces/IBreakable.cs)
//   dan ToolKind (Items/ToolKind.cs). Diwarisi oleh Axe.cs dan Pickaxe.cs.
// Materi PBO: inheritance bertingkat, abstract member (Kind), pattern matching `is ... target`,
//   virtual + base (ApplyToOther), polymorphism via interface.
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Induk alat pemukul (kapak, beliung). Cara kerjanya sama:
/// cari IBreakable di tile depan yang butuh alat ini, lalu pukul.
/// Kalau tidak ada, turunan boleh punya efek lain lewat ApplyToOther().
/// </summary>
public abstract class BreakingTool : Tool
{
    protected BreakingTool(string id, string name, string description, int maxDurability)
        : base(id, name, description, maxDurability)
    {
    }

    /// <summary>Jenis alat ini. WAJIB diisi turunan.</summary>
    // Abstract lagi (member abstract Tool dipaksa turun di setiap generasi): Axe => Axe, Pickaxe => Pickaxe.
    public abstract ToolKind Kind { get; }

    // Ini "lubang" ApplyEffect() dari template method Tool.Use() yang diisi class ini sekali
    // untuk SEMUA alat pemukul — Axe/Pickaxe tidak perlu menulis logika memukul lagi.
    protected override ActionResult ApplyEffect(ActionContext context)
    {
        // Pattern matching `is IBreakable target`: cek objek tile sekaligus "cast" + buat variabel.
        // Dua syarat: bendanya bisa dipukul DAN butuh jenis alat yang tepat (kapak tidak bisa pukul batu).
        if (context.Location.GetObjectAt(context.TargetTile) is IBreakable target && target.RequiredTool == Kind)
            // POLYMORPHISM via interface: TakeHit() di bawah dipanggil satu baris, tapi isinya
            // berbeda untuk pohon, batu, ranting, kerikil (masing-masing di World/Objects).
            return target.TakeHit(context);   // polimorfisme: pohon, batu, ranting, kerikil

        return ApplyToOther(context);
    }

    /// <summary>Efek kalau tidak ada yang bisa dipukul. Default: gagal dengan pesan.</summary>
    // Virtual: turunan boleh menimpa (Pickaxe meratakan tanah dicangkul) atau memanggil
    // `base.ApplyToOther(context)` untuk pakai perilaku default ini.
    protected virtual ActionResult ApplyToOther(ActionContext context)
    {
        return ActionResult.Fail($"Tidak ada yang bisa dipukul dengan {Name.ToLower()}.");
    }
}
