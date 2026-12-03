// =====================================================================
// SUMMARY — GameLocation.cs
// Jenis: abstract class, implements IUpdatable (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: base class (kelas induk) SEMUA area dunia — Farm, Town, FarmHouse, Forest.
//   Memegang TileMap + daftar objek dunia, menjalankan update objek tiap frame, dan menjadi
//   "wasit" tabrakan antar objek.
// Ketergantungan: memakai GameObject/WorldObject, TileMap, MapLoader, MapMarker, Warp, Scenery,
//   IGameServices; diwarisi oleh World/Locations/Farm.cs, FarmHouse.cs, Forest.cs, Town.cs;
//   dipakai Core/Game.cs (CurrentLocation, warp) dan Renderer (membaca Objects/ObjectsVersion).
// Materi PBO: abstract class, inheritance, virtual/override, komposisi daftar objek, Dictionary
//   sebagai indeks cepat, polimorfisme saat Update, pattern matching, enkapsulasi.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.World;

/// <summary>
/// Kelas induk semua area (Farm sekarang; Town, rumah, tambang nanti).
/// Memiliki TileMap + daftar GameObject, dan menjadi "wasit" tabrakan.
/// MVP 1: juga mencatat objek dunia per tile (tanah dicangkul, kotak kirim, pintu).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] GameLocation adalah induk Farm, FarmHouse, Forest, dan Town.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract` + `: IUpdatable`: base class yang memenuhi kontrak Update.
public abstract class GameLocation : IUpdatable
// KONSEP UTAMA — abstract class (kelas abstrak):
// (1) Apa: class yang TIDAK bisa di-new langsung (tidak ada `new GameLocation()`), hanya bisa jadi
//     induk. "Abstract" = belum lengkap; lengkapnya diserahkan ke anak.
// (2) Cara kerja: anggota abstract (di sini IsOutdoors) ditulis TANPA isi `{}`; setiap turunan WAJIB
//     mengisinya dengan override. Anggota yang sudah ada isinya (Update, Add, CanOccupy, ...)
//     otomatis diwarisi semua anak begitu saja.
// (3) Mengapa dipakai: semua lokasi berperilaku sama (punya map, objek, warp, wasit tabrakan, update)
//     tapi ada detail yang pasti beda (luar ruang atau tidak, apa isi lokasinya). Menyatukan yang
//     sama di induk = logika ditulis SEKALI; yang berbeda diserahkan ke anak.
// (4) Penerapan di kode ini: Farm/Town/FarmHouse/Forest (lihat World/Locations/) hanya menulis
//     konstruktor berisi "apa isi lokasiku" + override kecil — sisanya mewarisi semua di file ini.
// (5) Kalau tidak dipakai: Add/Remove/wasit tabrakan/update harus disalin ke 4 kelas lokasi, dan
//     perbaikan satu bug tabrakan harus diulang 4 kali.
// `: IUpdatable` = class ini mengimplementasikan interface IUpdatable (kontrak wajib punya
//     Update(float)); teori interface: lihat file di folder Interfaces/.
{
    // KONSEP UTAMA — daftar objek dunia (komposisi "has-many"):
    // Satu lokasi MEMILIKI banyak GameObject (pohon, batu, NPC, tanah dicangkul, kotak kirim...).
    // Inilah komposisi (has-a): GameLocation terdiri ATAS objek-objek lain, bukan mewarisi mereka.
    // Dasar-dasar inheritance/virtual/protected: lihat Entities/GameObject.cs.
    // [MATERI 6 — Association, Composition, dan Aggregation] GameLocation MEMILIKI daftar GameObject (has-a); objek dunia hidup selama lokasi hidup.
    private readonly List<GameObject> _objects = new();
    // Penanda versi: bertambah setiap daftar berubah. Renderer membandingkan angka ini untuk tahu
    // kapan urutan gambar harus dihitung ulang — optimasi performa, bukan logika game.
    private int _objectsVersion;

    // Indeks cepat: tile -> objek dunia di tile itu. Satu tile maksimal satu objek.
    // Dictionary<K,V> = pasangan kunci->nilai dengan pencarian HAMPIR instan (O(1)), seperti kamus
    // kata: kunci = koordinat tile (Point), nilai = objek penempatnya. "Ada apa di tile ini?" jadi
    // satu langkah tanpa menyapu seluruh _objects. Beda dengan array 2D padat di TileMap: Dictionary
    // dipilih karena hanya sebagian kecil tile yang berobjek, sisanya kosong (boros kalau array).
    private readonly Dictionary<Point, WorldObject> _tileIndex = new();

    // MVP 2: titik pindah ke lokasi lain (tile -> warp)
    // Konsep warp dijelaskan penuh di World/Warp.cs.
    private readonly Dictionary<Point, Warp> _warps = new();

    public string Name { get; }
    public TileMap Map { get; }

    /// <summary>Luar ruangan atau bukan (nanti dipakai untuk cuaca). WAJIB diisi turunan.</summary>
    // Anggota abstract: tanpa badan. Turunan wajib menulis `public override bool IsOutdoors => ...`.
    public abstract bool IsOutdoors { get; }

    /// <summary>Daftar objek hanya bisa dibaca dari luar. Menambah/menghapus harus lewat Add/Remove.</summary>
    // Enkapsulasi: dunia luar melihat daftar sebagai IReadOnlyList (tidak bisa Add/Remove dari luar);
    // satu-satunya pintu masuk/keluar adalah Add/Remove di bawah, sehingga indeks tile dan penanda
    // versi SELALU ikut terbarui — mustahil ada objek yang "hilang" dari indeks.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `IReadOnlyList` = luar boleh membaca daftar, tapi tidak bisa Add/Remove seenaknya.
    public IReadOnlyList<GameObject> Objects => _objects;

    /// <summary>
    /// MVP 6: nomor versi daftar objek. Renderer memakai ini untuk tahu urutan gambar perlu dihitung ulang
    /// atau tidak (tanpa mengurutkan ratusan objek setiap frame).
    /// </summary>
    public int ObjectsVersion => _objectsVersion;

    /// <summary>
    /// MVP 5: layanan game (efek, popup, goyang kamera) untuk objek yang bereaksi sendiri tanpa aksi pemain
    /// (rumput diinjak, pohon tumbang). Diisi Game saat dunia dibuat. Null di dalam tes sederhana.
    /// </summary>
    public IGameServices? Services { get; set; }

    // Dua konstruktor (overloading) yang saling berantai dengan `: this(...)`:
    // versi pertama memuat map dari FILE (dipakai Farm/Town/FarmHouse), lalu meneruskan hasilnya ke
    // versi kedua yang menerima TileMap jadi (dipakai Forest yang petanya prosedural).
    protected GameLocation(string name, string mapFileName)
        : this(name, LoadMap(mapFileName))
    {
    }

    /// <summary>MVP 7: lokasi dengan peta dibuat prosedural (tanpa file), misalnya Hutan.</summary>
    protected GameLocation(string name, TileMap map)
    {
        Name = name;
        Map = map;

        // Hiasan dari map -> objek dunia
        // Setiap MapMarker (huruf hiasan hasil MapLoader / Forest.GenerateMap) diubah menjadi objek
        // dunia sungguhan lewat pabrik kecil CreateScenery di bawah.
        foreach (MapMarker marker in Map.Markers)
            Add(CreateScenery(marker.Symbol, marker.Tile));
    }

    // Path map: AppContext.BaseDirectory = folder tempat .exe berjalan; digabung dengan
    // GameConfig.MapFolder ("Content/Maps") lalu nama file, sehingga tetap benar walau folder kerja
    // berubah-ubah (misal saat dijalankan dari Visual Studio vs dari .exe langsung).
    private static TileMap LoadMap(string mapFileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, GameConfig.MapFolder, mapFileName);
        return MapLoader.LoadFromFile(path);
    }

    /// <summary>Huruf hiasan di file map -> objek. Lokasi lain boleh menimpa untuk hiasan khasnya.</summary>
    // Virtual = punya isi bawaan tapi BOLEH ditimpa turunan (beda dengan abstract yang WAJIB
    // ditimpa). Pola pabrik kecil: huruf hiasan dari map diubah menjadi objek dunia yang tepat
    // (konsep dasar virtual/override: lihat Entities/GameObject.cs).
    protected virtual Scenery CreateScenery(char symbol, Point tile)
    {
        switch (symbol)
        {
            case 'T': return new Tree(tile);
            case 'Y': return new Pine(tile);
            case 'b': return new Bush(tile);
            case 'R': return new Rock(tile);
            case 'g': return new GrassTuft(tile);
            case '*': return new Flowers(tile);
            case 'w': return new Twig(tile);
            case 'p': return new Pebble(tile);
            default: return new LilyPad(tile);   // 'L'
        }
    }

    // Satu pintu masuk (Add) dan satu pintu keluar (Remove) untuk semua objek — setiap perubahan
    // otomatis memperbarui daftar, indeks tile, penanda versi, dan link balik obj.Location.
    public void Add(GameObject obj)
    {
        // Objek dunia dicatat juga di indeks tile
        // `obj is WorldObject worldObject` = pattern matching + deklarasi variabel sekaligus: cek
        // tipe DAN cast dalam satu langkah. Kalau bukan WorldObject (mis. partikel/burung), blok
        // indeks dilewati — hanya objek dunia yang menempati tile.
        if (obj is WorldObject worldObject)
        {
            foreach (Point tile in worldObject.OccupiedTiles)
            {
                if (_tileIndex.ContainsKey(tile))
                    // Melanggar "satu tile satu objek" = bug pemrograman, bukan kejadian gameplay,
                    // jadi pakai exception runtime bawaan .NET yang tepat (beda dengan
                    // MapFormatException yang khusus error file map — lihat World/MapFormatException.cs).
                    throw new InvalidOperationException($"Tile {tile} sudah ditempati.");
                _tileIndex[tile] = worldObject;
            }
        }

        _objects.Add(obj);
        _objectsVersion++;
        // Link balik dua arah: objek tahu lokasinya, lokasi tahu objeknya. Dipakai objek untuk
        // memanggil layanan lokasi/services saat berinteraksi.
        obj.Location = this;
    }

    public void Remove(GameObject obj)
    {
        if (!_objects.Remove(obj))
            return;

        _objectsVersion++;
        if (obj is WorldObject worldObject)
        {
            foreach (Point tile in worldObject.OccupiedTiles)
                _tileIndex.Remove(tile);
        }
        obj.Location = null;
    }

    /// <summary>Objek dunia di tile ini, atau null kalau kosong.</summary>
    public WorldObject? GetObjectAt(Point tile)
    {
        _tileIndex.TryGetValue(tile, out WorldObject? obj);
        return obj;
    }

    public bool IsTileFree(Point tile) => GetObjectAt(tile) == null;

    /// <summary>
    /// Sesuatu yang bisa diperiksa di tile ini: objek dunia (meja, pintu, tanaman),
    /// atau makhluk yang sedang berdiri di sana (NPC).
    /// </summary>
    public IInteractable? GetInteractableAt(Point tile)
    {
        if (GetObjectAt(tile) is IInteractable worldObject)
            return worldObject;

        foreach (GameObject obj in _objects)
        {
            // `is not WorldObject && obj is IInteractable creature` = dua cek pola sekaligus:
            // "bukan objek dunia (yang itu sudah dicek di atas) TAPI mengimplementasi IInteractable"
            // — artinya makhluk yang bisa diajak bicara seperti NPC (teori interface: Interfaces/).
            if (obj is not WorldObject && obj is IInteractable creature && obj.TilePosition == tile)
                return creature;
        }
        return null;
    }

    // ---------- MVP 2: pindah lokasi ----------
    // Konsep warp (titik pindah antar lokasi) dijelaskan penuh di World/Warp.cs.

    public void AddWarp(Point tile, string targetLocation, Point targetTile)
    {
        _warps[tile] = new Warp(tile, targetLocation, targetTile);
    }

    /// <summary>Warp di tile ini, atau null.</summary>
    public Warp? GetWarpAt(Point tile)
    {
        _warps.TryGetValue(tile, out Warp? warp);
        return warp;
    }

    /// <summary>
    /// Tambah bangunan sambil mengecek bahwa tile di bawahnya memang huruf B di map.
    /// Kalau tidak cocok (salah ketik map / salah koordinat), langsung error yang jelas.
    /// </summary>
    // Validasi silang kode vs file map: koordinat bangunan di kelas lokasi harus jatuh persis di
    // huruf 'B' pada town.txt/farm.txt. Salah ketik koordinat langsung error jelas saat game mulai,
    // bukan muncul sebagai pemandangan aneh saat sudah bermain. (File map ditulis tangan; kesalahan
    // manusia wajar — validasi menyelamatkan. Exception-nya sama dengan milik MapLoader.)
    protected void AddBuilding(Building building)
    {
        foreach (Point tile in building.CoveredTiles)
        {
            if (Map.GetTile(tile.X, tile.Y)?.Type != TileType.Building)
                throw new MapFormatException($"{Name}: bangunan di tile {tile.X},{tile.Y} tidak cocok dengan huruf 'B' di map.");
        }
        Add(building);
    }

    /// <summary>MVP 5: burung pipit yang mematuk tanah lalu terbang kalau didekati.</summary>
    protected void AddBirds(int count, RectangleF area, int seed)
    {
        Random rng = new(seed);
        for (int i = 0; i < count; i++)
        {
            Vector2 start = new(area.X + (float)rng.NextDouble() * area.Width, area.Y + (float)rng.NextDouble() * area.Height);
            Add(new Bird(start, area));
        }
    }

    /// <summary>MVP 5: tile rumput kosong acak di dalam area (untuk barang liar). Null kalau tidak ketemu.</summary>
    public Point? FindFreeGrassTile(Rectangle areaInTiles, Random rng)
    {
        for (int attempt = 0; attempt < 60; attempt++)
        {
            Point tile = new(rng.Next(areaInTiles.Left, areaInTiles.Right), rng.Next(areaInTiles.Top, areaInTiles.Bottom));
            if (Map.GetTile(tile.X, tile.Y)?.Type == TileType.Grass && IsTileFree(tile) && GetWarpAt(tile) == null)
                return tile;
        }
        return null;
    }

    /// <summary>Kupu-kupu beterbangan di dalam lokasi (tidak sampai ke hutan di pinggir).</summary>
    protected void AddButterflies(int count, int seed)
    {
        int margin = 3 * GameConfig.TileSize;
        RectangleF area = new(margin, margin, Map.PixelWidth - margin * 2, Map.PixelHeight - margin * 2);
        Random rng = new(seed);
        for (int i = 0; i < count; i++)
        {
            Vector2 start = new(area.X + (float)rng.NextDouble() * area.Width, area.Y + (float)rng.NextDouble() * area.Height);
            Add(new Butterfly(start, area, i % 2));
        }
    }

    // UPDATE OBJEK — sisi "update" dari update/draw. Menggambar sendiri dikerjakan Renderer
    // (Rendering/Renderer.cs); GameLocation hanya menyediakan datanya lewat Objects & ObjectsVersion.
    // [MATERI 4 — Polymorphism] `virtual` + `obj.Update(...)`: tiap objek dalam daftar menjalankan versi Update miliknya sendiri.
    public virtual void Update(float deltaSeconds)
    {
        // ToList() = salinan daftar, jadi aman kalau ada objek yang ditambah/dihapus saat update
        // Alasannya: foreach di C# melarang daftar asalnya berubah di tengah iterasi (melempar
        // InvalidOperationException) — padahal Update satu objek boleh saja Add/Remove objek lain
        // (pohon tumbang lalu dihapus). Menyapu salinan = aman. Pola ini diulang di tiap loop bawah.
        foreach (GameObject obj in _objects.ToList())
            obj.Update(deltaSeconds);   // polimorfisme: tiap objek punya Update sendiri

        // MVP 5: makhluk yang sedang berjalan "menyentuh" benda di tile tempatnya berdiri
        foreach (GameObject obj in _objects.ToList())
        {
            // `is Character { IsMoving: true } walker` = property pattern: cocokkan TIPE dan SYARAT
            // propertinya sekaligus dalam satu ekspresi. Baru jalan -> sentuh apa pun di tile itu.
            if (obj is Character { IsMoving: true } walker && GetObjectAt(walker.TilePosition) is ITouchable touched)
                touched.OnTouched(walker);
        }
    }

    /// <summary>Ganti hari: semua objek yang peduli hari baru (IDayUpdatable) diberi tahu.</summary>
    public virtual void OnNewDay(GameDate newDate)
    {
        foreach (GameObject obj in _objects.ToList())
        {
            // `is IDayUpdatable dayUpdatable` = menanyakan KEMAMPUAN lewat interface: hanya objek
            // yang memang bisa merespons hari baru yang dipanggil. Contoh penerapan turunannya di
            // Farm.OnNewDay (World/Locations/Farm.cs).
            if (obj is IDayUpdatable dayUpdatable)
                dayUpdatable.OnNewDay(newDate);   // polimorfisme: HoeDirt menumbuhkan tanaman
        }
    }

    // ---------- wasit tabrakan ----------
    /// <summary>Boleh berdiri di area ini? Tile harus walkable dan tidak menabrak objek solid lain.</summary>
    // Dua syarat boleh berdiri: (1) semua tile di area bisa dilewati (cek TileMap), dan (2) tidak
    // ada objek solid lain yang menabrak area itu (cek FindBlocker di bawah).
    public bool CanOccupy(RectangleF area, GameObject mover)
    {
        return Map.IsAreaWalkable(area) && FindBlocker(area, mover) == null;
    }

    /// <summary>
    /// Objek solid yang menghalangi area ini (null = bebas).
    /// MVP 5: memakai CollisionBox. Objek yang SUDAH bertumpuk dengan mover diabaikan,
    /// supaya karakter yang terlanjur menempel (misalnya baru muncul) tidak terkunci selamanya.
    /// </summary>
    public GameObject? FindBlocker(RectangleF area, GameObject mover)
    {
        RectangleF current = mover.CollisionBox;
        foreach (GameObject other in _objects)
        {
            if (other == mover || !other.IsSolid)
                continue;
            RectangleF box = other.CollisionBox;
            if (box.IntersectsWith(area) && !box.IntersectsWith(current))
                return other;
        }
        return null;
    }

    /// <summary>Posisi supaya hitbox objek tepat di tengah sebuah tile.</summary>
    // Penempatan presisi: posisi dunia objek = pojok kiri-atas tile (TileMap.TileToWorld) + setengah
    // selisih ukuran, sehingga hitbox objek persis di TENGAH tile. Dipakai spawn, warp, dan
    // menempatkan NPC. Vector2 = struct float x,y dari System.Numerics (beda dengan Point int).
    public Vector2 GetPositionOnTile(GameObject obj, Point tile)
    {
        float size = GameConfig.TileSize;
        Vector2 tileCorner = TileMap.TileToWorld(tile.X, tile.Y);
        return tileCorner + new Vector2((size - obj.HitboxSize.Width) / 2f, (size - obj.HitboxSize.Height) / 2f);
    }

    /// <summary>Posisi di tile spawn ('S' di file map).</summary>
    public Vector2 GetSpawnPosition(GameObject obj) => GetPositionOnTile(obj, Map.SpawnTile);
}
