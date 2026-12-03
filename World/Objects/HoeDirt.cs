// =====================================================================
// SUMMARY — HoeDirt.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: JANTUNG SISTEM BERTANI. Satu objek HoeDirt = satu petak tanah yang sudah
//   dicangkul. Ia menyimpan tanaman (Crop), catatan air (IsWatered), dan hama, lalu menjalankan
//   siklus harinya: dicangkul → disiram → ditanami → tumbuh semalam (kalau KEMARIN disiram) →
//   panen (dengan minigame) → tanah kosong lagi.
// INTERFACE YANG DIIMPLEMENTASIKAN (teori interface lengkap: lihat Interfaces/ActionContext.cs):
//   - IInteractable → bisa diperiksa dengan X: panen, tangkap hama, atau bersihkan tanaman mati
//     (dijalankan GameLocation/Player saat pemain membidik tile ini).
//   - IDayUpdatable → punya OnNewDay(GameDate): dipanggil GameLocation.OnNewDay yang dipicu
//     Game.EndDay (Core/Game.cs, baris ~661) setiap pemain tidur — di sinilah tanaman tumbuh.
//   - ISaveable → ToSave(): kondisi petak (basah, tanaman, hama) ikut disimpan ke file save;
//     saat load, SavedObjectFactory membuat ulang HoeDirt lalu memanggil Restore().
//   (IInteractable juga dipegang ShippingBin, Door, Bed, Mailbox, Well, dst.; IDayUpdatable juga
//   dipegang TreeStump. Inheritance-nya: WorldObject → HoeDirt, lihat WorldObject.cs.)
// HUBUNGAN DENGAN Farming/Crop.cs (KOMPOSISI, has-a): HoeDirt MEMILIKI sebatang Crop di field
//   `Crop`. Crop (Farming/Crop.cs) mengurus data tanaman: berapa hari sudah tumbuh, apakah siap
//   panen, sprite per tahap, berbuah ulang atau tidak. Petak tanah dan tanaman adalah benda yang
//   berbeda — tanaman bisa "muncul" (Plant) dan "hilang" (panen/cabut) tanpa petaknya hilang.
// SIKLUS HARINYA (buktinya di kode):
//   1) Cangkul   : Items/Hoe.cs → `location.Add(new HoeDirt(target))` — petak baru lahir, kosong.
//   2) Siram     : Items/WateringCan.cs → `dirt.Water()` → IsWatered = true (sekali sehari; coba
//                  lagi = false), nama sprite berubah dry→wet.
//   3) Tanam     : Items/Seed.cs → `dirt.Plant(new Crop(Data))` → field Crop terisi.
//   4) Tidur     : Core/Game.EndDay → GameLocation.OnNewDay → OnNewDay() di file ini:
//                  Crop.AdvanceDay(IsWatered, season) — pertumbuhan memakai siraman KEMARIN,
//                  lalu IsWatered dikosongkan lagi (tanah kering), hama punya peluang datang.
//   5) Panen     : Interact() → minigame sesuai tanaman (services.RunHarvestLesson) → DoHarvest()
//                  → hasil masuk Inventory; tanaman berbuah ulang (Regrows) tetap hidup.
// Ketergantungan: memakai Crop (Farming/Crop.cs), Animator + Tween (Animation/), ActionResult &
//   ActionContext & IGameServices (Interfaces/), HazardInfo, GameConfig; dipakai oleh Items/Hoe,
//   Items/Seed, Items/WateringCan, Items/Pickaxe, SavedObjectFactory, AdminCommand.
// Materi PBO: komposisi (has-a), nullable reference, private set + encapsulation, exception vs
//   Try-pattern, polymorphism via interface, virtual/override, caching (sprite), bitmask,
//   LINQ GroupBy (di ShippingBin), Random.Shared, delegasi callback (minigame).
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>
/// Petak tanah yang sudah dicangkul. Bisa disiram, ditanami (punya Crop di dalamnya = komposisi),
/// dan dipanen. Setiap pagi tanamannya tumbuh kalau kemarin disiram.
///
/// Versi baru:
///   - Panen memakai minigame sesuai tanaman (lihat Content/Data/lessons.json).
///   - Hama bisa datang tiap pagi. Kalau dibiarkan 2 hari, panen berikutnya berkurang 1 buah.
///   - Tanaman berbuah ulang (tomat, kale, jagung, terong) tidak hilang setelah dipanen.
/// </summary>
public class HoeDirt : WorldObject, IInteractable, IDayUpdatable, ISaveable
{
    // --- KONSEP: KOMPOSISI (HAS-A) + PRIVATE SET (encapsulation) ---
    // (1) Komposisi: "HoeDirt HAS-A Crop" — sebuah objek memegang objek lain sebagai bagian dirinya.
    //     Dipilih BUKAN inheritance ("HoeDirt adalah Crop"? salah), karena tanaman sifatnya lepas-
//     pasang: bisa ditanam, dipanen, mati, diganti. Inheritance untuk "adalah sesuatu"
//     (ShippingBin adalah WorldObject); komposisi untuk "memiliki sesuatu". Konsep komposisi
//     yang sama: Player memiliki Inventory/Wallet/Stamina (Entities/Player.cs).
// (2) `Crop?` = nullable: sebelum ditanam, petak kosong → Crop bernilai null; compiler memaksa
//     pemeriksaan `Crop == null` sebelum dipakai (lihat pengecekan di Interact/OnNewDay).
// (3) `{ get; private set; }` = siapa pun boleh MEMBACA, hanya kelas ini sendiri boleh MENGUBAH.
//     Perubahan harus lewat method bernama jelas (Plant/Water/Restore), bukan ditabrak dari luar —
//     inti encapsulation (contoh penuh: Entities/Components/Stamina.cs & Wallet.cs).
    public Crop? Crop { get; private set; }

