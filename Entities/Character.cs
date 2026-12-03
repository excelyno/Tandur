// =====================================================================
// SUMMARY — Character.cs
// Jenis: abstract class, turunan GameObject (pewarisan bertingkat)
// Peran dalam proyek: kelas induk semua MAKHLUK yang bisa bergerak dan menghadap ke suatu arah.
//   Menyimpan "mesin gerak" + tabrakan + animasi jalan yang sama untuk semua makhluk, sehingga
//   Player dan Npc tinggal menambah perilaku khasnya masing-masing.
// Ketergantungan: mewarisi GameObject; memakai Direction, ActionPose/ActionPoses, Animator
//   (Animation/), IBumpable, IAssetProvider, GameLocation, GameConfig; dipakai oleh Player dan Npc.
// Materi PBO: pewarisan bertingkat (GameObject → Character → Player/Npc), komposisi komponen
//   (Animator), protected member, override virtual/abstract, encapsulation.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation
// =====================================================================
// MATERI PENDALAMAN (file ini penulis utama 3 konsep berikut; komentar inline di badan file
// menunjukkan penerapan konkretnya):
//
// 1) PEWARISAN BERTINGKAT — cara kerja saat runtime: constructor dieksekusi dari LELUHUR ke
//    turunan (GameObject dulu, lalu Character(name) yang mengisi Name, lalu Player(name)).
//    Objek Player adalah satu benda dengan "lapisan" tiga class; member leluhur dipakai langsung
//    tanpa menulis ulang. Tanpa rantai ini, Move + TryMove + TryCornerNudge + animasi jalan
//    (±100 baris) harus disalin ke Player dan ke Npc — mudah berbeda perilaku.
//
// 2) KOMPOSISI KOMPONEN (has-a) — kaidah memilih: "is-a" (Player ADALAH Character) pakai
//    inheritance; "has-a" (Character PUNYA Animator; Player PUNYA Inventory/Wallet/Stamina)
//    pakai komposisi. Cara kerja: field `public Animator Body { get; } = new();` membuat
//    komponen sekali saat objek dibuat; pemiliknya hanya MENERUSKAN tugas (Body.Update,
//    Body.Draw) — pola delegation. Manfaat: komponen dipakai ulang banyak class, mudah diganti,
//    rantai warisan tetap pendek. Penjelasan penuh + contoh komponen:
//    Entities/Components/Stamina.cs dan Entities/Components/Wallet.cs.
//
// 3) ANIMASI BERJALAN — prinsipnya BERBASIS WAKTU, bukan berbasis hitungan frame: _walkTimer
//    menumpuk deltaSeconds (detik), bukan "naik 1 setiap Update", sehingga kecepatan langkah sama
//    di komputer 30 FPS maupun 144 FPS. Rantai lengkap: IsMoving (ditetapkan Move) -> _walkTimer
//    bertambah (lebih cepat saat lari) -> AnimationFrame (modulo, lihat komentar di bawah) ->
//    nama sprite "awalan_arah_frame" di Draw. Tanpa ini, karakter meluncur seperti patung.
// =====================================================================
namespace FarmGame.Entities;

/// <summary>
/// Kelas induk makhluk yang bisa bergerak dan punya arah hadap.
/// Sekarang dipakai Player. Nanti NPC, monster, dan hewan juga turunan dari sini,
/// jadi logika gerak + tabrakan cukup ditulis sekali di kelas ini.
/// </summary>
// --- KONSEP: PEWARISAN BERTINGKAT (multilevel inheritance) ---
// Rantai pewarisan di proyek ini: GameObject → Character → Player / Npc.
// GameObject menyediakan "benda di dunia" (posisi, hitbox, gambar — lihat Entities/GameObject.cs),
// lapisan Character menambah "makhluk hidup" (arah hadap, jalan, tabrakan), lapisan terakhir
// (Player/Npc) baru menambah perilaku khasnya. Dibagi bertingkat begini karena logika jalan
// hanya ditulis SEKALI di sini, lalu otomatis dipakai player MAUPUN NPC.
// [MATERI 3 — Inheritance dan Class Diagram] Character adalah tingkat KEDUA: mewarisi GameObject, lalu diwarisi Player/Npc.
public abstract class Character : GameObject
{
    // Get-only property: hanya bisa dibaca dari luar; nilainya diisi sekali lewat konstruktor.
    public string Name { get; }
    // Direction = enum (konsep: lihat Entities/Direction.cs). protected set (konsep: lihat
    // Entities/GameObject.cs): hanya Character & turunannya yang boleh mengubah arah hadap.
    // `= Direction.Down` = nilai awal (field initializer) kalau tidak diatur lain.
    public Direction Facing { get; protected set; } = Direction.Down;
    // private set = lebih ketat dari protected: bahkan turunan pun hanya bisa membaca;
    // nilainya diatur sendiri di dalam method Move() di bawah.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: hanya Character yang boleh mengubah status gerak; luar cukup membacanya.
    public bool IsMoving { get; private set; }

