// =====================================================================
// SUMMARY — ChunkCache.cs
// Jenis: class : IDisposable (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: cache gambar peta per potongan 8x8 tile. Tiap potongan digambar SEKALI ke Bitmap,
//   lalu tiap frame cukup ditempel (2-6 DrawImageUnscaled). Tile air yang beranimasi digambar ulang
//   SpriteAssets di atas cache (lihat Renderer.game_Chunks).
// Ketergantungan: memakai TileMap, SpriteAssets, GameConfig, Bitmap/Graphics; dibuat Core/Game.cs
//   (method ChunksFor, diserahkan sebagai delegate) dan dipanggil Rendering/Renderer.cs (DrawGround).
// Materi PBO: komposisi (array Bitmap + TileMap + SpriteAssets), enkapsulasi, cache invalidation
//   (bendera _dirtyAll), manajemen resource lewat IDisposable/Dispose.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>
/// Cache gambar tile-map per potongan (chunk, MVP 6).
/// Map hampir tidak pernah berubah (tanah dicangkul/siram hanya mengganti OBJEK, bukan tile),
/// jadi setiap potongan 8x8 tile digambar SEKALI ke bitmap, lalu tiap frame cukup ditempel.
///
/// Hasilnya: dari ratusan DrawImage per frame (tile + tepi rumput/air otomatis)
/// menjadi sekitar 2-6 DrawImageUnscaled per frame. Tampilan tidak berubah sama sekali.
///
/// Kalau suatu saat tile diubah saat bermain (misalnya jalan rusak), panggil InvalidateAll()
/// atau Invalidate(tile) supaya potongan itu digambar ulang.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: ChunkCache MEMILIKI peta, provider sprite, dan array Bitmap potongan.
public class ChunkCache : IDisposable
{
    public const int ChunkTiles = 8;   // 8x8 tile = 128 piksel logis = 384 piksel layar

    private readonly TileMap _map;
    private readonly SpriteAssets _assets;
    private readonly int _chunksX, _chunksY;
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Array Bitmap privat dan nullable: null = potongan belum digambar / sudah dibatalkan.
    private readonly Bitmap?[] _chunks;
    // Bendera "kotor": sekali true, semua potongan dibuang dan digambar ulang saat dibutuhkan.
    private bool _dirtyAll = true;

    public ChunkCache(TileMap map, SpriteAssets assets)
    {
        _map = map;
        _assets = assets;
        _chunksX = (map.Width + ChunkTiles - 1) / ChunkTiles;
        _chunksY = (map.Height + ChunkTiles - 1) / ChunkTiles;
        _chunks = new Bitmap[_chunksX * _chunksY];
    }

    /// <summary>Tandai semua potongan perlu digambar ulang (dipanggil kalau peta berubah).</summary>
    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] Method publik = perilaku objek: "tandai cache perlu digambar ulang".
    public void InvalidateAll()
    {
        _dirtyAll = true;
    }

    /// <summary>Tandai satu tile berubah (potongannya saja yang digambar ulang).</summary>
    public void Invalidate(Point tile)
    {
        int cx = tile.X / ChunkTiles, cy = tile.Y / ChunkTiles;
        if (cx < 0 || cy < 0 || cx >= _chunksX || cy >= _chunksY)
            return;
        _chunks[cy * _chunksX + cx]?.Dispose();
        _chunks[cy * _chunksX + cx] = null;
    }

    /// <summary>Gambar bagian peta yang terlihat. Digambar dalam koordinat DUNIA (pemanggil sudah pasang transform).</summary>
    // [MATERI 10 — Windform Pt 2.] DrawImageUnscaled menempel bitmap potongan 1:1 ke koordinat dunia; transform skala/kamera sudah dipasang Renderer.
    public void Draw(Graphics g, RectangleF view)
    {
        int size = GameConfig.TileSize;
        int cx0 = Math.Max(0, TileMap.WorldToTile(view.Left) / ChunkTiles);
        int cy0 = Math.Max(0, TileMap.WorldToTile(view.Top) / ChunkTiles);
        int cx1 = Math.Min(_chunksX - 1, TileMap.WorldToTile(view.Right) / ChunkTiles);
        int cy1 = Math.Min(_chunksY - 1, TileMap.WorldToTile(view.Bottom) / ChunkTiles);

        for (int cy = cy0; cy <= cy1; cy++)
        {
            for (int cx = cx0; cx <= cx1; cx++)
            {
                Bitmap chunk = GetChunk(cx, cy);
                g.DrawImage(chunk, cx * ChunkTiles * size, cy * ChunkTiles * size);
            }
        }
    }

    // Lazy: hanya potongan yang masuk ViewArea yang dibuat Bitmap-nya.
    private Bitmap GetChunk(int cx, int cy)
    {
        int index = cy * _chunksX + cx;
        if (_dirtyAll)
        {
            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i]?.Dispose();
                _chunks[i] = null;
            }
            _dirtyAll = false;
        }

        Bitmap? chunk = _chunks[index];
        if (chunk != null)
            return chunk;

        // Gambar potongan peta ke bitmap kecil (piksel logis, tanpa skala)
        int width = Math.Min(ChunkTiles, _map.Width - cx * ChunkTiles);
        int height = Math.Min(ChunkTiles, _map.Height - cy * ChunkTiles);
        chunk = new Bitmap(width * GameConfig.TileSize, height * GameConfig.TileSize);

        using (Graphics g = Graphics.FromImage(chunk))
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int tileX = cx * ChunkTiles + x;
                    int tileY = cy * ChunkTiles + y;
                    _assets.DrawTile(g, _map, tileX, tileY,
                                     new RectangleF(x * GameConfig.TileSize, y * GameConfig.TileSize,
                                                    GameConfig.TileSize, GameConfig.TileSize));
                }
            }
        }

        _chunks[index] = chunk;
        return chunk;
    }

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Implementasi IDisposable: lepas Bitmap GDI+ yang tidak dikelola GC otomatis.
    public void Dispose()
    {
        foreach (Bitmap? chunk in _chunks)
            chunk?.Dispose();
        _chunks[_chunks.Length - 1] = null;
        Array.Clear(_chunks);
    }
}
