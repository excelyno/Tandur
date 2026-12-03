// =====================================================================
// SUMMARY — Game.cs
// Jenis: class (implements IGameServices) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: JANTUNG game — membuat & memiliki hampir semua objek utama (pemain, lokasi, waktu,
//   database, semua menu), lalu menyalurkan Update/Draw tiap frame ke state yang sedang aktif (State pattern).
//   Juga titik pendaftaran "dunia baru vs lanjutkan save" dan tempat tidur/ganti hari diproses.
// Ketergantungan: memakai Renderer, Camera, InputManager, TimeManager, CropDatabase/FishDatabase/ItemRegistry/
//   NpcDatabase, Player, Farm/Town/FarmHouse/Forest (GameLocation), semua menu UI, SaveSystem, dan semua state
//   di Core/States/; dipakai oleh UI/GameForm.cs (pemilik Game: memanggil Update/Draw & mengisi Input), oleh
//   semua state, dan oleh objek dunia lewat interface IGameServices (Interfaces/IGameServices.cs).
// Materi PBO: komposisi (has-a) object-graph & dependency inversion / service locator via interface —
//   DUA konsep utama file ini (dijelaskan penuh di bawah); ditambah State pattern (penuh di
//   Core/States/GameState.cs), polymorphism, encapsulation, koleksi Dictionary/List, try/catch.
// Materi kuliah (referensi): 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.Core;

