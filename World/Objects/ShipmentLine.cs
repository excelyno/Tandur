// =====================================================================
// SUMMARY — ShipmentLine.cs
// Jenis: class ShipmentLine (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: SATU baris laporan penjualan malam hari, misalnya "Parsnip x1 = 35 g".
//   Objek data polos (bukan GameObject): dibuat saat kotak kirim dijual, dikirim ke DaySummary,
//   lalu digambar HUD sebagai daftar penjualan.
// Ketergantungan: memakai string/int; dibuat oleh ShippingBin.ProcessShipment &
//   Core/Game.ProcessAllShipments (GroupBy), dipakai Systems/DaySummary.cs dan UI/Hud.cs.
// Materi PBO: class/object sederhana, immutability via getter-only property, constructor
//   initialization, data transfer object (DTO). Teori interface: Interfaces/ActionContext.cs.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation)
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>Satu baris laporan penjualan, contoh: "Parsnip x1 = 35 g".</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] class kecil dengan tiga field dan satu constructor — contoh paling dasar object.
// [MATERI 5 — Enkapsulasi (Encapsulation)] `{ get; }` tanpa setter: setelah dibuat, angka laporan tidak bisa diubah, sehingga ringkasan malam tidak berubah saat dibaca HUD.
public class ShipmentLine
{
    public string ItemName { get; }
    public int Quantity { get; }
    public int Total { get; }

    // Semua nilai diisi tepat sekali di constructor; ini pola DTO (data transfer object):
    // dipakai hanya untuk memindahkan data, tanpa logika atau efek samping.
    public ShipmentLine(string itemName, int quantity, int total)
    {
        ItemName = itemName;
        Quantity = quantity;
        Total = total;
    }
}
