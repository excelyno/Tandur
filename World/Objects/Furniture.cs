// =====================================================================
// SUMMARY — Furniture.cs
// Jenis: class Furniture : WorldObject; class Bed : Furniture, IInteractable;
//   class Fireplace : Furniture, ILightSource (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: perabot rumah (meja, pot, karpet, jendela, keset) yang bedanya hanya
//   data gambar/ukuran/solid/datar. Bed bisa dipakai tidur; Fireplace memancarkan cahaya
//   berkedip seperti api.
// Ketergantungan: mewarisi WorldObject; mengimplementasikan IInteractable & ILightSource;
//   memakai ActionContext, IGameServices.RequestSleep, Light; dipakai
//   World/Locations/FarmHouse.cs.
// Materi PBO: inheritance, constructor chaining, encapsulation readonly field,
//   virtual/override, interface, computed property, iterator.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Perabot rumah (MVP 3): meja, tanaman pot, karpet, jendela, keset.
/// Satu kelas untuk semua perabot biasa; bedanya hanya gambar, ukuran, tinggi gambar, solid, dan datar.
/// Perabot yang bisa DIPAKAI (kasur) dibuat turunan sendiri.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Furniture : WorldObject — satu kelas data untuk banyak perabot; Bed dan Fireplace menambah perilaku lewat turunan.
public class Furniture : WorldObject
{
    // Semua konfigurasi readonly: bentuk perabot ditentukan sekali di constructor dan tidak
    // berubah saat bermain. Ini menjaga objek tetap konsisten (encapsulation).
    private readonly string _spriteKey;
    private readonly Size _sizeInTiles;
    private readonly int _extraHeight;   // gambar menjulang ke atas berapa piksel
    private readonly bool _isSolid;
    private readonly bool _isFlat;       // datar di lantai (karpet, keset) = selalu digambar di bawah

    public Furniture(Point tile, string spriteKey, Size sizeInTiles, int extraHeight = 0, bool isSolid = true, bool isFlat = false)
        : base(tile)
    {
        _spriteKey = spriteKey;
        _sizeInTiles = sizeInTiles;
        _extraHeight = extraHeight;
        _isSolid = isSolid;
        _isFlat = isFlat;
    }

    // Override tiga member abstract/virtual WorldObject: ukuran, gambar, dan solid tidak lagi
    // hard-code per kelas, tetapi dibaca dari data yang diberikan saat pembuatan.
    public override Size SizeInTiles => _sizeInTiles;
    public override string SpriteKey => _spriteKey;
    public override bool IsSolid => _isSolid;

    // Gambar boleh lebih tinggi dari hitbox (mis. pot/meja): _extraHeight menambah bagian atas.
    public override RectangleF SpriteBounds =>
        new(Position.X, Position.Y - _extraHeight, HitboxSize.Width, HitboxSize.Height + _extraHeight);

    // Karpet/keset datar selalu digambar paling bawah (int.MinValue + Tile.Y), sama seperti HoeDirt,
    // supaya tidak menutupi kaki pemain yang berdiri di atasnya.
    public override int DrawOrder => _isFlat ? int.MinValue + Tile.Y : base.DrawOrder;
}

/// <summary>Kasur. Diperiksa (X) = tidur, hari berakhir. (MVP 3: tidur pindah dari pintu ke kasur.)</summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Bed : Furniture + IInteractable — perabot biasa tidak bisa dipakai; kasur "memasang" kontrak interaksi.
public class Bed : Furniture, IInteractable
{
    public Bed(Point tile) : base(tile, "bed", new Size(1, 2))
    {
    }

    public bool CanInteract(Player player) => true;

    public string InteractLabel(Player player) => "Tidur";

    // [MATERI 11 — Model, View, Controller] Bed hanya meminta `RequestSleep()`; Controller (Game/DayEndState) yang mengurus seluruh akhir hari.
    public ActionResult Interact(ActionContext context)
    {
        context.Services.RequestSleep();
        return ActionResult.None();
    }
}

/// <summary>Perapian di dinding: apinya berkedip (2 gambar bergantian).</summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Fireplace : Furniture + ILightSource — kemampuan menyala dipasang lewat interface, sama seperti LampPost/Building.
public class Fireplace : Furniture, ILightSource
{
    public Fireplace(Point tile) : base(tile, "fireplace", new Size(2, 1), extraHeight: 16)
    {
    }

    public override string SpriteKey => "fireplace_" + (Environment.TickCount64 / 250 % 2);

    /// <summary>MVP 4: api menerangi ruangan, jari-jarinya bergoyang seperti api sungguhan.</summary>
    public IEnumerable<Light> GetLights()
    {
        float t = Environment.TickCount64 / 1000f;
        float flicker = MathF.Sin(t * 9f) * 3f + MathF.Sin(t * 23f) * 2f;
        yield return new Light(new Vector2(Position.X + 16, Position.Y + 6), 78 + flicker, Color.FromArgb(255, 170, 80), 1f);
    }
}
