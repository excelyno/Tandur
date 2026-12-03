// =====================================================================
// SUMMARY — IInteractable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda yang bisa "diperiksa" tombol X. Satu pintu interaksi
//   untuk SEMUA benda: Game mencari target di tile depan (`GetInteractableAt`), gelembung
//   petunjuk menampilkan labelnya, Player memanggil Interact (teori interface lengkap: lihat
//   Interfaces/ActionContext.cs).
// Ketergantungan: memakai Player, ActionContext, ActionResult; DIIMPLEMENTASIKAN oleh Npc,
//   Door (→ FarmhouseDoor), Bed, ShippingBin, ShopCounter, Sign, Mailbox, Well, Fountain,
//   Bench, Forage (World/Objects/*), HoeDirt; DIPANGGIL oleh Game.cs (cari target + cursor),
//   UI/InteractionPrompt.cs (label gelembung), Player.Interact.
// Materi PBO: interface & kontrak, polymorphism via interface, default interface member.
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>
/// Kontrak untuk benda yang bisa diperiksa dengan tombol X (pintu, papan, warga, tanaman siap panen, ...).
/// </summary>
public interface IInteractable
{
    // "Gerbang" boolean: boleh atau tidak, TANPA efek samping — dipakai UI/cursor untuk
    // memutuskan tombol aktif atau tidak. Dipisah dari Interact supaya mengecek murah
    // tidak pernah memicu aksi.
    bool CanInteract(Player player);

    // Eksekusi aksinya; hasilnya berupa "struk" (lihat Interfaces/ActionResult.cs).
    ActionResult Interact(ActionContext context);

    /// <summary>
    /// MVP 5: kata singkat di gelembung petunjuk "[X] Bicara". Default "Periksa".
    /// Ini default interface member: kelas yang tidak menulisnya otomatis memakai "Periksa".
    /// </summary>
    // Default interface member (fitur C# 8+): interface biasanya hanya berisi tanda tangan, TAPI
    // boleh memberi isi default seperti ini. Npc meng-override dengan labelnya sendiri
    // (Entities/Npc.cs); kelas lain yang diam otomatis mendapat "Periksa" — mengurangi pengulangan.
    string InteractLabel(Player player) => "Periksa";
}
