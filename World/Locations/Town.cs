// =====================================================================
// SUMMARY — Town.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: lokasi Desa Tandur — alun-alun berair mancur, toko bibit
//   dengan penjual (Bu Sari), rumah-rumah berpintu terkunci, dermaga Raka, lampu,
//   bangku, warp ke Farm, dan barang liar di padang seberang sungai.
// Ketergantungan: mewarisi GameLocation; memakai Building/Npc/ShopCounter/Fountain/
//   Bench/LockedDoor/Sign/LampPost (World/Objects/, Entities/), Shop & NpcDatabase
//   (Shops/, Data/); warp merujuk Farm.FromTownTile; dibuat oleh Core/Game.cs.
// Materi PBO: inheritance lokasi, override, komposisi objek & NPC, static readonly
//   koordinat lintas lokasi, dependency injection parameter constructor.
// =====================================================================
namespace FarmGame.World.Locations;

/// <summary>
/// Desa Tandur (MVP 5: digambar ulang, 52x40 tile).
/// Jalan dari kebun turun ke alun-alun batu dengan air mancur dan bangku. Di utara alun-alun ada toko bibit
/// (Bu Sari berjaga di lapak depan toko), rumah Pak Darto, dan rumah bata kecil. Di selatan, sungai lebar
/// dengan jembatan dan dermaga tempat Raka memancing. Di seberang sungai: padang tempat barang liar tumbuh.
/// Koordinat bangunan di sini HARUS sama dengan huruf B di town.txt (dicek oleh AddBuilding).
/// </summary>
// Pola inheritance sama dengan Farm (konsep induk: World/GameLocation.cs, contoh:
// World/Locations/Farm.cs): mewarisi semua perilaku lokasi, muat town.txt lewat
// base(), lalu isi khas desa. Bedanya Town butuh PARAMETER constructor (toko &
// database NPC) — datanya disiapkan Game lebih dulu lalu "disuntikkan" ke sini
// (dependency injection sederhana; pola besar: Core/Game.cs).
public class Town : GameLocation
{
    public const string LocationName = "Town";

    // Gerbang utara: Town dan Farm SALING merujuk konstanta tile satu sama lain
    // (di sini Farm.FromTownTile, di Farm.cs Town.FromFarmTile) agar pintu
    // keluar/masuk selalu berpasangan. Lihat juga World/Warp.cs.
    public static readonly Point ToFarmTile = new(26, 0);     // ujung jalan di tepi atas
    public static readonly Point FromFarmTile = new(26, 1);   // berdiri di sini saat datang dari kebun

    // private static readonly: koordinat internal desa (tidak dirujuk lokasi lain).
    private static readonly Point ShopTile = new(15, 7);          // toko 8x4 tile
    private static readonly Point CounterTile = new(17, 12);      // lapak 4 tile di depan toko
    private static readonly Point ShopkeeperTile = new(18, 11);   // Bu Sari berdiri di antara tile 18 dan 19
    private static readonly Point RakaTile = new(38, 29);         // ujung dermaga

    // Array koordinat + foreach saat constructor = cara ringkas memasang banyak
    // objek serupa (8 lampu) tanpa menulis 8 baris Add.
    private static readonly Point[] LampTiles =
    {
        new(25, 12), new(27, 12),   // gerbang alun-alun dari utara
        new(12, 13), new(40, 13),   // pojok atas alun-alun
        new(10, 23), new(42, 23),   // pojok bawah alun-alun
        new(25, 24), new(27, 24),   // jalan ke jembatan
    };

    private static readonly Point[] BenchTiles = { new(21, 15), new(30, 15), new(21, 21), new(30, 21) };

    private static readonly Rectangle ForageArea = new(3, 32, 46, 4);   // padang di seberang sungai
    private const int MaxForage = 5;
    private readonly Random _forageRng = new();