    // Animasi jalan: frame 0 = diam, frame 1..4 = siklus langkah
    // `const` = konstanta yang nilainya dibakar saat compile, tidak bisa diubah saat program jalan.
    private const int WalkFrames = 4;
    private const float WalkFramesPerSecond = 8f;
    private float _walkTimer;
    // berapa lama sudah berjalan; sumber frame animasi

    /// <summary>Animasi badan (gepeng saat mencangkul, lompat saat dapat ikan). KOMPOSISI.</summary>
    // --- KONSEP: KOMPOSISI (has-a) — versi ringkas; penjelasan penuh di Entities/Components/Stamina.cs ---
    // Character "punya" sebuah Animator (penggerak badan: gepeng, condong, lompat), bukan "adalah"
    // Animator. Menyusun objek dari objek lain ini namanya komposisi, berbeda dengan inheritance
    // yang berarti "adalah". `= new()` di deklarasi = dibuat langsung bersama karakter ini.
    // [MATERI 6 — Association, Composition, dan Aggregation] Character MEMILIKI Animator (has-a); Animator tidak mewarisi Character.
    public Animator Body { get; } = new();

    // Frame jalan dihitung dari _walkTimer: (int)(_walkTimer * 8) % 4 berputar 0-3 seiring waktu,
    // lalu +1 supaya frame 0 (pose diam) tidak dipakai saat berjalan. Modulo (%) = kembali ke 0
    // setelah melewati angka akhir, itulah yang membuat siklus animasi berulang tanpa henti.
    public int AnimationFrame => IsMoving ? 1 + (int)(_walkTimer * WalkFramesPerSecond) % WalkFrames : 0;

    /// <summary>Awalan nama sprite, contoh "player" menjadi "player_down".</summary>
    // protected + abstract (kedua konsep: lihat Entities/GameObject.cs). Tiap makhluk punya awalan
    // sprite berbeda ("player", "npc_maria") jadi WAJIB dioverride turunan; protected karena hanya
    // turunan yang peduli dengan namanya — kode luar tidak perlu tahu.
    protected abstract string SpritePrefix { get; }

    /// <summary>Pose aksi sekarang (pemain menimpanya). None = frame jalan biasa.</summary>
    // Virtual dengan default None (konsep virtual/override: lihat Entities/GameObject.cs);
    // Player menimpanya untuk animasi cangkul/siram/tanam (lihat Entities/Player.cs).
    public virtual ActionPose Pose => ActionPose.None;

    /// <summary>Posisi tangan di dunia untuk pose sekarang (tempat alat dipegang). Ikut lompatan badan.</summary>
    public Vector2 HandPosition => HandPositionFor(Pose);

