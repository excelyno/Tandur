// =====================================================================
// SUMMARY — IUsable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak item yang bisa dipakai ke tile di depan pemain (tombol C / klik).
//   Dari semua jenis item, yang mengambil kontrak ini hanya alat (Tool) dan bibit (Seed).
// Ketergantungan: memakai ActionResult, ActionContext; diimplementasikan oleh Tool
//   (Items/Tool.cs, abstract — mewariskan ke Hoe, Axe, WateringCan, Pickaxe, FishingRod)
//   dan Seed (Items/Seed.cs); dipakai Entities/Player.cs (`SelectedItem is IUsable usable`).
// Materi PBO: interface & kontrak — lihat Interfaces/ActionContext.cs.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak: item yang bisa "dipakai" ke tile di depan pemain (tombol C / klik kiri). Contoh: alat, bibit.</summary>
public interface IUsable
{
    // Memisahkan dua perilaku "pakai": bibit habis 1 per tanam (true), alat tidak (false).
    // Player.cs memakai nilai ini untuk memutuskan apakah jumlah item di tas dikurangi.
    /// <summary>True kalau item berkurang 1 setiap berhasil dipakai (bibit). Alat = false.</summary>
    // Flag yang dibaca pemanggil: bibit habis dipakai (true), alat tidak (false) —
    // alat dipakai berulang kali, bibit ditanam sekali lalu hilang dari tas.
    bool ConsumesOnUse { get; }

    // Semua informasi aksi dibawa ActionContext (lihat file itu); hasilnya ActionResult
    // (lihat file itu). Pemisahan tanggung jawab: alat/bibit tidak tahu tombol apa yang memicunya.
    ActionResult Use(ActionContext context);
}
