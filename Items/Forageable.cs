// =====================================================================
// SUMMARY — Forageable.cs
// Jenis: class, turunan Food (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: barang liar yang dipungut dari padang (MVP 5): jamur, beri hutan, bunga
//   liar. Anak Food → bisa dimakan; harga > 0 → bisa dijual; juga jadi hadiah warga.
// Ketergantungan: mewarisi Food (Items/Food.cs) -> Item (Items/Item.cs). Dipakai Data/ItemRegistry.cs.
// Materi PBO: inheritance, override property, field readonly privat (`private readonly`).
// =====================================================================
namespace FarmGame.Items;

/// <summary>
/// Barang liar yang dipungut dari padang (MVP 5): jamur, beri hutan, bunga liar.
/// Bisa dimakan (energi kecil), dijual, atau dijadikan hadiah untuk warga.
/// </summary>
public class Forageable : Food
{
    // `private readonly` = hanya bisa diisi di constructor, tidak berubah lagi (seperti get-only,
    // tapi tersembunyi dari luar). Konvensi nama field privat: awalan underscore `_`.
    private readonly int _energy;

    public Forageable(string id, string name, string description, int basePrice, int energy)
        : base(id, name, description, basePrice)
    {
        _energy = energy;
    }

    public override ItemCategory Category => ItemCategory.Forage;
    // Energi dipulihkan tidak dari JSON, tapi dari argumen constructor.
    public override int EnergyRestore => _energy;
}