    /// <summary>Posisi tangan di dunia untuk pose tertentu (dipakai saat tangan berpindah dari satu pose ke pose lain).</summary>
    public Vector2 HandPositionFor(ActionPose pose)
    {
        // Tangan ikut gepeng/condong bersama badan (titik putar = tengah bawah, sama seperti Animator.Draw)
        // Inti hitungan di bawah: ROTASI dua dimensi — titik tangan (jaraknya dari kaki) diputar
        // sebesar sudut badan. MathF.Cos/Sin = trigonometri: (x·cosθ − y·sinθ, x·sinθ + y·cosθ)
        // memutar titik mengelilingi titik asal; derajat diubah ke radian dulu (× π / 180).
        Vector2 pixel = ActionPoses.HandPixel(pose, Facing);
        RectangleF sprite = SpriteBounds;
        Pose body = Body.Pose;
        Vector2 fromFeet = new((pixel.X + 0.5f - sprite.Width / 2f) * body.ScaleX, (pixel.Y + 0.5f - sprite.Height) * body.ScaleY);
        float radians = body.AngleDegrees * MathF.PI / 180f;
        Vector2 turned = new(fromFeet.X * MathF.Cos(radians) - fromFeet.Y * MathF.Sin(radians),
                             fromFeet.X * MathF.Sin(radians) + fromFeet.Y * MathF.Cos(radians));
        return new Vector2(sprite.X + sprite.Width / 2f, sprite.Bottom + body.OffsetY) + turned;
    }

    // Hitbox kecil di kaki (12x8). Gambar 16x32 berdiri di atasnya.
    // override abstract (konsep: lihat GameObject.cs) — memenuhi "janji" HitboxSize milik GameObject.
    public override SizeF HitboxSize => new(12f, 8f);

    /// <summary>MVP 5: makhluk saling menabrak (pemain tidak bisa menembus warga, dan sebaliknya).</summary>
    // override virtual: menimpa nilai default `false` milik GameObject — makhluk jadi penghalang.
    public override bool IsSolid => true;

    // MVP 5: "corner correction". Kalau menabrak sudut dan hanya meleset beberapa piksel,
    // karakter digeser sedikit ke samping supaya meluncur masuk celah (trik klasik game top-down).
    private const float CornerNudgePixels = 6f;
    // override virtual SpriteBounds milik GameObject: kotak gambar lebih tinggi (16x32) daripada
    // hitbox (12x8), dengan posisi digeser supaya gambar "berdiri" di atas hitbox kakinya.
    public override RectangleF SpriteBounds => new(Position.X - 2f, Position.Y - 24f, 16f, 32f);

    // --- KONSEP: KONSTRUKTOR protected + PENGKAITAN base ---
    // protected = hanya bisa dipanggil dari konstruktor turunan; cocok untuk abstract class yang
    // tidak boleh di-new langsung. Turunan menyambungkannya lewat `public Player(string name)
    // : base(name)` — bagian induk disiapkan dulu, baru bagian turunan.
    protected Character(string name)
    {
        Name = name;
    }

    /// <summary>
    /// Menggerakkan karakter sambil mengecek tabrakan.
    /// Sumbu X dan Y dicek terpisah supaya karakter bisa "meluncur" di sepanjang dinding.
    /// </summary>
    // --- MESIN GERAK milik semua turunan (method protected) ---
    // protected: hanya Player/Npc yang memanggilnya (mis. Player.Update memanggil
    // Move(_moveIntent, CurrentSpeed, deltaSeconds)). Turunan tidak pernah mengubah Position
    // langsung — semua lewat method ini supaya aturan tabrakan tidak bisa dilewati.
    // Gerak dipecah dua tahap (sumbu X dulu, lalu Y) agar menabrak dinding di satu sumbu masih
    // bisa meluncur di sumbu lain; kalau digabung sekali cek, menyentuh dinding membuat
    // karakter berhenti total (tidak bisa meluncur).
    protected void Move(Vector2 direction, float speed, float deltaSeconds)
    {
        IsMoving = direction != Vector2.Zero;
        if (!IsMoving || Location == null)
        {
            _walkTimer = 0;
            return;
        }

        // Lari = kaki bergerak lebih cepat
        // Animasi kaki ikut di-acceleasi: kecepatan lebih tinggi = timer maju lebih cepat = frame
        // berganti lebih sering. (Kembali ke 0 saat diam, lihat blok if di atas.)
        _walkTimer += deltaSeconds * speed / GameConfig.PlayerWalkSpeed;

        // Arah hadap mengikuti sumbu yang paling dominan
        // (kalau mendorong diagonal, arah hadap diambil dari komponen yang lebih besar)
        if (Math.Abs(direction.X) > Math.Abs(direction.Y))
            Facing = direction.X > 0 ? Direction.Right : Direction.Left;
        else
            Facing = direction.Y > 0 ? Direction.Down : Direction.Up;

        Vector2 delta = direction * speed * deltaSeconds;
        TryMove(new Vector2(delta.X, 0));   // sumbu X dulu
        TryMove(new Vector2(0, delta.Y));   // lalu sumbu Y
    }

