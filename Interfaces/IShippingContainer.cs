// =====================================================================
// SUMMARY — IShippingContainer.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak "kotak kiriman" — benda yang menerima barang untuk dijual saat
//   pemain tidur. Terima kasih pada interface ini, kotak kirim BARU di lokasi mana pun otomatis
//   diproses Game.EndDay tanpa mengubah kode Game (teori interface lengkap: lihat
//   Interfaces/ActionContext.cs).
// Ketergantungan: memakai ItemContainer (Items/ItemContainer.cs), Wallet, ShipmentLine;
//   DIIMPLEMENTASIKAN oleh ShippingBin (World/Objects/ShippingBin.cs: `class ShippingBin :
//   WorldObject, IInteractable, IShippingContainer` — dua interface sekaligus); DIPANGGIL oleh
//   Core/Game.cs EndDay (`location.Objects.OfType<IShippingContainer>()`).
// Materi PBO: interface & kontrak, polymorphism via interface (OfType<...>), interface
//   segregation (jual vs diperiksa = dua kontrak berbeda).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>
/// Kontrak benda yang bisa menerima barang untuk dijual saat tidur.
/// Game.EndDay memproses SEMUA container di semua lokasi, jadi kotak baru di lokasi lain
/// otomatis ikut terjual tanpa mengubah kode Game.
/// </summary>
public interface IShippingContainer
{
    /// <summary>Isi kotak (dipakai untuk simpan/muat dan laporan).</summary>
    // Isi kotak bertipe ItemContainer (Items/ItemContainer.cs) — tipe yang sama dengan tas pemain,
    // sehingga logika simpan/muat dan pindah barang bisa dipakai bersama.
    ItemContainer Contents { get; }

    /// <summary>Jual semua isi, bayar ke dompet, lalu kosongkan. Hasilnya untuk ringkasan malam.</summary>
    List<ShipmentLine> ProcessShipment(Wallet wallet);
}
