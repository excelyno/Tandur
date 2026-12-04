// =====================================================================
// SUMMARY — Sign.cs
// Jenis: class Sign : WorldObject, IInteractable (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: papan petunjuk di kebun/kota. Tombol X menampilkan teksnya di kotak dialog;
//   tidak ada logika transaksi maupun perubahan dunia.
// Ketergantungan: mewarisi WorldObject (World/Objects/WorldObject.cs); mengimplementasikan
//   IInteractable (teori interface: Interfaces/ActionContext.cs); memakai ActionContext,
//   IGameServices.ShowDialogue; dipakai World/Locations/Farm.cs & Town.cs.
// Materi PBO: inheritance, interface, encapsulation (get-only property), constructor chaining.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>Papan petunjuk. Diperiksa (X) = tulisannya muncul. MVP 5: di kotak dialog, bukan pesan kecil.</summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Sign : WorldObject + IInteractable — golongan "benda statis" dan "bisa diperiksa" berasal dari dua tempat berbeda.
public class Sign : WorldObject, IInteractable
{
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Teks get-only: isi papan tidak berubah setelah dibuat, jadi aman dibaca ulang kapan saja.
    public string Text { get; }

    public Sign(Point tile, string text) : base(tile)
    {
        Text = text;
    }

    public override string SpriteKey => "sign";

    /// <summary>Papan lebih tinggi dari 1 tile (tiangnya menjulang 8 piksel).</summary>
    public override RectangleF SpriteBounds => new(Position.X, Position.Y - 8, 16, 24);
    public override RectangleF CollisionBox => new(Position.X + 3, Position.Y + 8, 10, 7);

    public bool CanInteract(Player player) => true;
    public string InteractLabel(Player player) => "Baca";

    // [MATERI 4 — Polymorphism] Override kontrak IInteractable: tindakannya cuma meminta layanan dialog; pemanggil tidak perlu tahu itu papan.
    public ActionResult Interact(ActionContext context)
    {
        context.Services.ShowDialogue("Papan", new[] { Text });
        return ActionResult.None();
    }
}
