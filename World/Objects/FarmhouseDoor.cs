// =====================================================================
// SUMMARY — FarmhouseDoor.cs
// Jenis: abstract class Door + class FarmhouseDoor : Door (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: pintu rumah setinggi pemain. Door mengurus deteksi pemain di depan dan
//   sprite buka/tutup, lalu mewajibkan turunan menentukan label dan aksi X. FarmhouseDoor
//   mengarahkan pemain masuk ke FarmHouse lewat WarpTo; LockedDoor (file terpisah) memakai
//   kerangka yang sama untuk pintu yang tidak bisa dibuka.
// Ketergantungan: mewarisi WorldObject (World/Objects/WorldObject.cs); mengimplementasikan
//   IInteractable; memakai Player, ActionContext, IGameServices.WarpTo, FarmHouse; dipakai
//   World/Locations/Farm.cs; diturunkan oleh LockedDoor.cs.
// Materi PBO: abstract class, abstract member, virtual property, polymorphism, LINQ
//   (OfType/Any), interface, association ke Player/GameLocation.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Pintu rumah setinggi pemain (MVP 5: gambar 16x28). Pintu terbuka sendiri kalau pemain berdiri di depannya.
/// Turunan menentukan apa yang terjadi saat diperiksa.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Door abstract: kerangka pintu tidak bisa dipakai langsung; FarmhouseDoor/LockedDoor wajib mengisi Interact.
public abstract class Door : WorldObject, IInteractable
{
    private const float OpenDistance = 22f;   // piksel dari bawah pintu ke kaki pemain

    protected Door(Point tile) : base(tile)
    {
    }

    /// <summary>Pintu rumah orang yang terkunci tidak terbuka sendiri.</summary>
    // [MATERI 4 — Polymorphism] Virtual dengan default true; LockedDoor menimpanya menjadi false sehingga sprite tetap tertutup walau pemain dekat.
    protected virtual bool OpensWhenNear => true;

    // LINQ: ambil semua objek bertipe Player dari daftar lokasi, lalu cek jarak titik tengah
    // pemain ke mulut pintu. `Location != null` mencegah akses null sebelum pintu masuk dunia.
    private bool IsPlayerNear =>
        OpensWhenNear && Location != null &&
        Location.Objects.OfType<Player>().Any(p => Vector2.Distance(p.Center, new Vector2(Center.X, Bounds.Bottom + 6)) < OpenDistance);

    public override string SpriteKey => IsPlayerNear ? "door_tall_open" : "door_tall";
    public override RectangleF SpriteBounds => new(Position.X, Position.Y - 12, 16, 28);

    public bool CanInteract(Player player) => true;

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Dua abstract member: induk tidak tahu apakah pintu ini "Masuk", "Ketuk", atau aksi lain; turunan wajib menjawab.
    public abstract string InteractLabel(Player player);

    public abstract ActionResult Interact(ActionContext context);
}

/// <summary>Pintu rumah di kebun. MVP 3: diperiksa (X) = masuk ke dalam rumah (tidur sekarang di kasur).</summary>
// [MATERI 3 — Inheritance dan Class Diagram] FarmhouseDoor : Door — hanya mengisi dua abstract member; deteksi pemain dan sprite tetap diwarisi dari Door.
public class FarmhouseDoor : Door
{
    public FarmhouseDoor(Point tile) : base(tile)
    {
    }

    public override string InteractLabel(Player player) => "Masuk";

    // [MATERI 4 — Polymorphism] Override Interact: saat Door dipanggil lewat IInteractable, versi FarmhouseDoor inilah yang berjalan dan memindahkan pemain ke dalam rumah.
    public override ActionResult Interact(ActionContext context)
    {
        context.Services.WarpTo(FarmHouse.LocationName, FarmHouse.EntranceTile);
        return ActionResult.None();   // tidak perlu pesan, layar langsung gelap
    }
}
