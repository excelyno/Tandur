// =====================================================================
// SUMMARY — ShopCounter.cs
// Jenis: class ShopCounter : WorldObject, IInteractable (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: meja toko. Tombol X mengecek jam buka dan quest penjual, lalu MEMINTA
//   IGameServices.OpenShop(); meja tidak tahu cara kerja menu/transaksi. Owner (NPC penjual)
//   boleh null — toko tetap bisa dipakai tanpa warga di belakangnya.
// Ketergantungan: mewarisi WorldObject; mengimplementasikan IInteractable (teori interface:
//   Interfaces/ActionContext.cs); memakai Shop, Npc, ActionContext, IGameServices, TimeOfDay;
//   dipakai World/Locations/Town.cs; menu di Core/States/ShopState.cs & UI/ShopMenu.cs.
// Materi PBO: inheritance, interface, association/komposisi (has-a Shop, Npc), delegasi,
//   encapsulation, nullable reference, null-conditional (`?.`).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Meja toko. Diperiksa (X) saat jam buka = menu toko terbuka.
/// Meja tidak tahu cara kerja menu: ia hanya minta lewat IGameServices.OpenShop().
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] ShopCounter : WorldObject + IInteractable — peran "bisa diperiksa X" adalah kontrak, bukan warisan dari GameObject.
public class ShopCounter : WorldObject, IInteractable
{
    private readonly int _widthTiles;

    // [MATERI 6 — Association, Composition, dan Aggregation] Meja memiliki Shop dan mengenal Npc — dua objek lain yang dipakai saat ada interaksi.
    public Shop Shop { get; }

    /// <summary>MVP 4: penjual di balik meja. Quest-nya diurus lewat meja (penjual tidak bisa didekati langsung).</summary>
    // `Npc?` = nullable: toko boleh tidak punya penjual. `?.` di method Interact nanti menjaga
    // agar memanggil quest/bicara tidak melempar null reference.
    public Npc? Owner { get; }

    public ShopCounter(Point tile, int widthTiles, Shop shop, Npc? owner = null) : base(tile)
    {
        _widthTiles = widthTiles;
        Shop = shop;
        Owner = owner;
    }

    public override Size SizeInTiles => new(_widthTiles, 1);
    public override string SpriteKey => "counter";

    /// <summary>Gambar 8 piksel lebih tinggi dari hitbox (barang di atas meja).</summary>
    public override RectangleF SpriteBounds => new(Position.X, Position.Y - 8, HitboxSize.Width, 24);

    public bool CanInteract(Player player) => true;

    public string InteractLabel(Player player) => "Belanja";

    // [MATERI 11 — Model, View, Controller] Meja adalah Model/entry-point; Controller (Game/ShopState) dan View (ShopMenu) dipanggil lewat IGameServices, bukan dibuat di sini.
    public ActionResult Interact(ActionContext context)
    {
        // MVP 4: penjual punya quest? Itu dulu.
        // `?.` membuat method hanya dipanggil kalau Owner ada, kalau null hasilnya null.
        ActionResult? questResult = Owner?.TryQuestOrGift(context, allowGift: false);
        if (questResult != null)
            return questResult;

        // Aturan buka/toko ada di objek Shop; meja hanya meneruskan hasilnya ke NPC atau pesan.
        if (!Shop.IsOpen(context.Services.TimeOfDay))
        {
            string closed = $"Maaf, tokonya tutup. Buka jam {Shop.HoursText}, ya!";
            return Owner != null ? Owner.Talk(context, closed) : ActionResult.Fail(closed);
        }

        context.Services.OpenShop(Shop);
        return ActionResult.None();   // menu langsung tampil, tidak perlu pesan
    }
}
