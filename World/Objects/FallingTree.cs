// =====================================================================
// SUMMARY — FallingTree.cs
// Jenis: class FallingTree : GameObject (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: efek visual sekali pakai saat pohon ditebang — gambar pohon berputar di
//   pangkal batang, makin cepat seperti jatuh sungguhan, lalu hilang dengan semburan daun dan
//   getaran layar. Bukan benda solid dan tidak menempati tile.
// Ketergantungan: mewarisi GameObject (Entities/GameObject.cs); memakai IAssetProvider,
//   IGameServices lewat Location, EffectKind; dibuat oleh Tree.OnBroken
//   (World/Objects/BreakableScenery.cs); digambar Renderer dari GameLocation.Objects.
// Materi PBO: inheritance, override abstract member, encapsulation, animasi berbasis waktu,
//   GDI+ transform (translate/rotate/restore), easing kuadrat.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Efek pohon tumbang (MVP 5): gambar pohon berputar 90 derajat di pangkal batangnya, makin lama makin cepat
/// (seperti jatuh sungguhan), lalu hilang dengan semburan daun dan getaran layar. Bukan benda solid.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] FallingTree : GameObject — ikut sistem Update/Draw dunia, tetapi tidak mewarisi WorldObject karena tidak menempati tile.
public class FallingTree : GameObject
{
    private const float FallSeconds = 0.75f;

    // Data animasi tidak berubah setelah dibuat (readonly); hanya _time yang bertambah tiap frame.
    private readonly string _spriteKey;
    private readonly RectangleF _sprite;
    private readonly Vector2 _pivot;       // pangkal batang
    private readonly float _direction;     // +1 = jatuh ke kanan, -1 = ke kiri
    private float _time;

    public FallingTree(string spriteKey, RectangleF sprite, Vector2 pivot, bool fallRight)
    {
        _spriteKey = spriteKey;
        _sprite = sprite;
        _pivot = pivot;
        _direction = fallRight ? 1 : -1;
        PlaceAt(new Vector2(pivot.X - 8, pivot.Y - 8));
    }

    public override SizeF HitboxSize => new(16, 8);
    public override RectangleF SpriteBounds => RectangleF.Inflate(_sprite, 48, 16);
    public override int DrawOrder => (int)_pivot.Y + 1;

    // Ditunda sedikit: Windows hanya memutar 1 suara sekaligus, jadi suara tebasan terakhir sempat terdengar dulu.
    // Puncak "brak" di klip ada di detik ~0,7, pas dengan pohon menyentuh tanah.
    private const float FallSoundDelaySeconds = 0.12f;
    private bool _soundPlayed;

    // [MATERI 4 — Polymorphism] Override Update: GameObject hanya menyediakan default kosong; FallingTree mengisi animasi dan menghapus dirinya saat selesai.
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        if (!_soundPlayed && _time >= FallSoundDelaySeconds)
        {
            _soundPlayed = true;
            Location?.Services?.PlaySound("tree_fall");
        }
        if (_time < FallSeconds || Location == null)
            return;

        // Sampai di tanah: daun beterbangan di ujung pohon, layar bergetar, efek selesai
        IGameServices? services = Location.Services;
        float reach = _sprite.Height * 0.7f;
        services?.SpawnEffect(EffectKind.Leaves, new Vector2(_pivot.X + _direction * reach, _pivot.Y - 6));
        services?.SpawnEffect(EffectKind.Leaves, new Vector2(_pivot.X + _direction * reach * 0.5f, _pivot.Y - 4));
        services?.ShakeCamera(2.5f, 0.3f);
        Location.Remove(this);
    }

    // [MATERI 10 — Windform Pt 2.] GDI+ transform: Save() menyimpan state, Translate/Rotate memutar sprite di sekitar pivot, Restore() mengembalikan kanvas seperti semula.
    public override void Draw(Graphics g, IAssetProvider assets)
    {
        // 0..1, dijepit agar tidak melewati 90 derajat.
        float t = Math.Min(1f, _time / FallSeconds);
        float angle = 90f * t * t * _direction;   // t² = mulai pelan, makin cepat

        GraphicsState state = g.Save();
        g.TranslateTransform(_pivot.X, _pivot.Y);
        g.RotateTransform(angle);
        // Gambar digeser relatif terhadap pivot supaya titik putarnya tepat di pangkal batang.
        assets.DrawSprite(g, _spriteKey, new RectangleF(_sprite.X - _pivot.X, _sprite.Y - _pivot.Y, _sprite.Width, _sprite.Height));
        g.Restore(state);
    }
}
