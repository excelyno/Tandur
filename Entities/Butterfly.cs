// =====================================================================
// SUMMARY — Butterfly.cs
// Jenis: class, turunan LANGSUNG GameObject
// Peran dalam proyek: kupu-kupu hiasan yang terbang acak di dalam satu area. Contoh paling
//   sederhana turunan GameObject — sering dipakai untuk melihat polymorphism Update(): GameLocation
//   memanggil Update() yang sama untuk pemain dan kupu-kupu, perilakunya beda total.
// Ketergantungan: mewarisi GameObject; memakai IAssetProvider; dipasang di dunia oleh GameLocation.
// Materi PBO: inheritance, override virtual (Update/Draw/DrawOrder), polymorphism Update.
// =====================================================================
namespace FarmGame.Entities;

/// <summary>
/// Kupu-kupu hiasan: terbang acak di dalam sebuah area. Contoh POLIMORFISME Update():
/// GameLocation memanggil Update() yang sama untuk pemain dan kupu-kupu, perilakunya beda.
/// </summary>
public class Butterfly : GameObject
{
    // satu Random untuk semua kupu-kupu (static)
    private static readonly Random Rng = new();

    private readonly RectangleF _area;   // batas terbang
    private readonly int _color;         // 0 = oranye, 1 = putih-biru
    private Vector2 _velocity;
    private float _turnTimer;            // kapan ganti arah
    private float _flapTimer;            // untuk kepak sayap

    public Butterfly(Vector2 start, RectangleF area, int color)
    {
        PlaceAt(start);
        _area = area;
        _color = color;
    }

    // override abstract milik GameObject (konsep: lihat Entities/GameObject.cs) — wajib diisi.
    public override SizeF HitboxSize => new(7, 6);

    /// <summary>Terbang = selalu digambar paling atas.</summary>
    // override DrawOrder: int.MaxValue = angka urutan terbesar, jadi selalu digambar paling akhir.
    public override int DrawOrder => int.MaxValue;

    // override Update (polymorphism): tiga langkah tiap frame —
    // (1) habis waktu → kecepatan baru acak (arah sudut acak: cos/sin mengubah sudut → arah x,y),
    // (2) kalau keluar area → belok ke tengah area,
    // (3) maju mengikuti kecepatan + goyangan naik-turun sin (ilusi kepakan sayap).
    public override void Update(float deltaSeconds)
    {
        _flapTimer += deltaSeconds;
        _turnTimer -= deltaSeconds;

        // Sesekali ganti arah secara acak
        if (_turnTimer <= 0)
        {
            float angle = (float)(Rng.NextDouble() * Math.PI * 2);
            float speed = 10f + (float)Rng.NextDouble() * 14f;
            _velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
            _turnTimer = 0.6f + (float)Rng.NextDouble() * 1.4f;
        }

        // Keluar area? Belok kembali ke tengah area
        if (!_area.Contains(Position.X, Position.Y))
        {
            Vector2 center = new(_area.X + _area.Width / 2, _area.Y + _area.Height / 2);
            _velocity = Vector2.Normalize(center - Position) * 16f;
        }

        // Naik-turun kecil seperti mengepak
        Vector2 flutter = new(0, MathF.Sin(_flapTimer * 9f) * 6f);
        Position += (_velocity + flutter) * deltaSeconds;
    }

    public override void Draw(Graphics g, IAssetProvider assets)
    {
        // (int)(_flapTimer * 10) % 2 = berganti 0↔1 sepuluh kali per detik → sayap buka/tutup.
        int frame = (int)(_flapTimer * 10) % 2;   // sayap buka / tutup
        assets.DrawSprite(g, $"butterfly_{_color}_{frame}", Bounds);
    }
}
