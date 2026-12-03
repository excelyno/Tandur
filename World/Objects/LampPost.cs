// =====================================================================
// SUMMARY — LampPost.cs
// Jenis: class LampPost : WorldObject, ILightSource (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: tiang lampu jalan yang solid; gambar 2 tile tinggi, menyala hangat dengan
//   kedipan kecil. Cahayanya tidak digambar di kelas ini — ia hanya "menyerahkan" daftar Light.
// Ketergantungan: mewarisi WorldObject; mengimplementasikan ILightSource (teori interface:
//   Interfaces/ActionContext.cs); memakai Light, Tile (untuk beda fase kedip), IAssetProvider;
//   dipakai World/Locations/Farm.cs & Town.cs; cahayanya dikumpulkan Core/Game.cs saat malam.
// Materi PBO: inheritance, interface, computed property, iterator, encapsulation.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>Tiang lampu (MVP 4): solid, gambar 2 tile tinggi, menyala lembut dan sedikit berkedip.</summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] LampPost : WorldObject + ILightSource — kode pencahayaan tidak perlu tahu ini lampu jalan; cukup memanggil GetLights().
public class LampPost : WorldObject, ILightSource
{
    public LampPost(Point tile) : base(tile)
    {
    }

    public override string SpriteKey => "lamppost";

    public override RectangleF SpriteBounds => new(Position.X, Position.Y - 16, 16, 32);
    // Override hitbox: yang menabrak hanya tiangnya, bukan seluruh gambar 16x32 (atap lampu
    // boleh dilalui). GameObject menyediakan default Bounds, WorldObject mengecilkan di sini.
    public override RectangleF CollisionBox => new(Position.X + 5, Position.Y + 9, 6, 6);   // MVP 5: hanya tiangnya

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Implementasi ILightSource: `yield return` menghasilkan satu Light tanpa membuat collection.
    public IEnumerable<Light> GetLights()
    {
        // Kedip pelan: jari-jari naik-turun sedikit, beda fase tiap lampu
        float flicker = MathF.Sin(Environment.TickCount64 / 180f + Tile.X * 1.7f) * 2f;
        yield return new Light(new Vector2(Position.X + 8, Position.Y - 10), 62 + flicker, Light.Warm, 0.95f);
    }
}