    // Status air hari ini. Dijadikan true oleh Water() (dipanggil WateringCan), direset oleh
    // OnNewDay() tiap pagi. Pertumbuhan memakai nilai KEMARIN: lihat OnNewDay di bawah.
    public bool IsWatered { get; private set; }

    /// <summary>Hama yang sedang ada di tanaman ini (None = sehat).</summary>
    public HazardKind Hazard { get; private set; }

    /// <summary>Sudah berapa pagi hama ini dibiarkan.</summary>
    public int HazardDays { get; private set; }

    /// <summary>Sudah kena hukuman: panen berikutnya berkurang 1 buah.</summary>
    public bool Penalty { get; private set; }

    // Computed property (properti hitungan — tidak menyimpan data): jawaban dibaca dari Crop/Hazard.
    // Dipakai tempat lain untuk cek cepat, mis. Items/Pickaxe.cs (`!dirt.HasCrop`).
    public bool HasCrop => Crop != null;
    public bool HasHazard => Hazard != HazardKind.None;

    // Constructor chaining: meneruskan tile ke WorldObject (teori: lihat WorldObject.cs —
    // protected WorldObject(Point tile) yang mengubah tile menjadi posisi piksel).
    public HoeDirt(Point tile) : base(tile)
    {
    }

    // Menimpa default `true` milik WorldObject: tanah dicangkul JUSTRU boleh diinjak/dilewati.
    public override bool IsSolid => false;   // bisa diinjak

    /// <summary>Tanah selalu digambar paling bawah (di bawah pemain), apa pun posisinya.</summary>
    // Menimpa DrawOrder milik GameObject (`(int)Bounds.Bottom` — painter's algorithm). int.MinValue
    // = angka sekecil mungkin, jadi tanah PASTI digambar paling awal (paling bawah layar), ditambah
    // Tile.Y supaya antar-petak tanah sendiri tetap urut ke bawah layar. Tanpa ini, petak tanah
    // bisa menutupi kaki pemain yang berdiri di atasnya.
    public override int DrawOrder => int.MinValue + Tile.Y;