    // Parameter toko & database NPC datang dari Game (injeksi dependensi); base()
    // tetap membaca town.txt seperti lokasi lain.
    public Town(Shop seedShop, NpcDatabase npcs) : base(LocationName, "town.txt")
    {
        // Bangunan dan pintunya
        // Koordinat WAJIB cocok huruf 'B' di town.txt; AddBuilding (milik induk)
        // melempar MapFormatException kalau tidak cocok.
        AddBuilding(Building.Shop(ShopTile));
        AddBuilding(Building.BlueHouse(new Point(30, 6)));
        AddBuilding(Building.RedHouse(new Point(41, 7)));
        AddBuilding(Building.RedHouse(new Point(4, 15)));
        Add(new LockedDoor(new Point(33, 9), "Rumah Pak Darto. Ia sedang jalan-jalan di alun-alun."));
        Add(new LockedDoor(new Point(43, 10), "Rumah Raka. Pasti ia sedang memancing di dermaga."));
        Add(new LockedDoor(new Point(6, 18), "Rumahnya kosong. Ada tulisan: \"Dijual. Tanya Pak Darto.\""));

        // Lapak toko: penjual berdiri di belakang meja; quest-nya lewat meja
        // npcs.Get("sari") = ambil data NPC (dari JSON via NpcDatabase) lalu dibungkus
        // objek Npc; penjual & meja toko saling terhubung lewat ShopCounter.
        Npc shopkeeper = CreateShopkeeper(npcs.Get("sari"));
        Add(shopkeeper);
        Add(new ShopCounter(CounterTile, 4, seedShop, shopkeeper));
        Add(new Decoration(new Point(23, 9), "barrel", new Size(1, 1), extraHeight: 4, collision: new RectangleF(2, 4, 12, 11)));
        Add(new Decoration(new Point(23, 10), "crate", new Size(1, 1), extraHeight: 2, collision: new RectangleF(1, 3, 14, 12)));
        Add(new Decoration(new Point(14, 10), "crate", new Size(1, 1), extraHeight: 2, collision: new RectangleF(1, 3, 14, 12)));
        Add(new Decoration(new Point(14, 9), "barrel", new Size(1, 1), extraHeight: 4, collision: new RectangleF(2, 4, 12, 11)));

        // Alun-alun
        Add(new Fountain(new Point(25, 17)));
        foreach (Point tile in BenchTiles)
            Add(new Bench(tile));
        Add(new NoticeBoard(new Point(23, 12)));

        // Warga lain
        Add(CreateVillager(npcs.Get("darto")));
        Npc raka = new(npcs.Get("raka"), facing: Direction.Down);   // menghadap sungai
        raka.PlaceAt(GetPositionOnTile(raka, RakaTile));
        Add(raka);

        // Papan petunjuk
        Add(new Sign(new Point(27, 5), "Utara: Kebunmu. Selatan: Alun-alun Desa Tandur."));
        Add(new Sign(new Point(14, 12), $"{seedShop.Name} {seedShop.OwnerName}. Buka {seedShop.HoursText}."));
        Add(new Sign(new Point(37, 27), "Dermaga Sungai Tandur. Katanya ada ikan besar di sini..."));

        foreach (Point tile in LampTiles)
            Add(new LampPost(tile));

        AddWarp(ToFarmTile, Farm.LocationName, Farm.FromTownTile);
        AddButterflies(3, seed: 11);
        int size = GameConfig.TileSize;
        AddBirds(5, new RectangleF(13 * size, 14 * size, 26 * size, 8 * size), seed: 9);

        for (int i = 0; i < 3; i++)
            SpawnForage();
    }

    // Desa = luar ruangan (mengisi anggota abstract induk).
    public override bool IsOutdoors => true;

    // Sama seperti Farm (World/Locations/Farm.cs): base dulu — semua objek
    // IDayUpdatable diberi tahu — lalu tumbuhkan forage khas desa.
    public override void OnNewDay(GameDate newDate)
    {
        base.OnNewDay(newDate);
        SpawnForage();
    }

    private void SpawnForage()
    {
        if (Objects.OfType<Forage>().Count() >= MaxForage)
            return;
        Point? tile = FindFreeGrassTile(ForageArea, _forageRng);
        if (tile != null)
            Add(new Forage(tile.Value, Forage.ItemIds[_forageRng.Next(Forage.ItemIds.Length)]));
    }

    /// <summary>Penjual berdiri di belakang meja, tepat di tengah (antara 2 tile).</summary>
    // private helper: rakit NPC lalu posisikan tepat di tengah tile (di belakang meja).
    private Npc CreateShopkeeper(NpcData data)
    {
        Npc shopkeeper = new(data);
        Vector2 onTile = GetPositionOnTile(shopkeeper, ShopkeeperTile);
        shopkeeper.PlaceAt(onTile + new Vector2(GameConfig.TileSize / 2f, 0));
        return shopkeeper;
    }

    /// <summary>Warga yang jalan-jalan di alun-alun.</summary>
    // NPC dengan area jalan (plaza) = warga yang berkeliaran di alun-alun.
    private Npc CreateVillager(NpcData data)
    {
        int size = GameConfig.TileSize;
        RectangleF plaza = new(13 * size, 14 * size, 27 * size, 9 * size);   // alun-alun (tile 13..39, 14..22)

        Npc villager = new(data, plaza);
        villager.PlaceAt(GetPositionOnTile(villager, new Point(17, 19)));
        return villager;
    }
}
