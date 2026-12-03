// =====================================================================
// SUMMARY — WorldObject.cs
// Jenis: abstract class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: lapisan induk KEDUA untuk semua benda dunia yang DIAM di satu tempat dan
//   menempel pada grid tile (HoeDirt, ShippingBin, pintu, pohon, lampu jalan, ...). Berbeda dengan
//   Character (Player/Npc) yang bergerak bebas, WorldObject menaruh posisinya DARI tile:
//   beri nomor tile (kolom, baris) di peta, kelas ini yang mengubahnya jadi koordinat piksel dunia,
//   sehingga semua benda statis otomatis rapi sejajar grid.
// HUBUNGAN DENGAN GameObject DAN GameLocation (rantai inheritance bertingkat):
//   GameObject (Entities/GameObject.cs — teori inheritance dasar, abstract, virtual/override,
//   protected ada DI SANA, file ini tidak mengulang) menyediakan posisi, hitbox, Update/Draw.
//   WorldObject mewarisinya lalu menambahkan "bahasa tile": Tile, SizeInTiles, OccupiedTiles.
//   GameLocation (World/GameLocation.cs) menyimpan semua WorldObject di daftar Objects DAN membuat
//   indeks per tile: saat Add(), GameLocation memanggil OccupiedTiles (lihat baris 142 GameLocation)
//   supaya GetObjectAt(tile) bisa menjawab "tile ini ada benda apa?" — cek itu dipakai Hoe,
//   Seed, WateringCan, Pickaxe, dan Player saat membidik tile depannya.
// Penerapan turunannya (semua di folder World/Objects/): HoeDirt, ShippingBin, ShopCounter,
//   Door (→ FarmhouseDoor/LockedDoor), Furniture (→ Bed, Fireplace, Decoration), Scenery
//   (→ Bush, Tree, Rock, ...), LampPost, Sign, Mailbox, Well, Fountain, Bench, NoticeBoard, Forage.
// Ketergantungan: memakai GameObject (Entities/GameObject.cs), TileMap (konversi tile→piksel),
//   GameConfig (ukuran tile), IAssetProvider (menggambar); dipakai oleh GameLocation, SaveSystem,
//   dan semua item alat (Items/).
// Materi PBO: inheritance bertingkat, constructor chaining, protected constructor, virtual/override
//   dengan default, abstract member, iterator (yield return), polymorphism.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Kelas induk benda yang DIAM dan menempel di grid tile (tanah dicangkul, kotak kirim, pintu,
/// nanti batu dan pohon). Posisinya dihitung dari tile, jadi selalu rapi sejajar grid.
/// </summary>
// --- KONSEP: LAPISAN INHERITANCE KEDUA (GameObject → WorldObject → benda konkret) ---
// (1) Apa itu: `class WorldObject : GameObject` berarti WorldObject adalah ANAK dari GameObject
//     (materi dasar inheritance & virtual/override: lihat Entities/GameObject.cs). Ia mewarisi
//     semua anggota GameObject (Position, Bounds, CollisionBox, Update, Draw, ...) lalu menambah
//     kekhasan sendiri: identitas tile.
// (2) Cara kerja: `abstract` = tidak bisa di-new langsung (`new WorldObject(...)` gagal compile).
//     Yang dibuat adalah turunannya: `new HoeDirt(tile)`, `new ShippingBin(tile)`, dst.
// (3) Mengapa dipakai: GameObject terlalu umum — ia juga jadi induk makhluk yang BERGERAK
//     (Player, Npc, Bird). Benda statis butuh aturan tambahan (nomor tile, ukuran dalam tile,
//     daftar tile yang ditempati) tanpa menyalin ulang kode posisi/hitbox. Lapisan induk tengah
//     seperti ini = pewarisan bertingkat (pola sama: GameObject → Character → Player, lihat
//     Entities/Character.cs).
// (4) Penerapan di kode: satu sisi kiri titik dua boleh berisi SATU class induk + BANYAK interface,
//     contohnya `class ShippingBin : WorldObject, IInteractable, IShippingContainer` — teori
//     interface: lihat Interfaces/ActionContext.cs.
// (5) Tanpa lapisan ini: Tile, SizeInTiles, OccupiedTiles harus disalin ke setiap file benda.
// [MATERI 3 — Inheritance dan Class Diagram] `WorldObject : GameObject` = lapisan kedua rantai GameObject → WorldObject → benda konkret.
public abstract class WorldObject : GameObject
{
    // --- KONSEP: AUTO-PROPERTY GET-ONLY (tidak bisa diubah dari luar) ---
    // { get; } tanpa set = property yang hanya bisa diisi LEWAT CONSTRUCTOR, setelah itu read-only.
    // Ini menjaga INVARIANT (aturan yang selalu benar): "setiap WorldObject lahir di sebuah tile
    // dan tidak pernah pindah tile". Kalau Tile bisa diubah bebas, indeks per tile di GameLocation
    // akan tidak sinkron dengan posisi benda. Benda yang HARUS pindah (Pohon → Tunggul) tidak
    // memindahkan Tile, melainkan dihapus lalu diganti objek baru (lihat Tree.OnBroken).
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `{ get; }` tanpa setter mengunci Tile setelah constructor, sehingga indeks tile tidak bisa melenceng.
    public Point Tile { get; }