    /// <summary>
    /// Contoh "hoedirt_dry_5". Angka = tetangga HoeDirt mana saja yang ada (atas=1, kanan=2, bawah=4, kiri=8),
    /// supaya petak yang bersebelahan tergambar menyambung jadi satu bedeng, bukan kotak-kotak terpisah.
    /// MVP 6: string di-cache; dihitung ulang hanya ketika disiram / tetangga berubah (bukan tiap frame).
    /// </summary>
    public override string SpriteKey
    {
        get
        {
            if (_spriteKey == null)
                _spriteKey = $"hoedirt_{(IsWatered ? "wet" : "dry")}_{NeighborMask()}";
            return _spriteKey;
        }
    }

    private string? _spriteKey;

    /// <summary>Panggil ini ketika tanah berubah keadaan (disiram, tetangga dicangkul) supaya nama gambar dihitung ulang.</summary>
    public void InvalidateSprite() => _spriteKey = null;

    private int NeighborMask()
    {
        int mask = 0;
        if (HasHoeDirtAt(0, -1)) mask += 1;
        if (HasHoeDirtAt(1, 0)) mask += 2;
        if (HasHoeDirtAt(0, 1)) mask += 4;
        if (HasHoeDirtAt(-1, 0)) mask += 8;
        return mask;
    }

    private bool HasHoeDirtAt(int dx, int dy) =>
        Location?.GetObjectAt(new Point(Tile.X + dx, Tile.Y + dy)) is HoeDirt;

    public void Plant(Crop crop)
    {
        if (HasCrop)
            throw new InvalidOperationException("Sudah ada tanaman.");   // Seed sudah cek duluan
        Crop = crop;
        _plant.Play(new PopTween(0.5f, 0.4f));   // tunas muncul
    }

    /// <summary>Siram. False kalau sudah disiram hari ini.</summary>
    public bool Water()
    {
        if (IsWatered)
            return false;
        IsWatered = true;
        InvalidateSprite();
        _plant.Play(new WiggleTween());   // tanaman bergoyang senang
        _plant.Play(new HopTween(2f));
        return true;
    }

    // ---------- Animasi tanaman ----------

    /// <summary>Animasi tanaman di petak ini (tumbuh, disiram, dipanen). KOMPOSISI.</summary>
    private readonly Animator _plant = new();

    /// <summary>Tanaman tumbuh semalam: diputar "pop" saat petak ini pertama kali di-update pagi ini.</summary>
    private bool _grewOvernight;

    public override void Update(float deltaSeconds)
    {
        if (_grewOvernight)
        {
            _grewOvernight = false;
            _plant.Play(new PopTween(0.45f, 0.5f));
            Location?.Services?.SpawnEffect(EffectKind.Sparkle, Center);
        }
        _plant.Update(deltaSeconds);
    }

    public override void Draw(Graphics g, IAssetProvider assets)
    {
        base.Draw(g, assets);                                 // gambar tanah
        if (Crop == null)
            return;

        float seconds = Environment.TickCount64 / 1000f;
        float windDegrees = Crop.IsDead ? 0f : MathF.Sin(seconds * 1.6f + Tile.X * 0.7f + Tile.Y * 0.3f) * 2.5f;
        float ripeLift = Crop.IsReady ? (MathF.Sin(seconds * 4f + Tile.X) + 1f) * 0.8f : 0f;   // buah matang naik-turun
        _plant.Draw(g, assets, Crop.SpriteKey, SpriteBounds, windDegrees, ripeLift);

        if (Crop.IsReady)
            DrawRipeGlint(g, seconds);
        DrawHazard(g, assets);
    }

    /// <summary>Kilau kecil berkedip di tanaman matang, supaya anak mudah melihat "ini siap panen".</summary>
    private void DrawRipeGlint(Graphics g, float seconds)
    {
        float cycle = (seconds + Tile.X * 0.37f + Tile.Y * 0.61f) % 2.5f;   // tiap tanaman berkedip di waktu berbeda
        if (cycle > 0.4f)
            return;

        float size = MathF.Sin(cycle / 0.4f * MathF.PI) * 3f;
        RectangleF bounds = SpriteBounds;
        float x = bounds.X + 11, y = bounds.Y + 6;
        using Pen glint = new(Color.FromArgb(230, 255, 255, 220), 0.8f);
        g.DrawLine(glint, x - size, y, x + size, y);
        g.DrawLine(glint, x, y - size, x, y + size);
    }

