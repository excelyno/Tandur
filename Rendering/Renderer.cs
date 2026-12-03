// =====================================================================
// SUMMARY — Renderer.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: View yang menggambar SATU frame dunia: latar tile dari ChunkCache, bayangan,
//   objek yang diurutkan menurut Y kaki (DrawOrder), partikel, lalu overlay (kursor, marker NPC,
//   gelembung, teks melayang). Semua gambar memakai piksel logis; skala x3 dan geser kamera lewat
//   transformasi Graphics (lihat UI/GameForm.cs untuk back buffer dan Core/Camera.cs untuk kamera).
// Ketergantungan: memakai IAssetProvider, Camera, ChunkCache, GameLocation, GameObject, ParticleSystem,
//   InteractionPrompt, FloatingPopups, GameConfig; dipakai Core/Game.cs lewat Render/RenderOverlays/UpdateFades.
// Materi PBO: komposisi (provider + kamera + delegasi Func<> jadi field private), enkapsulasi (_sortBuffer),
//   polimorfisme (obj.Draw lewat tipe dasar), MVC (View), GDI+ drawing dengan Graphics.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering (sama seperti file lain di folder ini).

/// <summary>
/// Menggambar satu frame: tile yang terlihat, bayangan, objek (diurutkan berdasarkan Y kaki), lalu partikel.
/// Semua dunia digambar dalam piksel logis; skala x3 dan geser kamera dilakukan lewat transform Graphics.
/// MVP 5: atap & pohon yang menutupi pemain jadi tembus pandang (pelan-pelan, tidak berkedip).
/// </summary>
// [MATERI 11 — Model, View, Controller] Renderer adalah View: Model ada di GameObject/TileMap, Controller di Game/state; Renderer hanya menggambar.
public class Renderer
{
    // `const` = nilai tetap sejak compile; dipakai UpdateFades untuk transisi tembus pandang yang halus.
    private const float FadedOpacity = 0.38f;
    private const float FadeSpeed = 7f;   // per detik

    // Komposisi: Renderer tidak mewarisi provider/kamera, melainkan MEMILIKINYA sebagai field.
    // `readonly` = hanya boleh diisi konstruktor; pola ini sama seperti di Core/Game.cs.
    private readonly IAssetProvider _assets;
    private readonly Camera _camera;
    private readonly Func<GameLocation, ChunkCache> _chunkProvider;

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Konstruktor menerima interface IAssetProvider, bukan SpriteAssets/PlaceholderAssets konkret.
    // `Func<GameLocation, ChunkCache>?` = delegasi: Core/Game.cs menyerahkan method group ChunksFor;
    // `??` memberi pengganti yang melempar error kalau delegasi tidak diberikan (fail fast).
    public Renderer(IAssetProvider assets, Camera camera, Func<GameLocation, ChunkCache>? chunkProvider = null)
    {
        _assets = assets;
        _camera = camera;
        _chunkProvider = chunkProvider ?? (_ => throw new InvalidOperationException("Chunk provider belum diatur."));
    }

    // [MATERI 10 — Windform Pt 2.] `Graphics` datang dari back buffer GameForm.OnPaint (lihat UI/GameForm.cs), bukan dari kontrol Form.
    // Konsep GDI+ utama: Graphics = "kanvas + kumpulan perintah gambar"; apa yang digambar belakangan tampak di depan.
    public void Render(Graphics g, GameLocation location, ParticleSystem particles)
    {
        // hapus frame lama: latar hitam penuh, bukan transparan
        g.Clear(Color.Black);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;   // pixel art tetap tajam
        g.PixelOffsetMode = PixelOffsetMode.Half;                  // cegah garis celah antar tile
        g.SmoothingMode = SmoothingMode.None;

        // Save() menyimpan state Graphics agar transform dunia bisa dibatalkan dengan Restore() di bawah.
        GraphicsState state = BeginWorld(g);
        DrawGround(g, location);                           // lapisan 1: tile (dari cache potongan peta)
        DrawObjects(g, location);                          // lapisan 2: bayangan + objek
        // partikel ikut transform dunia yang sama dengan objek
        particles.Draw(g);                                 // lapisan 3: partikel (MVP 4)
        g.Restore(state);   // kembali ke koordinat layar biasa
    }

    /// <summary>
    /// MVP 6: lapisan tanah dari ChunkCache (2-6 DrawImage per frame, bukan ratusan).
    /// Air tetap beranimasi: barisan air yang terlihat digambar langsung di atas cache.
    /// </summary>
    // `is SpriteAssets` = type check: cache potongan peta hanya dibuat untuk PNG (lihat Core/Game.cs ChunksFor).
    // Implementasi IAssetProvider lain (PlaceholderAssets) memakai jalur fallback TileMap.Draw yang lebih sederhana.
    private void DrawGround(Graphics g, GameLocation location)
    {
        if (_assets is SpriteAssets sprites)
            game_Chunks(g, location, sprites);
        else
            location.Map.Draw(g, _assets, _camera.ViewArea);   // fallback (placeholder)
    }

    private void game_Chunks(Graphics g, GameLocation location, SpriteAssets sprites)
    {
        // Renderer tidak menyimpan Bitmap sendiri: ia meminta ChunkCache menggambar 2-6 potongan yang terlihat.
        ChunkCache chunks = _chunkProvider(location);
        chunks.Draw(g, _camera.ViewArea);

        // Tile yang beranimasi (air) digambar ulang langsung supaya tetap bergerak
        sprites.DrawAnimatedTiles(g, location.Map, _camera.ViewArea);
    }