    /// <summary>Ukuran dalam tile. Default 1x1; ShippingBin 2x1.</summary>
    // --- KONSEP: VIRTUAL DENGAN DEFAULT YANG MASUK AKAL ---
    // `virtual` + isi default `new(1, 1)` (teori virtual/override: lihat Entities/GameObject.cs):
    // mayoritas benda memang 1 tile, jadi turunan TIDAK WAJIB meng-override. Yang lebih besar
    // menimpanya: ShippingBin (2,1), Well (2,1), Bench (2,1), Fountain (3,2), ShopCounter (N,1).
    // Inilah bedanya virtual (ada default, boleh ditimpa) dengan abstract (tanpa isi, WAJIB
    // ditimpa) — pilih virtual kalau ada default yang benar untuk kebanyakan turunan.
    // [MATERI 4 — Polymorphism] `virtual SizeInTiles` = default 1x1; ShippingBin/Well/Fountain menimpa lewat `override`, pemanggil cukup menulis `SizeInTiles`.
    public virtual Size SizeInTiles => new(1, 1);

    // Hitbox (area tabrakan) TIDAK disimpan, melainkan DIHITUNG dari SizeInTiles × ukuran satu tile
    // (GameConfig.TileSize). Ini computed property (properti hitungan — konsepnya sama dengan Bounds
    // di GameObject): satu sumber data (SizeInTiles) otomatis konsisten ke hitbox. Override karena
    // GameObject menetapkannya abstract (wajib dioverride turunan mana pun).
    public override SizeF HitboxSize => new(SizeInTiles.Width * GameConfig.TileSize, SizeInTiles.Height * GameConfig.TileSize);

    /// <summary>Default: menghalangi jalan. HoeDirt menimpanya jadi false.</summary>
    // Menimpa IsSolid milik GameObject (defaultnya false) dengan true: benda statis umumnya
    // penghalang (kotak kirim, lampu, papan). Lalu turunan yang justru boleh diinjak menimpa LAGI
    // (HoeDirt, Forage, GrassTuft: `IsSolid => false`). Rantai default ini contoh nyata
    // polymorphism: satu panggilan `obj.IsSolid`, jawabannya beda per jenis (lihat
    // Entities/GameObject.cs — blok MATERI virtual/override).
    // [MATERI 4 — Polymorphism] `IsSolid` dipanggil lewat GameObject, tetapi jawabannya mengikuti override paling bawah (WorldObject true, HoeDirt false).
    public override bool IsSolid => true;

    /// <summary>Nama gambar. WAJIB diisi turunan.</summary>
    // Abstract member (kosakata: lihat Entities/GameObject.cs) — tidak ada gambar yang cocok untuk
    // SEMUA benda, jadi base class menolak menebak dan mewajibkan tiap turunan menuliskan sendiri.
    // Lupa override? Program tidak bisa di-compile, kesalahan ketangkap SEBELUM jalan.
    public abstract string SpriteKey { get; }