    // Satu langkah kecil: kalau lewat, maju; kalau tabrak, (1) beri tahu yang ditabrak,
    // (2) coba geser di sudut, (3) merapat pelan-pelan ke dinding.
    private void TryMove(Vector2 delta)
    {
        if (delta == Vector2.Zero)
            return;

        if (CanStep(delta))
        {
            Position += delta;
            return;
        }

        // Menabrak. 1) Beri tahu yang ditabrak (semak bergoyang). 2) Coba geser di sudut.
        // Pattern matching `is IBumpable bumped`: hanya objek yang memenuhi kontrak IBumpable
        // yang diberi tahu (konsep interface: lihat folder Interfaces/).
        // Tanda `!` setelah Location = memberi tahu compiler "saya yakin tidak null di sini".
        RectangleF wanted = CollisionBox;
        wanted.Offset(delta.X, delta.Y);
        if (Location!.FindBlocker(wanted, this) is IBumpable bumped)
            bumped.OnBumped(this);

        if (TryCornerNudge(delta))
            return;

        // Merapat pas ke dinding: coba setengah langkah, seperempat, dst.
        // (setengah dari setengah, terus dibagi 2 sampai lebih kecil dari ~0,01 piksel) supaya
        // karakter tidak "mengambang" sedikit di depan dinding.
        float fraction = 0.5f;
        while (fraction > 0.01f)
        {
            if (CanStep(delta * fraction))
            {
                Position += delta * fraction;
                return;
            }
            fraction /= 2f;
        }
    }

    // Murni "pertanyaan": bolehkah kotak tabrakan menempati posisi yang digeser ini? Location
    // (CanOccupy) yang menjawab; posisi baru diubah setelah jawaban "ya".
    private bool CanStep(Vector2 step)
    {
        RectangleF target = CollisionBox;
        target.Offset(step.X, step.Y);
        return Location!.CanOccupy(target, this);
    }

    /// <summary>Gerak lurus tertahan sudut? Cari geseran samping terkecil (1..6 px) yang membuka jalan.</summary>
    private bool TryCornerNudge(Vector2 delta)
    {
        bool horizontal = delta.Y == 0;
        for (float nudge = 1; nudge <= CornerNudgePixels; nudge++)
        {
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector2 side = horizontal ? new Vector2(0, nudge * sign) : new Vector2(nudge * sign, 0);
                if (CanStep(side) && CanStep(side + delta))
                {
                    // geser maksimal 1 px per frame ke samping -> terasa halus, bukan teleport
                    Vector2 slide = horizontal ? new Vector2(0, sign) : new Vector2(sign, 0);
                    if (CanStep(slide))
                        Position += slide;
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Semua karakter digambar dengan pola nama yang sama: "awalan_arah_frame", contoh "player_down_2".</summary>
    // override abstract Draw milik GameObject (wajib, karena Character bukan lagi class "bentuk
    // bebas" — semua makhluk memang digambar dengan pola nama sprite yang sama). Satu method ini
    // otomatis dipakai Player DAN Npc berkat pewarisan; yang beda hanya SpritePrefix-nya.
    // Kalau sedang berpose aksi, akhiran frame diganti akhiran pose (ActionPoses.SpriteSuffix).
    // [MATERI 4 — Polymorphism] `override` mengganti Draw milik GameObject; Renderer memanggilnya lewat tipe dasar.
    public override void Draw(Graphics g, IAssetProvider assets)
    {
        string frame = Pose == ActionPose.None ? AnimationFrame.ToString() : ActionPoses.SpriteSuffix(Pose);
        string spriteKey = SpritePrefix + "_" + Facing.ToString().ToLower() + "_" + frame;
        Body.Draw(g, assets, spriteKey, SpriteBounds);
    }
}