    /// <summary>Transform dunia: skala x3 lalu geser sesuai kamera (termasuk getaran).</summary>
    // [MATERI 10 — Windform Pt 2.] Transformasi GDI+ dengan Save/ScaleTransform/TranslateTransform: koordinat dunia jadi koordinat layar.
    // Urutannya penting: skala dulu, baru geser dengan origin kamera sehingga besaran geser tetap dalam piksel logis.
    private GraphicsState BeginWorld(Graphics g)
    {
        GraphicsState state = g.Save();
        g.ScaleTransform(GameConfig.Scale, GameConfig.Scale);
        Vector2 origin = _camera.DrawPosition;
        g.TranslateTransform(-origin.X, -origin.Y);
        return state;
    }

    /// <summary>
    /// MVP 4: lapisan yang digambar SETELAH cahaya, supaya tetap terang di malam hari (tanda quest, emosi).
    /// MVP 5: juga kursor tile, gelembung petunjuk, dan teks melayang.
    /// </summary>
    // Overlay sengaja dipanggil SETELAH Lighting di Core/Game.cs, supaya petunjuk tetap terang saat malam.
    // `?.` = null-conditional: overlay boleh tidak ada (misal saat tidak ada interaksi).
    public void RenderOverlays(Graphics g, GameLocation location, InteractionPrompt? prompt = null, FloatingPopups? popups = null)
    {
        GraphicsState state = BeginWorld(g);
        prompt?.DrawCursor(g);
        foreach (GameObject obj in location.Objects)
        {
            if (obj is Npc npc && npc.SpriteBounds.IntersectsWith(_camera.ViewArea))
                npc.DrawMarker(g, _assets);
        }
        g.Restore(state);

        // Koordinat layar: huruf tetap tajam
        // AntiAliasGridFit = antialias khusus teks (berbeda dengan sprite yang memakai NearestNeighbor).
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        popups?.Draw(g, _camera, _assets);
        prompt?.DrawBubble(g, _camera);
    }

    /// <summary>
    /// MVP 5: atur tembus pandang. Benda yang FadesWhenBehind menjadi transparan kalau gambar pemain
    /// tertutup olehnya DAN pemain ada di belakangnya (digambar lebih dulu). Berubah pelan-pelan.
    /// </summary>
    // Enkapsulasi: aturan fade disimpan di sini, objek hanya menerima Opacity final lewat setter.
    // Math.Min/Max membuat nilai bergerak bertahap (deltaSeconds), bukan langsung "pop".
    public void UpdateFades(GameLocation location, GameObject focus, float deltaSeconds)
    {
        RectangleF body = focus.SpriteBounds;
        body.Inflate(-2, -2);
        float step = FadeSpeed * deltaSeconds;
        foreach (GameObject obj in location.Objects)
        {
            if (!obj.FadesWhenBehind)
                continue;
            bool covers = obj.DrawOrder > focus.DrawOrder && obj.SpriteBounds.IntersectsWith(body);
            float target = covers ? FadedOpacity : 1f;
            obj.Opacity = obj.Opacity < target ? Math.Min(target, obj.Opacity + step) : Math.Max(target, obj.Opacity - step);
        }
    }

    private void DrawObjects(Graphics g, GameLocation location)
    {
        // [MATERI 4 — Polymorphism] `obj.Draw(g, _assets)` dipanggil lewat GameObject; tiap turunan punya gambar sendiri tanpa Renderer mengenalnya.
        // Urutan dihitung ulang setiap frame (DrawOrder bergantung posisi pemain/NPC).
        IList<GameObject> ordered = GetSorted(location);

        // MVP 4: semua bayangan dulu, supaya bayangan tidak pernah menimpa objek lain
        foreach (GameObject obj in ordered)
        {
            if (obj.SpriteBounds.IntersectsWith(_camera.ViewArea))
                obj.DrawShadow(g);
        }

        foreach (GameObject obj in ordered)
        {
            if (!obj.SpriteBounds.IntersectsWith(_camera.ViewArea))
                continue;   // culling tanpa alokasi daftar baru

            _assets.Opacity = obj.Opacity;
            obj.Draw(g, _assets);   // polimorfisme: Renderer tidak perlu tahu jenis objeknya
        }
        _assets.Opacity = 1f;
    }

    /// <summary>
    /// Urutan gambar dihitung ulang SETIAP frame: DrawOrder bergantung posisi
    /// (kaki pemain/NPC bergerak), jadi cache berbasis daftar objek saja tidak cukup
    /// dan membuat pemain "ketimpa" bangunan. Buffer dipakai ulang agar tidak alokasi tiap frame.
    /// </summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Daftar sortir disimpan private dan dipakai ulang: luar tidak bisa mengubah urutan gambar.
    private readonly List<GameObject> _sortBuffer = new();

    private IList<GameObject> GetSorted(GameLocation location)
    {
        _sortBuffer.Clear();
        _sortBuffer.AddRange(location.Objects);
        // Y-sort: DrawOrder (posisi kaki) menentukan objek yang digambar belakangan, jadi tampak di depan.
        _sortBuffer.Sort((a, b) => a.DrawOrder.CompareTo(b.DrawOrder));
        return _sortBuffer;
    }
}