    // --- KONSEP: PROTECTED CONSTRUCTOR + CONSTRUCTOR CHAINING ---
    // (1) `protected` (teori: Entities/GameObject.cs — kosakata kunci) pada constructor: hanya
    //     TURUNAN yang boleh memanggilnya, sejalan dengan class-nya yang abstract. "Kamu tidak
    //     bisa membuat 'benda statis generik'; hanya jenis konkretnya."
    // (2) Setiap turunan wajib meneruskan tile-nya: `public HoeDirt(Point tile) : base(tile)`.
    //     Constructor anak selalu menjalankan constructor induk lebih dulu (constructor chaining).
    // (3) Isinya: simpan Tile, lalu PlaceAt(TileMap.TileToWorld(...)) — konversi nomor tile
    //     (kolom, baris) menjadi koordinat piksel dunia yang dipahami GameObject. Di sinilah
    //     "bahasa tile" lapisan ini dijalankan SEKALI untuk semua anak.
    protected WorldObject(Point tile)
    {
        Tile = tile;
        PlaceAt(TileMap.TileToWorld(tile.X, tile.Y));
    }

    /// <summary>Semua tile yang ditempati benda ini (untuk indeks di GameLocation).</summary>
    // --- KONSEP: ITERATOR METHOD (yield return) & IEnumerable<T> ---
    // (1) Apa itu: method yang bertindak seperti daftar — pemanggil bisa melakukan foreach di
    //     atasnya, padahal tidak ada List yang dibuat.
    // (2) Cara kerja: setiap `yield return` MENYERAH satu nilai lalu METHOD BERHENTI DI SITU dan
    //     dilanjutkan lagi ketika nilai berikutnya diminta (lazy/ondemand). Loop x (luas) di dalam
    //     loop y (tinggi) menghasilkan daftar tile { (Tile.X, Tile.Y), (Tile.X+1, Tile.Y), ... }
    //     sesuai SizeInTiles — 1 tile untuk benda kecil, 2 untuk ShippingBin, dst.
    // (3) Mengapa dipakai: tidak perlu alokasi List untuk data yang biasanya cuma 1-2 nilai, dan
    //     cocok untuk "urutan yang dihitung dari aturan".
    // (4) Penerapan: GameLocation.Add() melakukan `foreach (Point tile in worldObject.OccupiedTiles)`
    //     untuk mendaftarkan benda ke indeks per tile (GetObjectAt/IsTileFree), dan SaveSystem
    //     memakainya juga saat menaruh kembali benda hasil load save.
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `IEnumerable<Point>` berasal dari class library .NET; iterator `yield return` memenuhinya tanpa membuat List.
    public IEnumerable<Point> OccupiedTiles
    {
        get
        {
            for (int x = 0; x < SizeInTiles.Width; x++)
                for (int y = 0; y < SizeInTiles.Height; y++)
                    yield return new Point(Tile.X + x, Tile.Y + y);
        }
    }

    // Menimpa Draw abstract milik GameObject (yang di sana WAJIB dioverride): base class ini
    // sekaligus menyediakan satu-satunya implementasi gambar yang dibutuhkan hampir semua benda —
    // "gambar satu sprite sesuai SpriteKey di area SpriteBounds". Efeknya: HoeDirt, ShippingBin,
    // LampPost, dst. TIDAK menulis Draw sendiri (cukup mewarisi); hanya yang butuh lapisan ekstra
    // yang menimpa lagi (HoeDirt menambah gambar tanaman, BreakableScenery menambah getaran).
    // IAssetProvider = pemasok gambar (interface — teori: Interfaces/ActionContext.cs), supaya kode
    // ini tidak tergantung cara file sprite dibaca.
    // [MATERI 10 — Windform Pt 2.] `Graphics g` adalah kanvas GDI+; DrawSprite menulis piksel sprite ke kanvas itu setiap frame.
    public override void Draw(Graphics g, IAssetProvider assets)
    {
        assets.DrawSprite(g, SpriteKey, SpriteBounds);
    }
}