    /// <summary>Tanda hama: sprite hama kecil di atas tanaman + titik merah kalau hasil sudah berkurang.</summary>
    private void DrawHazard(Graphics g, IAssetProvider assets)
    {
        if (!HasHazard)
            return;

        RectangleF bounds = SpriteBounds;
        float bob = MathF.Sin(Environment.TickCount64 / 260f + Tile.X) * 1.2f;

        // Sprite hama (dibuat Tools/generate_assets.py): 12x10 piksel, x3 skala
        var pestRect = new RectangleF(bounds.X + 2, bounds.Y - 5 + bob, 12, 10);
        assets.DrawSprite(g, "pest_" + Hazard.ToString().ToLowerInvariant(), pestRect);

        if (Penalty)
        {
            using SolidBrush red = new(Color.FromArgb(235, 210, 60, 50));
            g.FillEllipse(red, bounds.Right - 7, bounds.Y - 3 + bob, 9, 9);
            using Pen ring = new(Color.FromArgb(230, 255, 240, 235), 1);
            g.DrawEllipse(ring, bounds.Right - 7, bounds.Y - 3 + bob, 9, 9);
        }
    }

    // ---------- MVP 5: simpan & muat ----------

    public ObjectSave ToSave()
    {
        ObjectSave save = new("hoedirt", Tile, Crop?.Data.Id ?? "");
        save.Data["watered"] = IsWatered ? 1 : 0;
        save.Data["hazard"] = (int)Hazard;
        save.Data["hazardDays"] = HazardDays;
        save.Data["penalty"] = Penalty ? 1 : 0;
        if (Crop != null)
        {
            save.Data["days"] = Crop.DaysGrown;
            save.Data["dead"] = Crop.IsDead ? 1 : 0;
        }
        return save;
    }

    /// <summary>Kembalikan keadaan dari file simpanan.</summary>
    public void Restore(bool watered, Crop? crop, HazardKind hazard = HazardKind.None,
                        int hazardDays = 0, bool penalty = false)
    {
        IsWatered = watered;
        Crop = crop;
        Hazard = hazard;
        HazardDays = hazardDays;
        Penalty = penalty;
    }

    // ---------- IInteractable: tangkap hama / panen ----------

    public bool CanInteract(Player player) =>
        Crop != null && (HasHazard || Crop.IsReady || Crop.IsDead);

    public string InteractLabel(Player player)
    {
        if (Crop is { IsDead: true }) return "Bersihkan";
        if (HasHazard) return $"Tangkap {HazardInfo.Name(Hazard)}";
        return Penalty ? "Panen (hasil -1)" : "Panen";
    }

    public ActionResult Interact(ActionContext context)
    {
        if (Crop == null)
            return ActionResult.None();

        if (Crop.IsDead)
        {
            Crop = null;
            return ActionResult.Ok("Tanaman mati dibersihkan.");
        }

        IGameServices services = context.Services;

        // 1. Hama harus ditangani dulu (event, selalu muncul)
        if (HasHazard)
        {
            if (services.RunPestLesson(Crop, Hazard, () => ClearHazard(context)))
                return ActionResult.Defer();
            ClearHazard(context);
            return ActionResult.None();
        }

        if (!Crop.IsReady)
            return ActionResult.Fail("Belum siap dipanen.");

        // 2. Panen: gerakan sesuai tanaman (cabut, potong, petik...), lalu hasil masuk tas
        Item produce = services.Items.Create(Crop.Data.Id);
        int amount = HarvestAmount(services);
        if (amount > 0 && !context.User.Inventory.CanFit(produce, amount))
            return ActionResult.Fail("Tas penuh!");

        if (services.RunHarvestLesson(Crop, () => DoHarvest(context, produce, amount)))
            return ActionResult.Defer();

        DoHarvest(context, produce, amount);
        return ActionResult.None();
    }

    /// <summary>1 buah + bonus tingkat (Muda ke atas) - 1 kalau hama dibiarkan.</summary>
    private int HarvestAmount(IGameServices services)
    {
        int bonus = services.Lessons.Grade >= 2 ? 1 : 0;
        int penalty = Penalty ? 1 : 0;
        return Math.Max(0, 1 + bonus - penalty);
    }

