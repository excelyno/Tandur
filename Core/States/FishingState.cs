// =====================================================================
// SUMMARY — FishingState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: state minigame memancing, 7 fase: Charging (isi tenaga) → Casting (kail terbang) →
//   Waiting (menunggu + getaran palsu) → Bite (tanda "!") → Reeling (tarik-ulur) → Leaping (ikan melompat)
//   → ShowingCatch (kartu tangkapan). Class ini menyimpan LOGIKA & posisi semua benda; penggambarannya
//   didelegasikan ke Game.FishingView. Jam game berhenti selama memancing; pose Player dikunci (LockPose).
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Player + LockPose, database
//   Fish, Items, Particles, Camera, Freeze, Toasts, ChangeState), FishingRod (Items/FishingRod.cs),
//   ReelFight (Fishing/ReelFight.cs — aturan tarik-ulur, RUJUK file itu), Animator + tween
//   (Animation/Tween.cs). Dipakai oleh: Game.StartFishing() (Core/Game.cs) yang dipanggil FishingRod.Use
//   (Items/FishingRod.cs) saat pemain memakai pancing di depan air. Keluar: Finish() → PlayingState.
// Materi PBO: inheritance + override, komposisi, enum Phase + switch (state machine 7 fase), property
//   get-only private set ("jendela baca" untuk view), static field, null-forgiving `!`, safe cast `as`,
//   switch expression, optional parameter.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode memancing. Urutannya (setiap langkah punya gerak + suara supaya terasa hidup):
///   1. Charging : tahan C / klik. Bar tenaga naik-turun. Lepas = lempar.
///   2. Casting  : kail terbang melengkung 1..4 tile. Jatuh di air = "plung!", di tanah = gagal (gratis).
///   3. Waiting  : bayangan ikan berenang. Kail kadang bergetar kecil (ikan cuma mencicipi) — SABAR, jangan tarik!
///   4. Bite     : kail tenggelam, air muncrat, layar bergetar, tanda "!". Tekan C cepat.
///   5. Reeling  : tarik-ulur (ReelFight). Tahan = gulung, lepas = ulur. Jangan sampai merah terlalu lama.
///   6. Leaping  : ikan melompat keluar air ke tangan pemain.
///   7. ShowingCatch : kartu ikan (nama, ukuran, fakta). C / klik = lanjut.
/// Logika saja; semua gambar di FishingView. Jam berhenti selama memancing.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] FishingState : GameState — memancing adalah mode sementara; Game tetap hanya memanggil Update/Draw lewat tipe GameState.
// [MATERI 11 — Model, View, Controller] FishingState = Controller: mengatur fase & memerintah Player (Model), FishingView menggambar (View).
public class FishingState : GameState
{
    // Enum = daftar fase yang sah. Satu field CurrentPhase menentukan langkah mana yang jalan,
    // jadi tidak ada kombinasi bool aneh (mis. Charging dan Reeling aktif bersamaan).
    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] Phase = enum anggota class; nilainya dipakai switch dan dibaca FishingView.
    public enum Phase { Charging, Casting, Waiting, Bite, Reeling, Leaping, ShowingCatch }

    private const float ChargeSweepSeconds = 0.9f;   // bar tenaga penuh dalam 0,9 detik lalu turun lagi
    private const float CastSeconds = 0.55f;
    private const int MaxCastTiles = 4;
    private const float NibbleSeconds = 0.3f;
    private const float LeapSeconds = 0.7f;
    private const float MinCardSeconds = 0.4f;        // kartu tidak langsung tertutup oleh klik yang sama

    // static Random: satu generator untuk semua instance (game hanya punya satu FishingState aktif).
    // static = milik kelas, bukan objek; Random.Next* dipakai untuk waktu tunggu, jumlah getaran, ukuran ikan.
    private static readonly Random Rng = new();

    // _nibbleTimes = waktu (detik) kapan ikan mencicipi umpan — getaran PALSU, bukan gigitan sungguhan.
    // _rod = pancing yang dipakai; null kalau item terpilih bukan FishingRod. _waitSeconds = durasi menunggu.
    private readonly List<float> _nibbleTimes = new();
    private FishingRod? _rod;
    private float _waitSeconds;
    private string _resultMessage = "";
    private bool _resultSuccess;

    // Semua property di bawah dibaca FishingView. `private set` = luar kelas hanya boleh membaca;
    // hanya method FishingState yang boleh mengubah. Ini encapsulation: tampilan tidak bisa "mengarang"
    // posisi kail atau memaksa fase.
    public Phase CurrentPhase { get; private set; } = Phase.Charging;

    /// <summary>Detik sejak langkah sekarang dimulai.</summary>
    public float PhaseSeconds { get; private set; }

    /// <summary>Detik sejak mulai memancing (untuk animasi ombak & bayangan ikan).</summary>
    public float ElapsedSeconds { get; private set; }

    /// <summary>Tenaga lempar 0..1.</summary>
    public float CastPower { get; private set; }

    public Point TargetTile { get; private set; }

    /// <summary>Posisi kail di dunia (piksel logis).</summary>
    public Vector2 BobberPosition { get; private set; }

    /// <summary>Tinggi kail di atas tanah saat terbang (piksel).</summary>
    public float BobberHeight { get; private set; }

    /// <summary>Kail sedang bergetar kecil karena ikan mencicipi umpan.</summary>
    // Any = LINQ: true kalau ada satu saja waktu nibble yang sedang berlangsung pada PhaseSeconds.
    public bool IsNibbling => _nibbleTimes.Any(t => PhaseSeconds >= t && PhaseSeconds < t + NibbleSeconds);

    // [MATERI 6 — Association, Composition, dan Aggregation] FishingState memiliki ReelFight (dibuat saat Bite); aturan tarik-ulur sepenuhnya milik ReelFight.
    public ReelFight? Fight { get; private set; }

    /// <summary>Ikan yang sedang dilawan / tertangkap. Null kalau tidak ada ikan di musim ini.</summary>
    public FishData? Fish { get; private set; }

    public int CaughtSizeCm { get; private set; }

    /// <summary>Posisi ikan yang sedang melompat ke tangan (piksel dunia).</summary>
    public Vector2 LeapingFishPosition { get; private set; }

    /// <summary>Animasi "pop" kartu tangkapan.</summary>
    public Animator CardAnimator { get; } = new();

    /// <summary>Tangan pemain (pancing dipegang di sini). Ikut pose badan: diangkat, ke depan, bersorak.</summary>
    // Delegasi ke Player/Character: posisi tangan dihitung dari pose + arah hadap (Entities/Character.cs).
    public Vector2 HandPosition => Game.Player.HandPosition;

    /// <summary>Pose badan untuk tiap langkah memancing.</summary>
    // Switch expression: memilih ActionPose berdasarkan fase. Casting punya dua pose: Strike sebentar
    // saat melempar, lalu Hold. Pose ini "dipaksa" lewat Player.LockPose di Update.
    private ActionPose PoseForPhase() => CurrentPhase switch
    {
        Phase.Charging => ActionPose.Raise,                                          // joran ditarik ke belakang
        Phase.Casting => PhaseSeconds < 0.18f ? ActionPose.Strike : ActionPose.Hold,  // dilempar ke depan
        Phase.ShowingCatch => ActionPose.Cheer,                                      // ikan diangkat tinggi-tinggi
        _ => ActionPose.Hold
    };

    // Cek tile di posisi dunia = air? Dipakai saat kail mendarat; salah tile = lemparan gagal.
    public bool IsWaterAt(Vector2 world) =>
        Game.CurrentLocation.Map.GetTile(TileMap.WorldToTile(world.X), TileMap.WorldToTile(world.Y))?.Type == TileType.Water;

    public FishingState(Game game) : base(game)
    {
    }

    // Dipanggil sekali oleh Game.ChangeState(new FishingState(Game)) di Game.StartFishing.
    // Persiapan: hentikan jam & pemain, ambil pancing dari slot terpilih, pilih ikan acak sesuai musim,
    // dan mulai kail dari tangan pemain. `as` = safe cast: hasilnya null kalau item bukan FishingRod
    // (bukan exception) — Update nanti menutup mode dengan pesan, bukan crash.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
        _rod = Game.Player.Inventory.SelectedItem as FishingRod;
        Fish = Game.Fish.PickRandom(Game.Date.Season, Rng);
        BobberPosition = HandPosition;
    }

    // Exit() tidak di-override: pose pancing sudah dilepas di Finish() sebelum ChangeState;
    // Enter() PlayingState yang menyalakan lagi jam.

    // Update tiap frame — pembungkus semua fase:
    //   1. naikkan dua timer (fase & total),
    //   2. KUNCI pose badan sesuai fase (LockPose) lalu animasikan badan; tanpa lock, Player akan
    //      memilih pose dari aksi biasa dan pose memancing bisa tertimpa,
    //   3. update partikel & toast,
    //   4. Esc/X membatalkan — KECUALI saat ikan melompat / kartu hasil (terlambat, sudah tertangkap),
    //   5. jaga-jaga kalau pancing/ikan tidak ada,
    //   6. switch ke method fase yang sesuai. Perhatikan: tiap method fase hanya boleh mengubah
    //      CurrentPhase lewat GoTo(), supaya PhaseSeconds selalu di-reset.
    // [MATERI 4 — Polymorphism] Update meng-override method abstract GameState; Game memanggilnya lewat `GameState _state`, dan versi inilah yang berjalan (dynamic dispatch).
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        PhaseSeconds += deltaSeconds;
        ElapsedSeconds += deltaSeconds;
        Game.Player.LockPose(PoseForPhase());
        Game.Player.Body.Update(deltaSeconds);
        Game.Particles.Update(deltaSeconds, null);
        Game.Toasts.Update(deltaSeconds);

        bool canCancel = CurrentPhase is not (Phase.Leaping or Phase.ShowingCatch);
        if (canCancel && input.MenuClosePressed)
        {
            Finish("Kamu berhenti memancing.", false);
            return;
        }

        if (_rod == null || Fish == null)
        {
            Finish("Sepertinya tidak ada ikan di musim ini.", false);
            return;
        }

        switch (CurrentPhase)
        {
            case Phase.Charging: UpdateCharging(input); break;
            case Phase.Casting: UpdateCasting(); break;
            case Phase.Waiting: UpdateWaiting(input, deltaSeconds); break;
            case Phase.Bite: UpdateBite(input); break;
            case Phase.Reeling: UpdateReeling(input, deltaSeconds); break;
            case Phase.Leaping: UpdateLeaping(); break;
            case Phase.ShowingCatch: UpdateShowingCatch(input, deltaSeconds); break;
        }
    }

    // Satu-satunya pintu ganti fase: ubah fase + reset penghitung waktu fase. Tanpa reset,
    // fase baru akan langsung dianggap "sudah lama" dan animasinya melompat.
    private void GoTo(Phase next)
    {
        CurrentPhase = next;
        PhaseSeconds = 0;
    }

    // ---------- 1. Isi tenaga ----------

    // Charging memakai UseToolHeld (tombol SEDANG ditahan), bukan UseToolPressed (baru ditekan).
    // Artinya: selama ditahan, tenaga naik-turun; begitu dilepas, lempar. Ini beda dengan Waiting/Bite
    // yang memakai UseToolPressed karena di sana yang penting adalah momen tekan, bukan lamanya menahan.
    private void UpdateCharging(InputManager input)
    {
        // Naik-turun 0 -> 1 -> 0 terus (ping-pong), jadi anak bisa mencoba lagi kalau kelewatan
        float sweep = PhaseSeconds / ChargeSweepSeconds % 2f;
        CastPower = sweep <= 1f ? sweep : 2f - sweep;

        if (!input.UseToolHeld)
            Cast();
    }

    // Hitung jarak lempar dari tenaga: 1..4 tile. Arah = selisih tile depan pemain dengan tile kaki
    // (FacingTile - TilePosition), sehingga kail selalu jatuh di depan hadap. Lalu mainkan animasi
    // squash & lean sebagai umpan balik lemparan, dan pindah ke fase Casting.
    private void Cast()
    {
        Player player = Game.Player;
        int tiles = 1 + (int)MathF.Round(CastPower * (MaxCastTiles - 1));
        Point step = new(player.FacingTile.X - player.TilePosition.X, player.FacingTile.Y - player.TilePosition.Y);
        TargetTile = new Point(player.TilePosition.X + step.X * tiles, player.TilePosition.Y + step.Y * tiles);

        float lean = player.Facing switch { Direction.Right => 8f, Direction.Left => -8f, _ => 0f };
        player.Body.Play(new SquashTween(0.18f, 0.25f));
        player.Body.Play(new LeanTween(lean, 0.3f));                // badan ikut melempar
        Game.PlaySound("select");
        GoTo(Phase.Casting);
    }

    // ---------- 2. Kail terbang ----------

    // t = progres 0..1. Posisi kail = Lerp (interpolasi linear) dari tangan ke tengah tile target.
    // BobberHeight memakai sin(t*pi): 0 di awal, puncak di tengah, 0 saat mendarat — membentuk lengkung.
    // Lemparan lebih kuat (CastPower besar) membuat lengkungan lebih tinggi.
    private void UpdateCasting()
    {
        float t = Math.Min(1f, PhaseSeconds / CastSeconds);
        BobberPosition = Vector2.Lerp(HandPosition, Tool.TileCenter(TargetTile), t);
        BobberHeight = MathF.Sin(t * MathF.PI) * (14f + 20f * CastPower);   // lempar kuat = melengkung tinggi

        if (t >= 1f)
            Land();
    }

    // Kail menyentuh tanah/air. Kalau bukan air: efek debu + gagal (energi TIDAK dipotong — gratis).
    // Kalau air: baru sekarang energi dibayar (CanSpend dicek dulu supaya tidak minus), lalu efek
    // splash/ripple, rencanakan waktu tunggu, dan masuk fase Waiting.
    private void Land()
    {
        BobberHeight = 0;
        if (!IsWaterAt(BobberPosition))
        {
            Game.SpawnEffect(EffectKind.Dirt, BobberPosition);
            Finish("Kailnya jatuh di tanah. Hadap ke air lalu lempar lagi, ya!", false);
            return;
        }

        // Energi dibayar sekarang: kail benar-benar sudah di air
        if (!Game.Player.Stamina.CanSpend(_rod!.EnergyCost))
        {
            Finish("Kamu terlalu lelah. Istirahatlah.", false);
            return;
        }
        Game.Player.Stamina.Spend(_rod.EnergyCost);

        Game.SpawnEffect(EffectKind.Splash, BobberPosition);
        Game.SpawnEffect(EffectKind.Ripple, BobberPosition);
        Game.PlaySound("water");
        PlanWaiting();
        GoTo(Phase.Waiting);
    }

    // ---------- 3. Menunggu ----------

    /// <summary>Tentukan kapan ikan menggigit dan kapan ia cuma mencicipi (1-3 getaran palsu).</summary>
    // Waktu gigitan diacak 2..4,5 detik. Getaran palsu (1..3) disebar di antara 0,5 detik dan
    // (_waitSeconds - 1,1) lalu diurutkan — dipakai IsNibbling & suara "pop". Ini yang membuat pemain
    // tidak bisa asal menarik saat kail bergerak; harus menunggu kail benar-benar tenggelam.
    // Admin.InstantBite memperpendek waktu tunggu untuk pengujian.
    private void PlanWaiting()
    {
        _nibbleTimes.Clear();
        if (Game.Admin.InstantBite)
        {
            _waitSeconds = 0.4f;
            return;
        }

        _waitSeconds = 2f + (float)Rng.NextDouble() * 2.5f;
        int nibbles = Rng.Next(1, 4);
        for (int i = 0; i < nibbles; i++)
            _nibbleTimes.Add(0.5f + (float)Rng.NextDouble() * (_waitSeconds - 1.1f));
        _nibbleTimes.Sort();
    }

    // Selama menunggu: UseToolPressed (tekan BARU) = pemain menarik terlalu cepat → ikan kabur.
    // Getaran baru dideteksi lewat perbandingan waktu frame sebelumnya vs sekarang, supaya suara/ripple
    // hanya dipicu SEKALI di awal getaran, bukan tiap frame selama getaran berlangsung.
    private void UpdateWaiting(InputManager input, float deltaSeconds)
    {
        if (input.UseToolPressed)
        {
            Game.SpawnEffect(EffectKind.Splash, BobberPosition);
            Finish("Terlalu cepat menarik! Ikannya kaget dan kabur. Tunggu sampai kail tenggelam.", false);
            return;
        }

        // Getaran kecil baru dimulai di frame ini?
        float previous = PhaseSeconds - deltaSeconds;
        if (_nibbleTimes.Any(t => previous < t && PhaseSeconds >= t))
        {
            Game.PlaySound("pop");
            Game.SpawnEffect(EffectKind.Ripple, BobberPosition);
        }

        if (PhaseSeconds >= _waitSeconds)
            StartBite();
    }

    // ---------- 4. Menggigit! ----------

    // Momen gigitan: splash + ripple + kamera bergetar + freeze singkat + suara + pemain melompat kaget.
    // Semua efek ini "umpan balik" agar pemain tahu waktunya menekan C.
    private void StartBite()
    {
        Game.SpawnEffect(EffectKind.Splash, BobberPosition);
        Game.SpawnEffect(EffectKind.Ripple, BobberPosition);
        Game.ShakeCamera(1.5f, 0.25f);
        Game.Freeze(0.08f);
        Game.PlaySound("star");
        Game.Player.Body.Play(new HopTween(3f, 0.2f));           // kaget!
        GoTo(Phase.Bite);
    }

    // Jendela reaksi: ikan sulit (Difficulty > 2) hanya 1 detik, ikan mudah 1,4 detik.
    // UseToolPressed tepat waktu = buat ReelFight baru (behavior + difficulty ikan) dan masuk Reeling.
    // Kelewatan = ikan lepas; pemain diberi pesan cara main.
    private void UpdateBite(InputManager input)
    {
        float window = Fish!.Difficulty <= 2 ? 1.4f : 1f;   // ikan gampang = waktu lebih longgar

        if (input.UseToolPressed)
        {
            Fight = new ReelFight(Fish.CreateBehavior(), Fish.Difficulty);
            Game.PlaySound("select");
            GoTo(Phase.Reeling);
            return;
        }

        if (PhaseSeconds >= window)
            Finish("Ikannya lepas... Tekan C secepatnya saat ada tanda !", false);
    }

    // ---------- 5. Tarik-ulur ----------

    // Fase Reeling hanya MENERUSKAN input ke ReelFight: `Fight.Update(deltaSeconds, input.UseToolHeld)`.
    // UseToolHeld = tombol ditahan → menggulung; dilepas → mengulur. Aturan tegangan, senar putus,
    // ikan lepas, dan jarak tangkap SEPENUHNYA ada di Fishing/ReelFight.cs (jangan diduplikasi di sini).
    // Yang dikerjakan FishingState hanya: animasi badan mengikuti keadaan Fight, lalu memeriksa hasil.
    private void UpdateReeling(InputManager input, float deltaSeconds)
    {
        Fight!.Update(deltaSeconds, input.UseToolHeld);

        // Badan ikut bergulat: tertarik ke depan saat ikan menghentak, condong ke belakang saat menggulung
        Animator body = Game.Player.Body;
        if (!body.IsPlaying)
        {
            float forward = Game.Player.Facing switch { Direction.Right => 1f, Direction.Left => -1f, _ => 0f };
            if (Fight.FishPull > 0.7f)
                body.Play(new LeanTween(6f * forward, 0.18f));
            else if (Fight.IsReeling)
                body.Play(new LeanTween(-4f * forward, 0.3f));
            if (Fight.IsDanger)
                body.Play(new WiggleTween(3f, 0.18f));
        }

        if (Fight.IsSnapped)
        {
            Game.SpawnEffect(EffectKind.Splash, BobberPosition);
            Game.ShakeCamera(2f, 0.2f);
            Finish("Senarnya putus! Lepas tombol saat jarum masuk merah.", false);
        }
        else if (Fight.IsEscaped)
        {
            Game.SpawnEffect(EffectKind.Ripple, BobberPosition);
            Finish("Ikannya lepas karena senar terlalu kendur. Gulung lagi sebelum biru.", false);
        }
        else if (Fight.IsCaught)
        {
            CaughtSizeCm = Fish!.RollSize(Rng);
            Game.SpawnEffect(EffectKind.Splash, BobberPosition);
            Game.PlaySound("water");
            GoTo(Phase.Leaping);
        }
    }

    // ---------- 6. Ikan melompat ke tangan ----------

    // Ikan bergerak dari posisi kail ke atas kepala pemain dengan lengkung sin, lalu Catch().
    private void UpdateLeaping()
    {
        float t = Math.Min(1f, PhaseSeconds / LeapSeconds);
        Vector2 overHead = HandPosition - new Vector2(0, 16);
        LeapingFishPosition = Vector2.Lerp(BobberPosition, overHead, t) - new Vector2(0, MathF.Sin(t * MathF.PI) * 30f);

        if (t >= 1f)
            Catch();
    }

    // Ikan benar-benar didapat: buat item dari id ikan, coba masukkan ke tas. TryAdd mengembalikan
    // sisa yang TIDAK muat; sisa > 0 berarti tas penuh → ikan dilepas (tidak hilang diam-diam).
    // Daya tahan pancing hanya berkurang kalau ikan berhasil didapat (WearOut), lalu efek perayaan.
    private void Catch()
    {
        Item caught = Game.Items.Create(Fish!.Id);
        bool bagFull = Game.Player.Inventory.TryAdd(caught) > 0;
        _resultSuccess = !bagFull;
        _resultMessage = bagFull
            ? $"Dapat {caught.Name}, tapi tas penuh. Ikannya dilepas lagi."
            : $"Dapat {caught.Name} {CaughtSizeCm} cm!";

        _rod!.WearOut(Game);   // daya tahan hanya berkurang kalau ikan benar-benar didapat

        Game.Player.Body.Play(new HopTween(5f, 0.35f));
        Game.SpawnEffect(EffectKind.Sparkle, LeapingFishPosition);
        Game.Freeze(0.1f);
        Game.PlaySound("win");
        CardAnimator.Play(new PopTween(0.4f, 0.5f));
        GoTo(Phase.ShowingCatch);
    }

    // ---------- 7. Kartu tangkapan ----------

    // Kartu tidak boleh langsung tertutup oleh klik yang sama yang memicu tangkapan → MinCardSeconds.
    // Setelah itu ConfirmPressed/MenuClosePressed menutup kartu lewat Finish.
    private void UpdateShowingCatch(InputManager input, float deltaSeconds)
    {
        CardAnimator.Update(deltaSeconds);
        if (PhaseSeconds >= MinCardSeconds && (input.ConfirmPressed || input.MenuClosePressed))
            Finish(_resultMessage, _resultSuccess, playSound: false);
    }

    /// <summary>Tampilkan pesan lalu kembali bermain.</summary>
    // Satu-satunya pintu keluar mode memancing (sukses, gagal, batal, atau tidak ada ikan).
    // LockPose(None) melepas pose pancing supaya badan pemain kembali normal; toast memberi hasil;
    // ChangeState(new PlayingState) mengembalikan kendali ke gameplay (dan menyalakan lagi jam).
    private void Finish(string message, bool success, bool playSound = true)
    {
        Game.Player.LockPose(ActionPose.None);
        Game.Toasts.Push(message, success);
        if (playSound)
            Game.PlaySound(success ? "good" : "wrong");
        Game.ChangeState(new PlayingState(Game));
    }

    // Gambar dunia + HUD, lalu FishingView yang menggambar kail, ikan, bar tenaga, dan kartu.
    // State menyerahkan seluruh detail visual ke view; ia hanya menyediakan data (property di atas).
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);
        Game.FishingView.Draw(g, this, Game.Player, Game.Camera, Game.Assets);
        Game.Toasts.Draw(g);
    }
}
