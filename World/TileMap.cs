// =====================================================================
// SUMMARY — TileMap.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menyimpan grid 2D berisi semua Tile satu lokasi, menjadi sumber jawaban
//   "tile/area ini bisa dilewati?", dan menggambar hanya tile yang sedang terlihat kamera.
// Ketergantungan: memakai Tile, TileType, MapMarker, GameConfig, IAssetProvider; dibuat oleh
//   MapLoader (file map) dan Forest.GenerateMap (prosedural); dipegang GameLocation sebagai Map;
//   juga dipakai SpriteAssets/PlaceholderAssets (DrawTile) dan ChunkCache saat menggambar.
// Materi PBO: komposisi (TileMap punya-banyak Tile), enkapsulasi (array privat + method publik),
//   static helper, nullable reference (Tile?), konversi koordinat tile <-> piksel dunia.
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation
// =====================================================================
namespace FarmGame.World;

/// <summary>
/// Grid 2D berisi Tile. Bisa menjawab "area ini bisa dilewati?" dan
/// menggambar tile yang sedang terlihat kamera saja.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] TileMap MEMILIKI array Tile — peta tersusun dari tile (has-a).
public class TileMap
// Class biasa (bukan static): setiap lokasi (Farm, Town, ...) punya satu instans/salinan sendiri.
{
    // KONSEP UTAMA — struktur data grid 2D (array dua dimensi):
    // (1) Apa: `Tile[,]` adalah "array 2D persegi" C# — tabel dengan dua indeks, diakses _tiles[x, y].
    // (2) Cara kerja: disimpan rapi dalam baris-baris sama panjang; mengambil satu sel = O(1)
    //     (alamatnya dihitung langsung), tidak perlu pencarian.
    // (3) Mengapa dipakai di sini: ukuran map TETAP sejak selesai dimuat (tidak bertambah/berkurang)
    //     dan hampir selalu diakses lewat koordinat (x,y) — array 2D paling pas. Bandingkan:
    //     - List<Tile> 1D: harus hitung index manual (y * Width + x), rawan salah tulis.
    //     - Dictionary<Point,Tile>: lebih lambat dan boros memori untuk grid padat; Dictionary baru
    //       cocok kalau datanya jarang — contoh nyatanya GameLocation._tileIndex dan _warps yang
    //       hanya mengisi sebagian kecil tile.
    //     - Jagged array Tile[][]: baris boleh beda panjang; map kita harus persegi, jadi tidak perlu.
    // (4) Penerapan: MapLoader mengisi array mentah TileType[,] dari file teks, lalu konstruktor di
    //     bawah membungkus tiap sel menjadi objek Tile "hidup" yang bisa berubah (tanah dicangkul).
    // (5) Kalau tidak ada grid 2D: cek "bisa dilewati?" tiap frame harus menyapu seluruh map
    //     (O(width*height)) dan game patah-patah; dengan array cukup melihat beberapa sel di sekitar
    //     pemain.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Array privat: luar tidak bisa mengganti isi peta langsung; akses lewat GetTile/SetTile.
    private readonly Tile[,] _tiles;

    // Properti get-only: bisa dibaca siapa saja tapi hanya diisi sekali lewat konstruktor —
    // map tidak boleh berubah ukuran saat game berjalan (imutabel setelah dibuat).
    public int Width { get; }
    public int Height { get; }
    public Point SpawnTile { get; }   // posisi huruf 'S' di file map

    /// <summary>Hiasan dari file map (pohon, batu, bunga, ...). Dibuat jadi objek oleh GameLocation.</summary>
    // IReadOnlyList = "daftar yang hanya bisa dibaca": penelepon tidak bisa Add/Remove, hanya iterasi.
    public IReadOnlyList<MapMarker> Markers { get; }

    // Konversi praktis tile -> piksel: map 50x38 tile dengan TileSize 16 = 800x608 piksel dunia.
    public int PixelWidth => Width * GameConfig.TileSize;
    public int PixelHeight => Height * GameConfig.TileSize;

    // Konstruktor: menerima hasil parsing MapLoader (TileType[,] + titik spawn + daftar hiasan),
    // lalu "menghidupkan" setiap sel menjadi objek Tile. Inilah komposisi: TileMap MEMILIKI banyak
    // Tile (has-many), bukan mewarisi Tile (is-a).
    public TileMap(TileType[,] layout, Point spawnTile, List<MapMarker> markers)
    {
        Markers = markers;
        Width = layout.GetLength(0);
        Height = layout.GetLength(1);
        SpawnTile = spawnTile;

        _tiles = new Tile[Width, Height];
        // Dua loop bersarang menyapu semua sel: y (baris) di luar, x (kolom) di dalam.
        // Perhatikan urutan indeks yang dipakai konsisten di seluruh proyek: [x, y] (kolom dulu).
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                _tiles[x, y] = new Tile(x, y, layout[x, y]);
    }

    // Pemeriksaan batas wajib sebelum menyentuh array — tanpa ini, indeks di luar peta melempar
    // IndexOutOfRangeException dan game crash.
    public bool IsInBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Mengembalikan null kalau di luar map (bukan crash).</summary>
    // Tile? (tanda tanya) = nullable reference type: nilainya boleh null. Sengaja mengembalikan null
    // (bukan melempar exception) karena "di luar map" adalah kejadian normal saat pemain/kamera di
    // tepi dunia — pemanggil cukup mengecek null.
    public Tile? GetTile(int x, int y) => IsInBounds(x, y) ? _tiles[x, y] : null;

    /// <summary>Di luar map dianggap tidak bisa dilewati.</summary>
    public bool IsWalkable(int x, int y)
    {
        Tile? tile = GetTile(x, y);
        return tile != null && tile.IsWalkable;
    }

    /// <summary>True kalau SEMUA tile yang disentuh area (hitbox) bisa dilewati.</summary>
    // Hitbox karakter bisa membentang lebih dari satu tile (mis. 12x11 piksel di atas tile 16px),
    // jadi cukup mengecek SEMUA tile yang tersentuh persegi itu. Right/Bottom dikurangi 0.001f supaya
    // tepi yang pas di garis batas tidak dihitung masuk ke tile berikutnya.
    public bool IsAreaWalkable(RectangleF area)
    {
        int left = WorldToTile(area.Left);
        int right = WorldToTile(area.Right - 0.001f);
        int top = WorldToTile(area.Top);
        int bottom = WorldToTile(area.Bottom - 0.001f);

        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
                if (!IsWalkable(x, y))
                    return false;

        return true;
    }

    /// <summary>Koordinat dunia (piksel logis) ke indeks tile.</summary>
    // KONSEP KOORDINAT TILE: dunia game memakai dua "bahasa" koordinat yang harus bisa dikonversi.
    // - Koordinat DUNIA (float, piksel logis): posisi karakter/hitbox — halus, bisa bernilai apa pun.
    // - Koordinat TILE (int): nomor petak di grid — kasar, satu petak selebar GameConfig.TileSize = 16
    //   piksel (didefinisikan di Core/GameConfig.cs).
    // Konversi dunia->tile membagi dengan 16 lalu Math.Floor (bulatkan KE BAWAH, bukan (int) yang
    // memotong ke arah nol) supaya piksel negatif di luar pojok kiri-atas peta tetap jatuh ke tile
    // yang benar. Ini static method: milik class, bukan objek — cukup TileMap.WorldToTile(...).
    public static int WorldToTile(float world) => (int)Math.Floor(world / GameConfig.TileSize);

    /// <summary>Indeks tile ke koordinat dunia (pojok kiri-atas tile).</summary>
    public static Vector2 TileToWorld(int x, int y) => new(x * GameConfig.TileSize, y * GameConfig.TileSize);

    /// <summary>Menggambar hanya tile yang masuk area pandang (culling), bukan seluruh map.</summary>
    // CULLING: layar hanya 320x192 piksel (20x12 tile) sementara map bisa 50x38 tile — menggambar
    // seluruh map tiap frame boros. Jadi hitung dulu rentang tile yang terkena area pandang (view),
    // apit dengan Math.Max/Math.Min supaya tidak keluar peta, lalu gambar hanya rentang itu.
    // Gambar tilenya sendiri didelegasikan ke IAssetProvider (lihat Rendering/IAssetProvider.cs).
    public void Draw(Graphics g, IAssetProvider assets, RectangleF view)
    {
        int size = GameConfig.TileSize;
        int x0 = Math.Max(0, WorldToTile(view.Left));
        int y0 = Math.Max(0, WorldToTile(view.Top));
        int x1 = Math.Min(Width - 1, WorldToTile(view.Right));
        int y1 = Math.Min(Height - 1, WorldToTile(view.Bottom));

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                assets.DrawTile(g, this, x, y, new RectangleF(x * size, y * size, size, size));
    }
}