/// <summary>
/// Inti game: membuat dan memiliki semua objek utama, lalu menyerahkan Update/Draw ke state aktif.
/// Game juga mengimplementasikan IGameServices, supaya item/objek dunia bisa minta
/// "buat item", "tanggal hari ini", "tidur" tanpa mengenal kelas Game.
/// MVP 5: dunia bisa dibuat ulang (Main Baru / Lanjutkan dari simpanan), layar judul, widget umpan balik.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] Game MEMILIKI Player, lokasi, waktu, database, dan menu (has-a).
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `: IGameServices` = Game menandatangani kontrak interface untuk objek dunia.
// [MATERI 11 — Model, View, Controller] Game berperan sebagai Controller: mengatur Model (entity/data) dan meminta View menggambar.
public class Game : IGameServices
// ^^ ": IGameServices" = Game mengimplementasikan interface IGameServices (kontraknya ada di
// Interfaces/IGameServices.cs — daftar layanan yang boleh dipakai objek dunia).
//
// KONSEP UTAMA 1 — KOMPOSISI OBJECT-GRAPH:
//   Komposisi = hubungan "memiliki" (has-a): sebuah objek dibangun dari objek lain yang ia simpan sebagai
//   field/property. Game hampir tidak punya "bentuk" sendiri; ia mengoleksi hampir semua objek utama proyek:
//   Player, kebun/desa/rumah/hutan, kamera, input, waktu, semua database, semua menu, surat, quest, partikel
//   (lihat daftar property di bawah). Semua itu membentuk satu graf objek (object-graph) yang berakar di Game:
//   Game -> Player -> Inventory/Stamina/Wallet/..., Game -> Farm -> TileMap -> Crop/..., dst.
//   Kenapa dipusatkan di satu kelas? Supaya ada SATU titik masuk yang jelas: state dan sistem lain cukup
//   memanggil Game.Player, Game.Camera, Game.Time, dsb. Tanpa pemusatan ini, tiap sistem harus membuat atau
//   mencari sendiri objek-objek yang ia butuhkan — mudah dobel dibuat, kacau, dan sulit diuji.
//
// KONSEP UTAMA 2 — DEPENDENCY INVERSION / SERVICE LOCATOR (via interface IGameServices):
//   Objek dunia yang kecil (Seed, pintu, kasur, meja toko) butuh layanan global: "tanggal berapa sekarang?",
//   "buatkan item", "buka toko", "minta tidur". Kalau mereka menyimpan referensi langsung ke kelas Game yang
//   raksasa ini, semuanya terikat kuat pada Game (kopling tinggi, sulit diganti/diuji).
//   Solusinya (dependency inversion — "bergantung pada abstraksi, bukan pada kelas konkret"):
//   1) Interface IGameServices mendefinisikan DAFTAR LAYANAN yang boleh dipakai objek dunia.
//   2) Game mengimplementasikan interface itu (inilah ": IGameServices").
//   3) Game "menyuntikkan dirinya" ke objek dunia DALAM BENTUK interface — lihat AddLocation di bawah:
//      location.Services = this; dari situ semua objek dalam lokasi bisa meminta layanan (service locator:
//      satu pintu layanan), tanpa pernah tahu bahwa di baliknya ada kelas Game.
//   Contoh: kasur memanggil services.RequestSleep(), meja toko memanggil services.OpenShop() (ada di
//   IGameServices). Kalau konsep ini tidak dipakai, Seed/pintu harus menerima kelas Game utuh di mana-mana,
//   atau data musim/jam di-copy-paste ke setiap objek.
{
    private readonly Renderer _renderer;
    // Renderer: komponen yang menggambar peta + objek dunia ke layar (double buffering GDI+ — lihat Rendering/Renderer.cs).
    private readonly Lighting _lighting = new();     // MVP 4
    // Lighting/Vignette: gelap malam + bingkai gelap di tepi layar (murni efek tampilan).
    private readonly Vignette _vignette = new();     // MVP 4
    private readonly Random _rng = new();
    // Random: generator angka acak milik Game (mis. waktu & posisi riak ikan di SpawnFishRipples).
    // [MATERI 4 — Polymorphism] `_state` bertipe abstract GameState, tetapi perilakunya ditentukan objek state konkret (dynamic dispatch).
    private GameState _state;
    // State yang sedang aktif (State pattern — konsep penuh di Core/States/GameState.cs). Game hanya menyimpan
    // SATU referensi; mode bermain/toko/dialog/tidur adalah objek GameState berbeda yang saling digantikan
    // lewat ChangeState(). Semua Update/Draw game diteruskan ke state ini (polymorphism).

    // MVP 2: semua lokasi, dicari lewat nama (dipakai Warp)
    // Dictionary<kunci, nilai>: koleksi "kamus" pasangan nama->objek. Dipilih supaya GetLocation(nama) cepat
    // (pencarian hash O(1)) — tidak perlu menyisir List satu per satu.
    private readonly Dictionary<string, GameLocation> _locations = new();

    // MVP 5: nama lokasi untuk spanduk saat datang
    private static readonly Dictionary<string, (string Title, string Subtitle)> LocationBanners = new()
    {
        { Farm.LocationName, ("Kebun Kakek", "Ladang, sumur, dan kolam di tepi hutan") },
        { Town.LocationName, ("Desa Tandur", "Alun-alun, toko bibit & alat, dan dermaga sungai") },
        { Forest.LocationName, ("Hutan Tandur", "Kayu, batu, dan barang liar — pulih setiap hari") },
    };

    private bool _dayBannerPending;
    private float _rippleTimer;

    // Penghitung FPS
    private int _frameCount;
    private float _fpsTimer;

    // ---------- Objek utama ----------
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `{ get; private set; }` = luar hanya bisa membaca; pengubahan dijaga di dalam class.
    // SEMUA property di bawah = bagian komposisi object-graph: Game MEMILIKI objek-objek ini (has-a).
    // Pola yang dipakai: `{ get; }` (get-only: luar hanya boleh MEMBACA, tidak bisa mengganti objeknya) dan
    // `{ get; private set; }` (hanya kode dalam class Game yang boleh mengganti — dipakai saat dunia dibuat ulang).
    // `= null!` = operator null-forgiving: memberi tahu compiler "saya janji field ini tidak akan null".
    //   Dipakai untuk objek yang dibuat belakangan di CreateWorld() (Player, lokasi, Quests, Mail, ...) alih-
    //   alih di constructor. Aman karena constructor selalu memanggil CreateWorld(); kalau ada yang lolos,
    //   muncul NullReferenceException saat pertama dipakai (bug yang kelihatan, bukan gagal diam-diam).
    public InputManager Input { get; } = new();
    // Input: catatan keyboard/mouse. DIISI oleh GameForm (event WinForms), DIBACA game saat Update
    // (konsep event vs polling dijelaskan penuh di Core/InputManager.cs).
    public Camera Camera { get; } = new(GameConfig.ViewWidth, GameConfig.ViewHeight);
    // Camera: jendela pandangan ke dunia, ukuran 320x192 piksel logis dari GameConfig (lihat Core/Camera.cs).
    public TimeManager Time { get; private set; } = new();
    // Time: jam & kalender game (konsep tick di Systems/TimeManager.cs). Dibuat ulang tiap dunia baru
    // (itulah kenapa ada private set).
    public CropDatabase Crops { get; }
    public FishDatabase Fish { get; }
    // Database (Crops/Fish/Npcs): data dibaca dari file JSON saat game mulai (pola baca file: Data/JsonDataFile.cs).
    public LessonDatabase LessonData { get; }                    // minigame bercocok tanam
    public LessonBook Lessons { get; private set; } = null!;     // bintang pemain (dibuat ulang tiap dunia baru)
    public ItemRegistry Items { get; }
    // Items: "pabrik" item — Create("hoe") membuat objek item baru dari data; ikut diekspos lewat IGameServices.Items.
    public NpcDatabase Npcs { get; }                             // MVP 4
    public QuestLog Quests { get; private set; } = null!;        // MVP 4 (dibuat ulang tiap dunia baru)
    public MailSystem Mail { get; private set; } = null!;        // MVP 5
    public Player Player { get; private set; } = null!;
    // Pemain + 4 lokasi (Farm/Town/FarmHouse/Forest): semuanya turunan GameLocation, dimiliki & dicatat oleh Game.
    public Farm Farm { get; private set; } = null!;
    public Town Town { get; private set; } = null!;
    public FarmHouse FarmHouse { get; private set; } = null!;
    public Forest Forest { get; private set; } = null!;
    /// <summary>Seed dunia: bentuk hutan prosedural. Disimpan di save.json agar hutan sama saat dimuat.</summary>
    public int WorldSeed { get; private set; }
    public SeedShop SeedShop { get; }
    public GameLocation CurrentLocation { get; private set; } = null!;
    public IEnumerable<GameLocation> Locations => _locations.Values;
    public IAssetProvider Assets { get; }
    public SoundPlayer Sounds { get; } = new();

    // MVP 6: gambar tile dirender sekali per potongan peta (ChunkCache), bukan per frame
    private readonly Dictionary<string, ChunkCache> _chunkCaches = new();

    /// <summary>Cache potongan peta untuk lokasi ini. Menggambar tile jadi sangat murah.</summary>
    public ChunkCache ChunksFor(GameLocation location)
    {
        if (!_chunkCaches.TryGetValue(location.Name, out ChunkCache? cache))
        {
            cache = new ChunkCache(location.Map, (SpriteAssets)Assets);
            _chunkCaches[location.Name] = cache;
        }
        return cache;
    }
    public Hud Hud { get; }
    public ShopMenu ShopMenu { get; }
    public ShippingBinMenu ShippingBinMenu { get; }
    public CropLessonView CropLessonView { get; }
    public FishingView FishingView { get; } = new();
    public DialogueBox DialogueBox { get; }                      // MVP 4
    public JournalMenu Journal { get; }                          // MVP 4
    public ParticleSystem Particles { get; } = new();            // MVP 4
    public FloatingPopups Popups { get; } = new();               // MVP 5
    public InteractionPrompt Prompt { get; } = new();            // MVP 5
    public ToastQueue Toasts { get; } = new();
    public DebugOverlay Debug { get; } = new();
    public AdminSettings Admin { get; } = new();        // mode demo (presentasi)
    public AdminPanel AdminPanel { get; } = new();
    public int Fps { get; private set; }

    /// <summary>MVP 5: menu judul minta game ditutup.</summary>
    public bool ExitRequested { get; private set; }

    /// <summary>Mode yang sedang aktif (bermain, ganti hari, pindah lokasi, toko).</summary>
    public GameState CurrentState => _state;

    /// <summary>Dari IGameServices: tanggal hari ini.</summary>
    public GameDate Date => Time.Date;

    /// <summary>Dari IGameServices: jam sekarang (menit sejak 00:00).</summary>
    public int TimeOfDay => Time.TimeOfDay;

    // Konstruktor. IAssetProvider = interface pemasok sprite (diimplementasi SpriteAssets) — dikirim lewat
    // parameter constructor (dependency injection): Game tidak membuat sendiri sumber gambarnya.
    public Game(IAssetProvider assets)
    {
        Assets = assets;

        // 1. Data dari file
        // Database dibaca dari JSON di folder Content/Data (DataPath di bawah). ItemRegistry dibangun DARI
        // data Crops+Fish (komposisi antar database), SeedShop diberi Crops & Items.
        Crops = new CropDatabase(DataPath("crops.json"));
        Fish = new FishDatabase(DataPath("fish.json"));
        LessonData = new LessonDatabase(DataPath("lessons.json"), Crops);
        Items = new ItemRegistry(Crops, Fish);
        SeedShop = new SeedShop(Crops, Items);   // MVP 9: pemain di-bind saat CreateWorld
        Npcs = new NpcDatabase(DataPath("npcs.json"));

        // 2. Tampilan
        // Renderer diberi kamera dan FUNGSI ChunksFor (method group: method diserahkan sebagai nilai/delegate)
        // supaya renderer bisa meminta cache tile saat menggambar (lihat Rendering/Renderer.cs).
        _renderer = new Renderer(assets, Camera, ChunksFor);
        Hud = new Hud(assets);
        ShopMenu = new ShopMenu(assets);
        ShippingBinMenu = new ShippingBinMenu(assets);
        CropLessonView = new CropLessonView(assets);
        Journal = new JournalMenu(assets);
        DialogueBox = new DialogueBox(assets);

        // 3. Dunia untuk latar layar judul (kebun di pagi hari)
        CreateWorld();
        ChangeLocation(Farm, Farm.FrontOfDoorTile);

        // 4. MVP 5: mulai dari layar judul
        // `this` = Game itu sendiri, dikirim ke state sebagai IGameServices. State pertama = TitleState
        // (menu judul); Enter() dipanggil agar state menyiapkan dirinya (State pattern: Core/States/GameState.cs).
        _state = new TitleState(this);
        _state.Enter();
    }

    // AppContext.BaseDirectory = folder tempat .exe berjalan; Path.Combine menyusun path dengan pemisah yang
    // benar per OS. static + expression-bodied (=>) = bentuk ringkas method satu baris tanpa isi {}.
    private static string DataPath(string file) => Path.Combine(AppContext.BaseDirectory, GameConfig.DataFolder, file);

    // ---------- MVP 5: membuat dunia, main baru, lanjutkan ----------

    /// <summary>Buat semua yang berubah selama bermain dari nol: waktu, quest, surat, lokasi, pemain.</summary>
    // KONSEP UTAMA — DUNIA BARU vs LOAD SAVE (dijelaskan penuh di sini):
    //   CreateWorld() adalah "pabrik dunia": membuat ulang SEMUA yang berubah selama bermain (waktu, quest,
    //   surat, buku pelajaran, 4 lokasi, pemain) dari nol. Dua alur memakainya:
    //   - Main Baru (StartNewGame): CreateWorld() dengan seed acak -> dunia baru yang benar-benar kosong,
    //     lalu diberi barang awal dari kakek.
    //   - Lanjutkan (ContinueGame): baca file simpanan (SaveSystem.Read) -> CreateWorld(seedDariSave) -> dunia
    //     baru yang BENTUKNYA sama dengan saat disimpan (WorldSeed menentukan hutan prosedural) -> baru
    //     SaveSystem.Apply menimpa isinya dengan data simpanan (posisi pemain, uang, tanaman, ...).
    //   Jadi "load" TIDAK memulihkan objek-objek lama dari file; ia membuat dunia baru lalu MENGISI ULANG.
    //   Cara ini jauh lebih sederhana daripada serialisasi seluruh object-graph, dan tetap konsisten.
    //   int? = nullable int (parameter boleh tidak diisi; null berarti "pakai seed acak").
    private void CreateWorld(int? seed = null)
    {
        Time = new TimeManager();
        Quests = new QuestLog(DataPath("quests.json"));
        Quests.Validate(Npcs, Items);
        Mail = new MailSystem(DataPath("mail.json"));
        Lessons = new LessonBook();

        // ?? = null-coalescing operator: kalau seed null, pakai hasil NewWorldSeed() (acak, dijauhkan dari 0).
        WorldSeed = seed ?? NewWorldSeed();
        _locations.Clear();
        DisposeChunkCaches();   // peta bisa berubah (seed hutan baru): cache tile dari dunia lama tidak boleh dipakai
        Farm = new Farm();
        Town = new Town(SeedShop, Npcs);
        FarmHouse = new FarmHouse();
        Forest = new Forest(WorldSeed);
        AddLocation(Farm);
        AddLocation(Town);
        AddLocation(FarmHouse);
        AddLocation(Forest);

        // Pemain juga dibuat ulang tiap dunia baru (tidak ada "pindah tangan" antar dunia); SeedShop di-bind
        // ke pemain yang baru supaya etalase toko mengikuti levelnya.
        Player = new Player("Petani");
        SeedShop.BindPlayer(Player);   // MVP 9: etalase tas menyesuaikan level pemain
        CurrentLocation = FarmHouse;
        Particles.Clear();
        Popups.Clear();
        Prompt.Clear();
        Toasts.Clear();
        Hud.ResetGold();
    }

    /// <summary>Main Baru: dunia baru, barang awal, bangun di rumah, lalu surat Kakek.</summary>
    // Alur Main Baru: dunia baru -> barang awal -> bangun di rumah -> surat kakek masuk kotak pos ->
    // masuk mode bermain (PlayingState) -> tanda spanduk hari baru tertunda -> dialog perkenalan.
    public void StartNewGame()
    {
        CreateWorld();
        GiveStartingItems();
        ChangeLocation(FarmHouse, FarmHouse.WakeUpTile);   // MVP 3: hari pertama mulai di dalam rumah
        Mail.Deliver(Date);

        ChangeState(new PlayingState(this));
        _dayBannerPending = true;
        ShowIntro();
    }

    /// <summary>Lanjutkan: dunia baru lalu diisi dari file simpanan. False kalau tidak ada simpanan yang bisa dibaca.</summary>
    public bool ContinueGame()
    {
        // SaveData? = tipe nullable: Read() bisa mengembalikan null (file tidak ada / rusak) -> return false,
        // bukan crash. Pemanggil (layar judul) menanggapi dengan tidak membuka save.
        SaveData? data = SaveSystem.Read();
        if (data == null)
            return false;

        // Seed 0 = simpanan lama sebelum ada hutan: pakai seed default supaya bentuknya stabil
        // Ternary (?:): simpanan sangat lama tidak menyimpan seed (nilainya 0) -> pakai seed default supaya
        // bentuk hutan prosedural tetap stabil, bukan berubah acak tiap dimuat.
        CreateWorld(data.WorldSeed == 0 ? GameConfig.DefaultWorldSeed : data.WorldSeed);
        SaveSystem.Apply(this, data);
        Hud.ResetGold();
        ChangeState(new PlayingState(this));
        Hud.ShowBanner(Date.ToString(), "Selamat datang kembali!");
        return true;
    }

    /// <summary>Simpan sekarang. Gagal menulis file (disk penuh, dsb.) = pesan, bukan crash.</summary>
    public bool SaveGame()
    {
        try
        {
            SaveSystem.Save(this);
            Hud.ShowSaved();
            return true;
        }
        // try/catch dasar: lihat Program.cs. `when (...)` = exception filter: blok ini HANYA menangkap error
        // I/O / izin file (disk penuh, file terkunci); error jenis lain tetap naik ke atas, tidak disembunyikan.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Notify("Gagal menyimpan: " + e.Message, false);
            return false;
        }
    }

    /// <summary>Kembali ke layar judul (dari menu jeda).</summary>
    // Dunia yang sedang dimainkan DIBUANG (CreateWorld() dipanggil ulang untuk latar judul). Aman karena game
    // tersimpan otomatis setiap tidur (lihat EndDay).
    public void ReturnToTitle()
    {
        CreateWorld();
        ChangeLocation(Farm, Farm.FrontOfDoorTile);
        ChangeState(new TitleState(this));
    }

    public void RequestExit() => ExitRequested = true;

    /// <summary>MVP 4: surat kakek di hari pertama. Setelah dibaca, quest pertama mulai.</summary>
    private void ShowIntro()
    {
        string[] letter =
        {
            "Cucuku tersayang,",
            "Kalau kamu membaca surat ini, berarti kebunku sekarang milikmu.",
            "Dulu kebun ini yang paling subur di Desa Tandur. Sekarang penuh ranting dan batu karena aku sudah terlalu tua.",
            "Aku hanya tinggalkan cangkul tua dan sedikit bibit parsnip. Alatnya sudah uzur —",
            "beli penyiram, kapak, beliung, atau pancing di Toko Bu Sari di desa selatan. Tas lama ini",
            "juga makin sesak (tekan B untuk melihatnya); Bu Sari bisa menjahitnya jadi lebih besar.",
            "Temuilah Pak Darto, kepala desa, di alun-alun desa sebelah selatan. Ia sahabat lamaku.",
            "Oh ya, jangan lupa periksa kotak surat di depan rumah. Warga desa suka berkirim surat.",
            "Dan ingat: alat itu tidak abadi. Kalau hancur, beli yang baru. Rawat kebun ini baik-baik, ya.  - Kakek Wiryo",
        };
        ShowDialogue("Surat Kakek", letter, () =>
        {
            foreach (QuestData quest in Quests.StartAutomaticQuests())
                Notify($"Quest baru: {quest.Title} (J = jurnal)");
        });
    }

    private void GiveStartingItems()
    {
        // MVP 8: hanya cangkul tua warisan kakek. Alat lain dibeli di Toko Bu Sari (desa).
        Player.Inventory.TryAdd(Items.Create("hoe"));
        Player.Inventory.TryAdd(Items.Create("parsnip_seeds"), 15);
    }

    /// <summary>Ganti mode game (State pattern).</summary>
    // [MATERI 4 — Polymorphism] Satu tipe `GameState` bisa berisi PlayingState/ShopState/DialogueState; `next.Enter()` memanggil override yang tepat.
    public void ChangeState(GameState next)
    // Transisi state (State pattern): state lama dipanggil Exit() (membereskan diri), state baru masuk dan
    // Enter() (menyiapkan diri). SEMUA pergantian mode di game — buka toko, tidur, warp, dialog, minigame,
    // memancing — pada dasarnya hanya memanggil ChangeState(new XxxState(...)). Konsep lengkapnya:
    // Core/States/GameState.cs.
    {
        _state.Exit();
        _state = next;
        _state.Enter();
    }

    private void AddLocation(GameLocation location)
    {
        // location.Services = this: INILAH penyuntikan layanan (dependency inversion) yang dibahas di atas —
        // lokasi dan semua objek di dalamnya menerima Game DALAM BENTUK IGameServices, jadi bisa meminta
        // layanan global tanpa pernah mengenal kelas Game.
        location.Services = this;   // MVP 5: objek dunia bisa memunculkan efek sendiri
        _locations.Add(location.Name, location);
    }

    /// <summary>Seed acak untuk dunia baru (hindari 0 = tanda "belum ada seed" di simpanan lama).</summary>
    private static int NewWorldSeed() => Random.Shared.Next(1, int.MaxValue);

    /// <summary>Buang semua cache potongan peta (dipanggil saat dunia dibuat ulang).</summary>
    private void DisposeChunkCaches()
    {
        foreach (ChunkCache cache in _chunkCaches.Values)
            cache.Dispose();
        _chunkCaches.Clear();
    }

    /// <summary>Cari lokasi dari namanya. Nama salah = bug di kode, jadi langsung error.</summary>
    public GameLocation GetLocation(string name)
    {
        if (!_locations.ContainsKey(name))
            throw new InvalidOperationException($"Lokasi '{name}' tidak ada.");
        return _locations[name];
    }

    /// <summary>Dipanggil PlayingState tiap frame: kalau pemain menginjak warp, mulai pindah lokasi.</summary>
    public bool TryWarp()
    {
        Warp? warp = CurrentLocation.GetWarpAt(Player.TilePosition);
        if (warp == null)
            return false;

        ChangeState(new WarpState(this, warp));
        return true;
    }

    // ---------- Implementasi IGameServices (dipanggil objek dunia lewat location.Services) ----------
    // Pola isinya sama terus: bunyikan suara / siapkan data, lalu ChangeState ke mode yang sesuai. Kelas-kelas
    // kecil dunia (meja toko, kotak kirim, pintu rumah, pancingan) hanya mengenal method-method ini, bukan
    // kelas Game — itulah manfaat dependency inversion di atas.
    /// <summary>Dari IGameServices: dipanggil meja toko.</summary>
    public void OpenShop(Shop shop) { PlaySound("ui_open"); ChangeState(new ShopState(this, shop)); }

    /// <summary>Dari IGameServices: dipanggil kotak kirim.</summary>
    public void OpenShippingBin(ShippingBin bin) { PlaySound("ui_open"); ChangeState(new ShippingBinState(this, bin)); }

    /// <summary>Dari IGameServices: dipanggil pintu rumah. Sama seperti menginjak warp.</summary>
    public void WarpTo(string locationName, Point tile)
    {
        ChangeState(new WarpState(this, new Warp(Player.TilePosition, locationName, tile)));
    }

    /// <summary>Dari IGameServices: dipanggil pancing.</summary>
    public void StartFishing() => ChangeState(new FishingState(this));

    // ---------- Minigame bercocok tanam ----------

    /// <summary>Minigame panen. Pertama kali = pelajaran lengkap; sesudahnya versi cepat setiap panen.</summary>
    public bool RunHarvestLesson(Crop crop, Action apply)
    {
        CropLesson? lesson = LessonData.ForCrop(crop.Data.Id);
        return lesson != null && OpenLesson(lesson, crop.SpriteKey, apply);
    }

    /// <summary>Dari IGameServices: menangani hama dengan tanaman pemain apa adanya.</summary>
    public bool RunPestLesson(Crop crop, HazardKind pest, Action apply)
    {
        CropLesson? lesson = LessonData.ForPest(pest);
        return lesson != null && OpenLesson(lesson, crop.SpriteKey, apply);
    }

    private bool OpenLesson(CropLesson lesson, string plantSprite, Action apply)
    {
        bool quick = Lessons.HasSeen(lesson.Id);
        if (!quick)
            PlaySound("ui_open");
        ChangeState(new CropLessonState(this, lesson, plantSprite, apply, quick));
        return true;
    }

    /// <summary>Latihan dari Buku Tani: main lagi tanpa mengubah dunia. Hama memakai tanaman contoh.</summary>
    public void StartPracticeLesson(CropLesson lesson)
    {
        string cropId = lesson.IsEvent
            ? Crops.All.FirstOrDefault(crop => crop.Hazard == lesson.PestKind)?.Id ?? "kale"
            : lesson.CropId;
        ChangeState(new CropLessonState(this, lesson, $"crop_{cropId}_3", null, quick: false));
    }

    // ---------- MVP 4: dialog, pesan, efek ----------

    /// <summary>Dari IGameServices. Tanpa halaman = langsung onFinished.</summary>
    public void ShowDialogue(string speaker, IReadOnlyList<string> pages, Action? onFinished = null, string? portrait = null)
    {
        if (pages.Count == 0)
        {
            onFinished?.Invoke();
            return;
        }
        ChangeState(new DialogueState(this, speaker, pages, onFinished, portrait));
    }

    public void Notify(string message, bool success = true) => Toasts.Push(message, success);

    /// <summary>MVP 8: alat habis daya tahannya — hancur, keluar dari tas, suara + pesan.</summary>
    public void BreakTool(Tool tool)
    {
        // Pindahkan pilihan slot kalau alat yang hancur sedang dipegang
        int slot = Player.Inventory.Stacks
            .Select((stack, i) => (stack, i))
            .FirstOrDefault(x => ReferenceEquals(x.stack.Item, tool)).i;
        Player.Inventory.RemoveExact(tool);
        if (slot >= 0 && Player.Inventory.SelectedIndex == slot)
            Player.Inventory.Select(Math.Min(slot, Player.Inventory.Capacity - 1));

        PlaySound("wrong");
        Notify($"{tool.Name} hancur! Beli yang baru di toko Bu Sari.", false);
    }

    public void SpawnEffect(EffectKind kind, Vector2 worldPosition) => Particles.Emit(kind, worldPosition);

    // ---------- MVP 5: umpan balik ----------

    public void ShowPickup(Item item, int amount, Vector2 worldPosition) =>
        Popups.Add($"+{amount} {item.Name}", worldPosition, Color.White, item.SpriteKey);

    public void ShowFloatingText(string text, Vector2 worldPosition, Color color) => Popups.Add(text, worldPosition, color);

    public void ShakeCamera(float strength, float seconds) => Camera.Shake(strength, seconds);

    private float _freezeSeconds;

    /// <summary>Bekukan dunia sebentar (hit-stop). Gambar tetap jalan, hanya Update yang berhenti.</summary>
    public void Freeze(float seconds) => _freezeSeconds = Math.Max(_freezeSeconds, seconds);

    public void PlaySound(string name) => Sounds.PlayVaried(name);

    public void PassTime(int minutes) => Time.AddMinutes(minutes);

    /// <summary>
    /// Dipanggil PlayingState tiap frame: tanda quest warga, partikel, kunang-kunang,
    /// MVP 5: gelembung petunjuk, kursor tile, tembus pandang atap/pohon, teks melayang, riak ikan.
    /// </summary>
    public void UpdateWorldExtras(float deltaSeconds)
    {
        foreach (GameObject obj in CurrentLocation.Objects)
        {
            if (obj is Npc npc)
                npc.Marker = Quests.MarkerFor(npc.Data.Id, Player.Inventory);
        }

        bool fireflyTime = CurrentLocation.IsOutdoors && Time.TimeOfDay >= 19 * 60 + 30;
        Particles.Update(deltaSeconds, fireflyTime ? Camera.ViewArea : null);
        Popups.Update(deltaSeconds);
        _renderer.UpdateFades(CurrentLocation, Player, deltaSeconds);
        UpdatePrompt(deltaSeconds);
        SpawnFishRipples(deltaSeconds);
    }

    /// <summary>Cari benda di depan pemain yang bisa diperiksa, dan tile sasaran alat.</summary>
    private void UpdatePrompt(float deltaSeconds)
    {
        Point facing = Player.TargetTile;
        IInteractable? target = CurrentLocation.GetInteractableAt(facing);
        if (target != null && !target.CanInteract(Player))
            target = null;
        GameObject? targetObject = target as GameObject;
        Prompt.Update(deltaSeconds, targetObject == null ? null : target, targetObject, Player);

        Item? held = Player.Inventory.SelectedItem;
        if ((held is Tool && held is not FishingRod) || held is Seed)
        {
            WorldObject? there = CurrentLocation.GetObjectAt(facing);
            bool useful = there is HoeDirt || there is IBreakable || there is IWaterSource
                          || CurrentLocation.Map.GetTile(facing.X, facing.Y)?.Type is TileType.Dirt or TileType.Water;
            Prompt.SetCursor(facing, useful);
        }
        else
        {
            Prompt.SetCursor(null, false);
        }
    }

    /// <summary>Sesekali riak kecil muncul di air yang terlihat (tanda ada ikan).</summary>
    private void SpawnFishRipples(float deltaSeconds)
    {
        if (!CurrentLocation.IsOutdoors)
            return;
        _rippleTimer -= deltaSeconds;
        if (_rippleTimer > 0)
            return;
        _rippleTimer = 0.5f + (float)_rng.NextDouble() * 0.8f;

        RectangleF view = Camera.ViewArea;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector2 at = new(view.X + (float)_rng.NextDouble() * view.Width, view.Y + (float)_rng.NextDouble() * view.Height);
            Point tile = new(TileMap.WorldToTile(at.X), TileMap.WorldToTile(at.Y));
            if (CurrentLocation.Map.GetTile(tile.X, tile.Y)?.Type == TileType.Water)
            {
                Particles.Emit(EffectKind.Ripple, at);
                return;
            }
        }
    }

    // Buffer cahaya yang dipakai ulang tiap frame (hindari alokasi enumerator)
    private readonly List<Light> _lightBuffer = new(32);

    /// <summary>Semua cahaya di lokasi ini + cahaya kecil di sekitar pemain (supaya malam tidak gelap total).</summary>
    private List<Light> CollectLights()
    {
        _lightBuffer.Clear();
        foreach (GameObject obj in CurrentLocation.Objects)
        {
            if (obj is ILightSource source)
                foreach (Light light in source.GetLights())
                    _lightBuffer.Add(light);
        }
        foreach (Light light in Particles.GetLights())
            _lightBuffer.Add(light);

        _lightBuffer.Add(new Light(Player.Center, 44, Color.FromArgb(255, 230, 190), 0.35f));
        return _lightBuffer;
    }

    /// <summary>Memindahkan pemain ke tile tertentu di sebuah lokasi.</summary>
    public void ChangeLocation(GameLocation tujuan, Point tile)
    {
        CurrentLocation.Remove(Player);
        CurrentLocation = tujuan;
        Particles.Clear();
        Popups.Clear();
        Prompt.Clear();

        Player.PlaceAt(tujuan.GetPositionOnTile(Player, tile));
        tujuan.Add(Player);

        Camera.SnapTo(Player);
        Camera.ClampTo(tujuan.Map.PixelWidth, tujuan.Map.PixelHeight);

        // Atap & pohon langsung dalam keadaan yang benar (tidak memudar setelah datang)
        _renderer.UpdateFades(tujuan, Player, 10f);
    }

    /// <summary>MVP 5: dipanggil WarpState setelah tiba: spanduk nama tempat.</summary>
    public void AnnounceLocation()
    {
        if (LocationBanners.TryGetValue(CurrentLocation.Name, out var banner))
            Hud.ShowBanner(banner.Title, banner.Subtitle);
    }

    /// <summary>MVP 5: dipanggil PlayingState.Enter: spanduk hari baru yang tertunda (setelah ringkasan malam).</summary>
    public void OnPlayingResumed()
    {
        if (!_dayBannerPending)
            return;
        _dayBannerPending = false;
        Hud.ShowBanner(Date.ToString(), $"Tahun {Date.Year}");
    }

    // ---------- Tidur & ganti hari ----------

    /// <summary>Dari IGameServices: dipanggil kasur.</summary>
    public void RequestSleep() => RequestSleep(SleepReason.Normal);

    public void RequestSleep(SleepReason reason)
    {
        if (_state is DayEndState)
            return;   // sudah sedang tidur, abaikan
        ChangeState(new DayEndState(this, reason));
    }

    /// <summary>
    /// Proses malam hari. URUTAN PENTING:
    /// jual dulu -> ganti tanggal -> semua lokasi ganti hari -> energi pulih -> pemain bangun di samping kasur
    /// -> surat baru datang -> simpan otomatis (MVP 5).
    /// </summary>
    // Dipanggil TEPAT sekali oleh DayEndState saat malam diproses (lihat Core/States/DayEndState.cs).
    // Hasilnya objek DaySummary (Systems/DaySummary.cs) — wadah data yang digambar sebagai layar ringkasan malam.
    public DaySummary EndDay(SleepReason reason)
    {
        GameDate endedDate = Time.Date;

        // Energi saat bangun tergantung jam tidur (dihitung sebelum jam direset)
        float energyRatio = 1f;
        if (reason == SleepReason.PassedOut)
            energyRatio = GameConfig.PassedOutEnergyRatio;
        else if (Time.TimeOfDay >= TimeManager.MidnightMinutes)
            energyRatio = GameConfig.LateSleepEnergyRatio;

        // 1. Jual isi SEMUA kotak kirim (kotak di lokasi lain ikut otomatis)
        List<ShipmentLine> sold = ProcessAllShipments();

        // 2. Ganti tanggal
        Time.StartNextDay();

        // 3. Semua lokasi ganti hari: tanaman tumbuh (memakai musim BARU), tunggul pohon tumbuh lagi, barang liar
        foreach (GameLocation location in _locations.Values)
            location.OnNewDay(Time.Date);

        // 4. Energi pulih, warga boleh disapa & diberi hadiah lagi
        Player.Stamina.RestoreTo(energyRatio);
        Player.Relationships.OnNewDay();

        // 5. Bangun di samping kasur
        ChangeLocation(FarmHouse, FarmHouse.WakeUpTile);

        // 6. MVP 5: surat pagi, spanduk hari baru, simpan otomatis
        Mail.Deliver(Time.Date);
        _dayBannerPending = true;
        PlaySound("coin");
        SaveGame();

        return new DaySummary(endedDate, Time.Date, reason, sold, Player.Wallet.Gold, energyRatio);
    }

    /// <summary>
    /// Jual isi semua IShippingContainer di semua lokasi, lalu gabungkan baris laporan
    /// yang jenis barangnya sama (dua kotak berisi parsnip = satu baris di ringkasan malam).
    /// </summary>
    private List<ShipmentLine> ProcessAllShipments()
    {
        List<ShipmentLine> lines = new();
        foreach (GameLocation location in _locations.Values)
        {
            foreach (IShippingContainer bin in location.Objects.OfType<IShippingContainer>())
                lines.AddRange(bin.ProcessShipment(Player.Wallet));
        }

        return lines
            .GroupBy(line => line.ItemName)
            .Select(group => new ShipmentLine(group.Key, group.Sum(line => line.Quantity), group.Sum(line => line.Total)))
            .ToList();
    }

    // ---------- Loop ----------

    // GAME LOOP bagian UPDATE. SIAPA YANG MEMANGGIL: UI/GameForm.cs — satu Windows Timer tiap ±15,6 ms
    // (GameConfig.TimerInterval) memanggil _game.Update(deltaSeconds); deltaSeconds = lama frame terakhir
    // (dibatasi GameConfig.MaxDeltaSeconds supaya pemain tidak "teleport" saat jendela di-drag).
    // Urutan dalam satu frame: hitung FPS -> cek tombol debug -> update state aktif (kecuali sedang hit-stop)
    // -> update HUD -> update getaran kamera -> bersihkan catatan input frame ini (Input.EndFrame).
    public void Update(float deltaSeconds)
    {
        CountFps(deltaSeconds);

        // WasPressed = true HANYA pada frame tempat tombol itu BARU ditekan (bedakan dengan IsHeld = ditahan).
        // Konsep input event vs polling: Core/InputManager.cs.
        if (Input.WasPressed(Keys.F3))
            Debug.Toggle();

        // "Hit-stop": dunia membeku sepersekian detik di momen besar (ikan menggigit, tertangkap) biar terasa nendang
        if (_freezeSeconds > 0)
            _freezeSeconds -= deltaSeconds;
        else
            _state.Update(deltaSeconds);   // polimorfisme: bermain, ganti hari, menu, ...
        Hud.Update(deltaSeconds, Player);
        Camera.UpdateShake(deltaSeconds);

        // Input.EndFrame(): mengosongkan daftar "baru ditekan" — WAJIB di akhir frame supaya satu tekanan
        // tidak dihitung sebagai tekanan baru lagi di frame berikutnya (mekanismenya: Core/InputManager.cs).
        Input.EndFrame();
    }

    // GAME LOOP bagian DRAW. SIAPA YANG MEMANGGIL: UI/GameForm.cs pada event Paint (jendela minta digambar
    // ulang; hasil digambar ke back buffer lalu ditampilkan — double buffering, lihat Rendering/Renderer.cs).
    // Game hanya menyiapkan transformasi; APA yang digambar ditentukan state aktif (_state.Draw).
    public void Draw(Graphics g)
    {
        // Game digambar di ruang 960x576 (Scale=3); di sini diskalakan ke back buffer
        // sebenarnya (ViewWidth*RenderScale) supaya piksel selalu kelipatan bulat = tajam.
        GraphicsState state = g.Save();
        g.ScaleTransform(GameConfig.UiFactor, GameConfig.UiFactor);
        _state.Draw(g);
        g.Restore(state);
    }

    /// <summary>Kamera mengikuti pemain, lalu dibatasi ke tepi map.</summary>
    public void UpdateCamera(float deltaSeconds)
    // Dipanggil PlayingState tiap frame. Kamera mengikuti pemain dengan lerp lalu dijaga di dalam peta —
    // konsep transformasi kamera & koordinat world vs layar: Core/Camera.cs.
    {
        Camera.Follow(Player, deltaSeconds);
        Camera.ClampTo(CurrentLocation.Map.PixelWidth, CurrentLocation.Map.PixelHeight);
    }

    /// <summary>MVP 5: gambar dunia saja (latar layar judul): tanpa HUD.</summary>
    public void DrawWorldOnly(Graphics g)
    {
        _renderer.Render(g, CurrentLocation, Particles);
        _lighting.Draw(g, Camera, Time.TimeOfDay, CurrentLocation.IsOutdoors, CollectLights());
        _vignette.Draw(g);
    }

    /// <summary>Gambar dunia, cahaya, info debug (kalau F3), lalu HUD. Dipakai oleh semua state.</summary>
    public void DrawWorldAndHud(Graphics g, bool showToolbar = true)
    // Urutan lapisan gambar dari bawah ke atas: peta & objek dunia -> gelap malam (lighting) -> overlay di
    // atas gelap (petunjuk interaksi, teks melayang) -> vignette -> overlay debug (F3) -> HUD/toolbar ->
    // pelacak quest. Setiap state memanggil method ini (atau DrawWorldOnly) dari Draw()-nya.
    {
        _renderer.Render(g, CurrentLocation, Particles);
        _lighting.Draw(g, Camera, Time.TimeOfDay, CurrentLocation.IsOutdoors, CollectLights());   // MVP 4
        _renderer.RenderOverlays(g, CurrentLocation, showToolbar ? Prompt : null, Popups);      // di atas gelap malam
        _vignette.Draw(g);

        if (Debug.IsVisible)
            Debug.Draw(g, this);

        Hud.Draw(g, Player, Time, showToolbar, showToolbar ? HoveredToolbarSlot() : -1);
        if (showToolbar)
            Hud.DrawQuestTracker(g, Quests.Active.Select(q => (q.Title, Quests.ProgressText(q, Player.Inventory, Npcs, Items))));
    }

    /// <summary>Slot toolbar yang sedang ditunjuk mouse (-1 kalau tidak ada). Hanya slot yang tampil.</summary>
    private int HoveredToolbarSlot()
    {
        Point mouse = Input.MousePosition;
        int shown = Hud.VisibleSlots(Player.Inventory.Capacity);
        for (int i = 0; i < shown; i++)
        {
            if (Hud.ToolbarSlotRect(i, Player.Inventory.Capacity).Contains(mouse))
                return i;
        }
        return -1;
    }

    private void CountFps(float deltaSeconds)
    {
        _frameCount++;
        _fpsTimer += deltaSeconds;
        if (_fpsTimer >= 1f)
        {
            Fps = _frameCount;
            _frameCount = 0;
            _fpsTimer -= 1f;
        }
    }
}
