// =====================================================================
// SUMMARY — Decoration.cs
// Jenis: class Decoration : Furniture (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: hiasan luar ruangan (peti, tong, orang-orangan sawah, tumpukan kayu)
//   yang bisa punya kotak tabrakan lebih kecil dari tile. Sama seperti Furniture, tetapi
//   collision-nya bisa disetel per objek supaya terasa pas.
// Ketergantungan: mewarisi Furniture (World/Objects/Furniture.cs) → WorldObject → GameObject;
//   memakai RectangleF nullable; dipakai World/Locations/Farm.cs & Town.cs.
// Materi PBO: inheritance, constructor chaining, override computed property, nullable struct,
//   encapsulation readonly field.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation)
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Hiasan luar ruangan (MVP 5): peti, tong, orang-orangan sawah, tumpukan kayu.
/// Sama seperti Furniture, tapi kotak tabrakannya boleh lebih kecil dari tile-nya (supaya terasa pas).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Decoration : Furniture — mewarisi semua perilaku perabot, hanya menambah aturan collision sendiri.
public class Decoration : Furniture
{
    // Nullable struct `RectangleF?`: null berarti "pakai Bounds penuh". Kotak disimpan relatif
    // terhadap tile, bukan koordinat dunia, supaya objek yang sama bisa dipakai di posisi mana pun.
    private readonly RectangleF? _collision;   // relatif ke pojok kiri-atas tile; null = penuh

    public Decoration(Point tile, string spriteKey, Size sizeInTiles, int extraHeight = 0, RectangleF? collision = null)
        : base(tile, spriteKey, sizeInTiles, extraHeight)
    {
        _collision = collision;
    }

    // [MATERI 4 — Polymorphism] `override CollisionBox` mengganti hitbox default Furniture; GameLocation.FindBlocker memanggil properti yang sama untuk semua benda.
    public override RectangleF CollisionBox
    {
        get
        {
            if (_collision == null)
                return Bounds;
            // `.Value` membuka isi nullable struct setelah dicek null; tambahkan Position agar
            // koordinat relatif berubah menjadi koordinat dunia.
            RectangleF c = _collision.Value;
            return new RectangleF(Position.X + c.X, Position.Y + c.Y, c.Width, c.Height);
        }
    }
}
