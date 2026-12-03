// =====================================================================
// SUMMARY — Player.cs  (FILE KUNCI: analisis khusus player)
// Jenis: class, turunan Character — ujung rantai pewarisan GameObject → Character → Player
// Peran dalam proyek: karakter yang dikendalikan pemain. Menerima "niat gerak" (bukan input
//   mentah) dari PlayingState, mengeksekusinya di Update(), mengurus gerak/lari, aksi alat
//   (cangkul, siram, tanam, pancing), makan, animasi ayunan, dan menyimpan data pemain:
//   Inventory, Wallet, Stamina, Relationships.
// Ketergantungan: komposisi Inventory (Items/), Wallet & Stamina (Entities/Components/),
//   Relationships (Social/); memakai IUsable/IEdible/IInteractable, ActionContext, ActionResult
//   (Interfaces/), Animator + tween Squash/Lean/Hop (Animation/), HeldItem (Rendering/),
//   GameConfig, IGameServices. Dipakai oleh: Core/States/PlayingState.cs (pemberi niat & perintah),
//   FishingState (LockPose saat memancing), Npc (membaca Inventory/Relationships),
//   SaveSystem (simpan/muat), QuestLog (hadiah → Wallet), Hud & DebugOverlay (tampilan).
// Materi PBO: inheritance 2 tingkat, komposisi (has-a), polymorphism via interface
//   (IUsable/IEdible/IInteractable), encapsulation, intent vs input (pemisahan tanggung jawab),
//   state animasi aksi (3 babak ayunan), cooldown, override + base.Draw.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Entities;