    private void ClearHazard(ActionContext context)
    {
        HazardKind handled = Hazard;
        Hazard = HazardKind.None;
        HazardDays = 0;
        context.Services.SpawnEffect(EffectKind.Leaves, Center);
        context.Services.PlaySound("good");
        context.Services.Notify($"{HazardInfo.Name(handled)} sudah ditangani.", true);
    }

    /// <summary>Bagian yang benar-benar mengubah dunia. Dipanggil setelah minigame selesai.</summary>
    private void DoHarvest(ActionContext context, Item produce, int amount)
    {
        if (Crop == null)
            return;

        bool penalized = Penalty;
        Penalty = false;

        if (amount > 0)
        {
            int left = context.User.Inventory.TryAdd(produce, amount);
            int got = amount - left;
            if (got > 0)
            {
                context.Services.ShowPickup(produce, got, new Vector2(Center.X, Position.Y));
                context.Services.PlaySound("harvest");
            }
            if (left > 0)
                context.Services.Notify("Tas penuh, sebagian hasil tertinggal.", false);
            else if (got > 1)
            {
                context.Services.Notify($"Panen {got} buah sekaligus!", true);
                context.Services.PlaySound("coin");
            }
        }

        if (penalized)
            context.Services.Notify(amount > 0
                ? "Hasil berkurang 1 karena hama dibiarkan."
                : "Semua hasil habis dimakan hama. Rawat lagi, ya.", false);

        context.Services.SpawnEffect(EffectKind.Leaves, Center);

        if (Crop == null)
            return;

        // Tanaman berbuah ulang tetap hidup; yang sekali panen langsung hilang
        if (Crop.Data.Regrows)
        {
            Crop.AfterHarvest();
            _plant.Play(new WiggleTween(14f, 0.6f));
        }
        else
            Crop = null;
    }

    // ---------- Dipakai panel admin & pagi hari ----------

    /// <summary>Hama datang ke tanaman ini (kalau tanamannya punya hama dan sudah tumbuh). True kalau berhasil.</summary>
    public bool TryStartPest()
    {
        if (Crop == null || Crop.IsDead || HasHazard || Crop.DaysGrown < 1 || Crop.Data.Hazard == HazardKind.None)
            return false;

        Hazard = Crop.Data.Hazard;
        HazardDays = 0;
        Location?.Services?.Notify(
            $"Ada {HazardInfo.Name(Hazard)} di ladang! Tekan X di tanaman untuk menanganinya.", false);
        return true;
    }

    /// <summary>
    /// Admin: tumbuh 1 hari SEKARANG, tapi tetap butuh air (pelajarannya sama: tanaman perlu disiram).
    /// Tanah tetap basah. True kalau tanamannya benar-benar bertambah besar.
    /// </summary>
    public bool GrowNow(Season season)
    {
        if (Crop == null || Crop.IsDead || Crop.IsReady || !IsWatered)
            return false;

        Crop.AdvanceDay(true, season);
        _plant.Play(new PopTween(0.4f, 0.45f));
        return true;
    }

    // ---------- IDayUpdatable: tumbuh tiap pagi ----------

    public void OnNewDay(GameDate newDate)
    {
        if (Crop != null && !Crop.IsDead)
        {
            int stageBefore = Crop.Stage;
            Crop.AdvanceDay(IsWatered, newDate.Season);   // tumbuh berdasarkan siraman KEMARIN
            _grewOvernight = Crop.Stage != stageBefore;

            if (HasHazard)
            {
                HazardDays++;
                if (HazardDays >= GameConfig.PestPenaltyDays && !Penalty)
                {
                    Penalty = true;
                    Location?.Services?.Notify(
                        $"{HazardInfo.Name(Hazard)} dibiarkan {HazardDays} hari: panen berikutnya berkurang 1 buah.", false);
                }
            }
            else if (Random.Shared.Next(100) < GameConfig.PestChancePercent)
            {
                TryStartPest();
            }
        }

        IsWatered = false;                              // lalu tanah kering lagi
        InvalidateSprite();
    }
}