/// <summary>
/// Karakter yang dikendalikan pemain.
/// Player TIDAK membaca keyboard sendiri. PlayingState memberinya "niat gerak" dan perintah aksi.
/// MVP 1: punya tas, dompet, dan energi (KOMPOSISI: dirakit dari objek lain, bukan diwariskan).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Player mewarisi Character; rantainya GameObject → Character → Player.
// [MATERI 11 — Model, View, Controller] Player adalah Model: menyimpan data & perilaku; PlayingState-lah Controller yang memberinya niat.
public class Player : Character
// --- KONSEP: INTENT vs INPUT (pemisahan tanggung jawab — kunci arsitektur file ini) ---
// Player TIDAK menyentuh keyboard/mouse sama sekali. Alur sebenarnya:
//   Keyboard/mouse → InputManager (Core/InputManager.cs) → PlayingState (Core/States/PlayingState.cs)
//   → Player.SetMovementIntent(arah, lari) / UseSelectedItem() / Interact() → Player.Update().
// Kenapa tidak Player membaca input sendiri?
//   (1) Lepas kaitan: Player bisa digerakkan/dihentikan dari kode mana pun tanpa keyboard —
//       semua state lain (JournalState, ShopState, DialogueState, dst.) memanggil
//       SetMovementIntent(Vector2.Zero, false) untuk melumpuhkan pemain saat menunya terbuka.
//   (2) Aturan "kapan boleh gerak" cukup ditulis di state: saat layar jurnal aktif, PlayingState
//       tidak meneruskan niat apa pun, jadi pemain berhenti — Player tidak perlu tahu ada jurnal.
//   (3) Bisa ditukar: kalau nanti pakai gamepad, hanya InputManager yang berubah.
// PlayingState membaca input tiap frame lalu "memberi niat": input.GetMoveVector() jadi
// SetMovementIntent, input.UseToolPressed jadi UseSelectedItem, input.InteractPressed jadi
// Interact. Player baru mengeksekusi niat itu di Update() — ada jarak antara niat dan eksekusi.
{
    // _moveIntent = arah yang DIINGINKAN pemain (diisi PlayingState dari WASD/panah),
    // bukan tombol apa yang ditekan. Panjang vektor maksimal 1 (lihat SetMovementIntent).
    private Vector2 _moveIntent;   // arah gerak yang diinginkan (panjang maksimal 1)
    private bool _wantsToRun;
    // niat lari (Shift), ikut disimpan lewat SetMovementIntent
    // COOLDOWN: sisa jeda (detik) setelah memakai alat; selama > 0 pemain IsBusy — tidak bisa
    // jalan maupun beraksi lagi. Inilah pencegah "mencangkul 10x per detik".
    private float _actionCooldown; // sisa jeda setelah pakai alat (detik)

    // ---------- Animasi aksi: badan berganti pose, alat menempel di tangan ----------

    // --- KONSEP: STATE ANIMASI AKSI (mesin status kecil) ---
    // Satu ayunan alat diperlakukan seperti state machine kecil dengan waktu sebagai porosnya:
    // sekali StartSwing() dipanggil, _swingTimer di-set ke durasi penuh lalu berkurang tiap frame,
    // dan "kemajuan" ayunan (SwingProgress 0→1) menentukan pose badan + posisi/sudut alat.
    // private enum = jenis ayunan (daftar pilihan, konsep enum: lihat Entities/Direction.cs).
    private enum SwingKind { Swing, Pour, Plant, Eat }

    private const float SwingSeconds = 0.34f;   // <= ToolCooldownSeconds: selesai sebelum pemain boleh jalan lagi
    // Pemakaian dua "batas" di bawah: SwingProgress (0..1) dibagi 3 babak:
    private const float WindupEnd = 0.28f;      // 0 .. 0,28 = ancang-ancang (alat diangkat ke belakang)
    private const float StrikeEnd = 0.55f;      // 0,28 .. 0,55 = hantam; sisanya kembali pelan

    private const float RestAngle = 20f;        // sudut "samping" (lihat HeldItem): 0 = tegak, 90 = ke depan
    // sudut saat ancang-ancang (diangkat ke belakang)
    private const float WindupAngle = -75f;
    // sudut paling jauh saat hantam
    private const float StrikeAngle = 120f;

    // sisa waktu ayunan; 0 = sedang tidak mengayun
    private float _swingTimer;
    private string? _swingSprite;               // null = tidak memegang apa-apa (menanam, makan)
    // jenis ayunan yang sedang berjalan
    private SwingKind _swingKind;
    // sudah lewat momen "hantam" atau belum (biar hanya sekali)
    private bool _impactPlayed;
    private ActionPose _lockedPose;             // dipasang dari luar (memancing)

    // _swingTimer menghitung MUNDUR, jadi kemajuan = 1 - sisa/waktu total (0 di awal → 1 di akhir).
    private float SwingProgress => 1f - _swingTimer / SwingSeconds;

    // --- KONSEP: KOMPOSISI / HAS-A (penjelasan penuh; ringkasnya di Entities/Components/Stamina.cs) ---
    // Player MENYUSUN dirinya dari objek lain: tas (Inventory), dompet (Wallet), energi (Stamina),
    // pertemanan (Relationships). Ini komposisi: "Player HAS-A Wallet", bukan "Player IS-A Wallet".
    // Kenapa tidak diwariskan (inheritance)? (1) Secara logika Player bukan sejenis "dompet";
    // (2) satu class hanya boleh punya SATU base class dan Player sudah mewarisi Character —
    // dengan komposisi Player boleh memakai BANYAK komponen sekaligus; (3) tiap komponen kecil
    // mudah dites sendiri dan bisa dipakai ulang. `= new(...)` = dibuat sekali bersama Player.
    // Siapa yang memakai komponen-komponen ini (terlihat dari kode):
    //   Inventory    → Hud (toolbar), PlayingState (pilih slot), Npc (hadiah), SaveSystem (isi tas)
    //   Wallet       → Shop (TrySpend saat belanja), QuestLog (Earn hadiah), Hud (angka emas)
    //   Stamina      → Tool & FishingState (Spend), Food (Restore saat makan), Hud (bar energi),
    //                  Game (RestoreTo saat bangun tidur), SaveSystem (RestoreExact)
    //   Relationships → Npc (bicara/hadiah), QuestLog, SaveSystem
    // [MATERI 6 — Association, Composition, dan Aggregation] Empat field ini KOMPOSISI: Player MEMILIKI Inventory/Wallet/Stamina/Relationships.
    public Inventory Inventory { get; } = new(GameConfig.InventorySize);
    public Wallet Wallet { get; } = new(GameConfig.StartingGold);
    public Stamina Stamina { get; } = new(GameConfig.MaxStamina);
    public Relationships Relationships { get; } = new();   // MVP 4: pertemanan dengan warga

    // override abstract milik Character (konsep override: lihat Entities/GameObject.cs):
    // awalan nama sprite Player, menghasilkan kunci "player_down_2" dst. lewat Character.Draw.
    protected override string SpritePrefix => "player";

    /// <summary>Pose sekarang: pose kunci (memancing) > pose ayunan > jalan biasa.</summary>
    // Override virtual Character.Pose (default-nya None). Prioritas pose dibaca dari atas ke bawah:
    //   1. _lockedPose  : pose yang dipaksa dari luar (FishingState saat memancing)
    //   2. _swingTimer  : sedang mengayun alat → jenis ayunan menentukan pose
    //   3. selain itu   : None = frame jalan/diam biasa
    // Switch expression (C# modern): seperti switch biasa tapi mengembalikan nilai langsung;
    // `or` menggabungkan beberapa pilihan, `_` = selainnya (sisa kasus ayunan cangkul/kepung).
    public override ActionPose Pose
    {
        get
        {
            if (_lockedPose != ActionPose.None)
                return _lockedPose;
            if (_swingTimer <= 0)
                return ActionPose.None;
            return _swingKind switch
            {
                SwingKind.Pour or SwingKind.Eat => ActionPose.Hold,
                SwingKind.Plant => ActionPose.Strike,
                _ => SwingProgress < WindupEnd ? ActionPose.Raise : ActionPose.Strike
            };
        }
    }

    /// <summary>Kunci pose dari luar (FishingState). None = lepas kunci.</summary>
    public void LockPose(ActionPose pose) => _lockedPose = pose;

    // Operator ternary `kondisi ? a : b`: kalau niat lari aktif pakai kecepatan lari, kalau tidak
    // kecepatan jalan; angkanya dari GameConfig (satu tempat atur semua angka game).
    public float CurrentSpeed => _wantsToRun ? GameConfig.PlayerRunSpeed : GameConfig.PlayerWalkSpeed;

    /// <summary>Sedang jeda setelah aksi: tidak bisa jalan atau beraksi.</summary>
    // Cooldown berjalan hanya lewat property ini: semua aksi (UseSelectedItem, Interact) mengecek
    // IsBusy dulu, jadi aturan jeda ditulis sekali.
    public bool IsBusy => _actionCooldown > 0;

    /// <summary>Tile tepat di depan pemain (sasaran alat dan tombol periksa).</summary>
    // TILE = petak peta berukuran tetap. TilePosition (warisan GameObject) = petak tempat kaki
    // berdiri; FacingTile = petak TEPAT DI DEPAN sesuai arah hadap. Pola khas game top-down ala
    // Stardew Valley: aksi alat mengenai PETAK (tanah di depan), bukan objek yang dibidik langsung.
    public Point FacingTile
    {
        get
        {
            Point tile = TilePosition;
            if (Facing == Direction.Up) return new Point(tile.X, tile.Y - 1);
            if (Facing == Direction.Down) return new Point(tile.X, tile.Y + 1);
            if (Facing == Direction.Left) return new Point(tile.X - 1, tile.Y);
            return new Point(tile.X + 1, tile.Y);
        }
    }

    /// <summary>Tile yang ditunjuk mouse (dalam jangkauan 1 tile). null = pakai tile depan.</summary>
    // Point? = nullable: null berarti pemain memakai keyboard (tidak membidik dengan mouse).
    // Kamera (Core/Camera.cs) mengubah koordinat mouse LAYAR menjadi koordinat DUNIA — pekerjaan
    // itu di PlayingState.UpdateMouseAim; Player hanya menerima hasil jadi (tile mana yang dibidik).
    private Point? _aimTile;

    /// <summary>Sasaran alat dan tombol periksa: tile yang ditunjuk mouse, atau tile depan (keyboard).</summary>
    // Operator `??` (null-coalescing): pakai _aimTile kalau tidak null, kalau null pakai
    // FacingTile — satu pintu sasaran untuk dua sumber (mouse / keyboard).
    public Point TargetTile => _aimTile ?? FacingTile;

    /// <summary>Arahkan ke tile (mouse). Pemain ikut menoleh ke arahnya. null = kembali ke tile depan.</summary>
    // Dipanggil PlayingState tiap frame. Perhatikan polanya: mouse TIDAK mengubah Position,
    // hanya mengubah _aimTile + Facing (arah hadap) — gerakan badan tetap lewat Move().
    public void AimAt(Point? tile)
    {
        _aimTile = tile;
        if (tile is not Point target)
            return;

        int dx = target.X - TilePosition.X;
        int dy = target.Y - TilePosition.Y;
        if (dx != 0)
            Facing = dx > 0 ? Direction.Right : Direction.Left;
        else if (dy != 0)
            Facing = dy > 0 ? Direction.Down : Direction.Up;
    }

    // Konstruktor turunan menyambung ke konstruktor induk lewat `: base(name)` — konsep
    // pewarisan: bagian Character (dan GameObject di atasnya) disiapkan dulu, baru bagian Player.
    // Isinya kosong karena semua komponen sudah dibuat oleh field initializer di atas.
    public Player(string name) : base(name)
    {
    }

    /// <summary>MVP 5: hadap ke arah tertentu (dipakai saat memuat simpanan).</summary>
    public void FaceTo(Direction direction) => Facing = direction;

    // SATU-SATUNYA pintu masuk niat gerak (dipanggil PlayingState tiap frame; juga dipanggil
    // state lain dengan Vector2.Zero untuk menghentikan pemain saat dialog/toko/jurnal terbuka).
    public void SetMovementIntent(Vector2 direction, bool run)
    {
        // Vector2.Normalize mengubah vektor jadi panjang TEPAT 1. Tanpa ini, mendorong diagonal
        // (arah kanan-bawah panjangnya ~1,41) membuat pemain 1,41x lebih cepat daripada jalan lurus.
        // Jaga panjang vektor maksimal 1, supaya jalan diagonal tidak lebih cepat
        if (direction.Length() > 1f)
            direction = Vector2.Normalize(direction);

        _moveIntent = direction;
        _wantsToRun = run;
    }

    // --- EKSEKUSI NIAT: Update dipanggil GameLocation tiap frame (polymorphism: benda apa pun di
    // dunia dipanggil Update()-nya sama, perilakunya beda — contoh lain di Entities/Butterfly.cs).
    // Urutan di sini sengaja: (1) animasi ayunan berjalan, (2) animasi badan, (3) kalau sedang
    // cooldown, jam jeda dikurangi dan pemain dipaksa diam (Move(Vector2.Zero)), (4) kalau bebas,
    // baru niat gerak dieksekusi lewat Move milik Character (tabrakan diurus di sana).
    // [MATERI 4 — Polymorphism] `override` mengganti Update milik Character/GameObject; dipanggil lewat tipe dasar saat game loop berjalan.
    public override void Update(float deltaSeconds)
    {
        UpdateSwing(deltaSeconds);
        Body.Update(deltaSeconds);
        if (IsBusy)
        {
            _actionCooldown -= deltaSeconds;
            Move(Vector2.Zero, 0, deltaSeconds);   // diam selama jeda
            return;
        }

        Move(_moveIntent, CurrentSpeed, deltaSeconds);
    }

    /// <summary>Tombol C / klik kiri: pakai item terpilih ke tile depan.</summary>
    // --- KONSEP: POLYMORPHISM VIA INTERFACE ---
    // `Inventory.SelectedItem is not IUsable usable` = pattern matching: sekaligus mengecek
    // "apakah item ini memenuhi kontrak IUsable" dan menyimpannya ke variabel usable.
    // Player TIDAK peduli itemnya Hoe, Axe, WateringCan, atau Seed — semua dipanggil dengan
    // `usable.Use(...)` yang sama; masing-masing class item menulis isi Use()-nya sendiri
    // (konsep interface & polymorphism: lihat folder Interfaces/ dan Items/Item.cs).
    // [MATERI 4 — Polymorphism] `IUsable.Use` dipanggil lewat interface; objek Tool/Food yang sebenarnya menentukan perilakunya.
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Parameter `IGameServices` adalah kontrak, bukan class konkret.
    public ActionResult UseSelectedItem(IGameServices services)
    {
        if (IsBusy || Location == null)
            return ActionResult.None();

        // Polimorfisme: tidak peduli Hoe, WateringCan, atau Seed. Cukup tahu "bisa dipakai".
        if (Inventory.SelectedItem is not IUsable usable)
            return ActionResult.None();

        // ActionContext (Interfaces/) = bungkusan data aksi: siapa pemainnya, di lokasi mana,
        // tile sasaran apa, dan layanan game apa yang boleh dipakai item itu.
        ActionResult result = usable.Use(new ActionContext(this, Location, TargetTile, services));

        if (result.Success)
        {
            // (1) Item habis pakai (bibit) berkurang 1; alat (cangkul, dsb.) tidak dikurangi —
            //     keputusannya milik item lewat property ConsumesOnUse, bukan milik Player.
            if (usable.ConsumesOnUse)
                Inventory.RemoveFromSlot(Inventory.SelectedIndex, 1);   // bibit berkurang
            // (2) Pasang COOLDOWN: selama ToolCooldownSeconds pemain IsBusy (lihat Update).
            _actionCooldown = GameConfig.ToolCooldownSeconds;
            // (3) Pilih animasi sesuai TIPE KONKRET item (pattern matching `is`):
            //     penyiram = gerakan tuang, alat lain (kecuali pancing yang punya animasi sendiri
            //     di FishingState) = ayunan, bibit = gerakan menanam tanpa alat di tangan.
            if (usable is WateringCan can)
                StartSwing(SwingKind.Pour, can.SpriteKey);
            else if (usable is Tool tool and not FishingRod)   // pancing punya animasi sendiri di FishingState
                StartSwing(SwingKind.Swing, tool.SpriteKey);
            else if (usable is Seed)
                StartSwing(SwingKind.Plant, null);
        }
        return result;
    }

    // Memulai animasi ayunan: simpan jenis + sprite alat, timer di-set ke durasi penuh, tandai
    // momen hantam belum terjadi, lalu badan diberi gerak lewat TWEEN (Animation/Tween.cs):
    // SquashTween = badan gepeng/renggang, LeanTween = condong, HopTween = lompat kecil.
    // `lean` = +1 (kanan) / -1 (kiri) / 0 (atas-bawah) supaya condongnya searah arah hadap.
    private void StartSwing(SwingKind kind, string? sprite)
    {
        _swingKind = kind;
        _swingSprite = sprite;
        _swingTimer = SwingSeconds;
        _impactPlayed = false;

        float lean = Facing switch { Direction.Right => 1f, Direction.Left => -1f, _ => 0f };
        switch (kind)
        {
            case SwingKind.Swing:
                Body.Play(new SquashTween(-0.1f, 0.12f));             // ancang-ancang: badan meregang ke atas
                break;
            case SwingKind.Pour:
                Body.Play(new LeanTween(5f * lean, SwingSeconds));   // condong ke arah air
                break;
            case SwingKind.Plant:
                Body.Play(new SquashTween(0.15f, 0.3f));              // membungkuk menanam
                break;
            case SwingKind.Eat:
                Body.Play(new HopTween(2f, 0.25f));
                break;
        }
    }

    // Timer ayunan berkurang tiap frame; Math.Max(0, ...) mencegah timer jadi negatif.
    private void UpdateSwing(float deltaSeconds)
    {
        if (_swingTimer <= 0)
            return;
        _swingTimer = Math.Max(0, _swingTimer - deltaSeconds);

        // Detik hantaman: badan gepeng + condong ke depan (terasa "nendang")
        // !_impactPlayed memastikan perubahan ini hanya terjadi SEKALI tepat di batas ancang-ancang.
        if (_swingKind == SwingKind.Swing && !_impactPlayed && SwingProgress >= WindupEnd)
        {
            _impactPlayed = true;
            Body.Play(new SquashTween(0.2f, 0.2f));
            float lean = Facing switch { Direction.Right => 5f, Direction.Left => -5f, _ => 0f };
            Body.Play(new LeanTween(lean, 0.25f));
        }
    }

    /// <summary>MVP 5: menghadap ke atas = alat di belakang badan, arah lain = di depan.</summary>
    // --- KONSEP: OVERRIDE + base.Draw (turunan menambah perilaku induk, bukan menulis ulang) ---
    // Player menimpa Draw milik Character untuk MENYISIPKAN alat di tangan: kalau menghadap ke
    // atas, alat di BELAKANG badan → digambar dulu, badan menutupinya. Panggilan
    // `base.Draw(g, assets)` = memanggil versi milik INDUK (Character.Draw) — cara turunan
    // memakai ulang kode induk lalu menambah sesuatu di sekitarnya.
    public override void Draw(Graphics g, IAssetProvider assets)
    {
        bool behind = Facing == Direction.Up;
        if (behind)
            DrawSwing(g, assets);
        base.Draw(g, assets);
        if (!behind)
            DrawSwing(g, assets);
    }

    /// <summary>
    /// Gambar alat di tangan. Tiga babak ayunan:
    ///   1. ancang-ancang: alat diangkat ke belakang (pose Raise), melambat di puncak
    ///   2. hantam: alat dihantam ke depan, sedikit kebablasan lalu kembali (OutBack), tangan pindah ke pose Strike
    ///   3. kembali pelan ke posisi istirahat
    /// Penyiram: dimiringkan pelan, ditahan, lalu ditegakkan lagi.
    /// </summary>
    private void DrawSwing(Graphics g, IAssetProvider assets)
    {
        if (_swingTimer <= 0 || _swingSprite == null)
            return;

        // Tiga babak ayunan (konstanta WindupEnd/StrikeEnd di atas) dipilih dengan p = SwingProgress.
        // Ease.OutCubic / OutBack / InOutSine (Animation/Tween.cs) = fungsi "pelandasan": gerak
        // yang dipercepat/diperlambat di ujung supaya terasa organik, bukan kaku linear.
        // Vector2.Lerp = interpolasi garis lurus antara dua titik (tangan berpindah Raise → Strike).
        float p = SwingProgress;
        float angle;
        Vector2 hand;

        if (_swingKind == SwingKind.Pour)
        {
            float tilt = p < 0.3f ? Ease.InOutSine(p / 0.3f) : p > 0.8f ? 1f - Ease.InOutSine((p - 0.8f) / 0.2f) : 1f;
            angle = 40f + 75f * tilt;
            hand = HandPositionFor(ActionPose.Hold);
        }
        else if (p < WindupEnd)
        {
            angle = RestAngle + (WindupAngle - RestAngle) * Ease.OutCubic(p / WindupEnd);
            hand = HandPositionFor(ActionPose.Raise);
        }
        else if (p < StrikeEnd)
        {
            float k = Ease.OutBack((p - WindupEnd) / (StrikeEnd - WindupEnd));
            angle = WindupAngle + (StrikeAngle - WindupAngle) * k;
            hand = Vector2.Lerp(HandPositionFor(ActionPose.Raise), HandPositionFor(ActionPose.Strike), Math.Min(1f, k));
        }
        else
        {
            angle = StrikeAngle - 15f * Ease.InOutSine((p - StrikeEnd) / (1f - StrikeEnd));
            hand = HandPositionFor(ActionPose.Strike);
        }

        // HeldItem (Rendering/) yang menggambar sprite alat di titik tangan dengan sudut tertentu;
        // titik tangan sendiri dihitung Character.HandPositionFor dari pose + arah hadap.
        HeldItem.Draw(g, assets, _swingSprite, hand, angle, Facing);
    }

    /// <summary>Tombol X / klik kanan: periksa benda di depan. Kalau tidak ada, coba makan item terpilih.</summary>
    // Interaksi = lagi-lagi polymorphism via interface: apa pun di tile sasaran yang mengimplementasikan
    // IInteractable (tanaman siap panen, pintu, meja toko, kotak kirim, NPC, ...) dipanggil
    // Interact()-nya dengan pola yang sama — Player tidak tahu dan tidak perlu tahu detailnya.
    public ActionResult Interact(IGameServices services)
    {
        if (IsBusy || Location == null)
            return ActionResult.None();

        // 1. Ada sesuatu yang bisa diperiksa di depan? (panen, kotak kirim, pintu, meja toko, papan, warga)
        IInteractable? target = Location.GetInteractableAt(TargetTile);
        if (target != null && target.CanInteract(this))
            return target.Interact(new ActionContext(this, Location, TargetTile, services));

        // 2. Kalau tidak, dan pegang makanan -> makan
        // (IEdible = kontrak "bisa dimakan")
        if (Inventory.SelectedItem is IEdible food)
        {
            ActionResult result = food.Eat(this);
            if (result.Success)
            {
                Inventory.RemoveFromSlot(Inventory.SelectedIndex, 1);
                StartSwing(SwingKind.Eat, null);
                // GameLocation ternyata juga mengimplementasikan IGameServices (dicek dengan `is`),
                // jadi suara bisa diputar langsung lewat Location.
                if (Location is IGameServices game)
                    game.PlaySound("eat");
            }
            return result;
        }

        return ActionResult.None();
    }
}
