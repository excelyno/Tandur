// =====================================================================
// SUMMARY — GameObject.cs
// Jenis: abstract class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kelas induk (base class) SEMUA benda di dunia game — pemain, NPC, burung,
//   kupu-kupu, batu, pohon, rumah. Menyimpan yang dipakai bersama: posisi, hitbox (kotak
//   tabrakan), urutan gambar, dan kontrak Update/Draw.
// Ketergantungan: mengimplementasikan IUpdatable & IDrawable (Interfaces/), memakai GameLocation,
//   TileMap, IAssetProvider; dipakai oleh Character (→ Player, Npc), Bird, Butterfly, dan semua
//   World/Objects — semuanya dipanggil dari GameLocation & Renderer.
// Materi PBO: inheritance (pewarisan), base class, abstract class, virtual/override, protected,
//   polymorphism.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
// (File INI penjelasan penuh untuk konsep inheritance dasar, virtual/override, protected, dan
// base class. File lain cukup merujuk ke sini.)
// KONSEP 1 — INHERITANCE DASAR (PEWARISAN)
// (1) Apa itu: class anak mewarisi anggota (field, property, method) dari class induk dengan
//     tanda titik dua: `class Anak : Induk`. Anak otomatis punya semua anggota induk, lalu boleh
//     menambah anggota baru atau MENIMPA (override) anggota yang ditandai virtual/abstract.
// (2) Cara kerja: saat `new Bird(...)` dijalankan, bagian induk dibuat lebih dulu (constructor
//     GameObject jalan sebelum constructor Bird). Objeknya adalah Bird sekaligus GameObject,
//     jadi bisa disimpan di variabel/list bertipe GameObject.
// (3) Mengapa dipakai di sini: hampir semua benda dunia berbagi kebutuhan yang sama — punya
//     posisi, punya hitbox, di-update tiap frame, digambar dengan urutan tertentu. Logika itu
//     ditulis SEKALI di sini. GameLocation cukup menyimpan kumpulan GameObject dan memanggil
//     Update()/Draw() tanpa peduli jenisnya — inilah polymorphism (satu panggilan, banyak perilaku).
// (4) Penerapan di kode: `class Bird : GameObject` (Entities/Bird.cs),
//     `class Butterfly : GameObject` (Entities/Butterfly.cs), dan
//     `abstract class Character : GameObject` (Entities/Character.cs) yang menjadi induk
//     bertingkat bagi Player dan Npc.
// (5) Mini contoh / tanpa inheritance: tanpa kelas induk, Bird, Butterfly, dan Npc masing-masing
//     menyalin-tempel "Position, HitboxSize, Bounds, ..." — duplikasi, mudah tidak konsisten.
//     Mini: class Hewan { public virtual void Suara() {} } ; class Kucing : Hewan
//     { public override void Suara() {} } — Hewan h = new Kucing(); h.Suara(); // versi Kucing.
//
// KOSAKATA KUNCI (file lain cukup merujuk ke sini):
// - BASE CLASS (kelas induk): GameObject di file ini; penyedia anggota yang diwariskan.
// - DERIVED / CHILD CLASS (kelas turunan): class yang mewarisi, mis. Bird, Character, Player.
// - ABSTRACT CLASS: keyword `abstract` pada class = TIDAK bisa di-new langsung
//   (`new GameObject()` gagal compile). Maknanya: "konsep umum saja; benda nyata harus jenis
//   spesifiknya".
// - ABSTRACT MEMBER: method/property `abstract` = TANPA ISI di induk; WAJIB di-override oleh
//   semua turunan konkret (lihat HitboxSize dan Draw di bawah). Lupa? Compiler yang menegur.
// - VIRTUAL/OVERRIDE: member `virtual` = punya isi default yang BOLEH ditimpa turunan dengan
//   `override`. Saat dipanggil lewat referensi induk, C# menjalankan versi override PALING BAWAH
//   (dynamic dispatch) — inti polymorphism. Penjelasan penuh di komentar IsSolid di bawah.
// - PROTECTED: modifier akses — hanya class ini dan TURUNANNYA yang boleh mengakses (public =
//   siapa saja, private = class itu sendiri saja). Contoh di sini: setter Position; di
//   Entities/Character.cs: constructor, method Move, property SpritePrefix.
namespace FarmGame.Entities;

/// <summary>
/// Kelas induk SEMUA benda di dunia game (player, NPC, batu, pohon, dll).
/// Position = pojok kiri-atas HITBOX (area tabrakan), dalam piksel logis.
/// Kelas ini abstract: tidak bisa di-new langsung, harus lewat turunannya.
/// </summary>
// --- KONSEP: INHERITANCE (PEWARISAN) & BASE CLASS ---
// GameObject adalah BASE CLASS (kelas induk): class yang menjadi "cetakan dasar" bagi class lain.
// Cara mewarisi: tulis `class Turunan : GameObject` — turunan otomatis mendapat SEMUA member
// non-private milik induk (Position, Bounds, Update, ...), jadi kode yang sama tidak perlu
// disalin ke tiap file. Di proyek ini rantainya bertingkat: GameObject → Character → Player/Npc
// (penjelasan lapisan Character: lihat Entities/Character.cs), dan GameObject → Bird/Butterfly.
// --- KONSEP: ABSTRACT CLASS ---
// `abstract` pada class = tidak boleh di-new langsung (`new GameObject()` = error saat compile):
// "benda generik" tanpa bentuk tidak berguna, hanya turunan konkret yang dibuat. Berbeda dengan
// interface (folder Interfaces/), abstract class boleh menyimpan field dan method yang sudah
// berisi kode, bukan hanya daftar kontrak.
// [MATERI 3 — Inheritance dan Class Diagram] GameObject adalah AKAR class diagram: Character, Bird, Butterfly, dan semua WorldObject mewarisinya.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract` = tidak bisa di-new; `: IUpdatable, IDrawable` = memenuhi dua kontrak interface.
public abstract class GameObject : IUpdatable, IDrawable
// `: IUpdatable, IDrawable` = GameObject mengimplementasikan DUA interface sekaligus:
// IUpdatable (punya Update tiap frame) dan IDrawable (punya Draw saat render). Satu class hanya
// boleh punya SATU class induk, tapi boleh memenuhi BANYAK kontrak interface sekaligus.
{
    // Vector2 = struktur dua float (X, Y) dari System.Numerics, dipakai untuk posisi dunia karena
    // gerak butuh pecahan (mis. 0,5 piksel per frame); Point (int) hanya cocok untuk piksel layar.
    // --- KONSEP: PROTECTED (pada setter properti) ---
    // { get; protected set; } = boleh DIBACA siapa saja (public get), tapi hanya boleh DIUBAH oleh
    // class ini sendiri dan turunannya. protected = tingkat akses antara private (hanya class ini)
    // dan public (semua class): "untuk anak-cucu class ini". Tanpa itu, kode luar bisa
    // mementeleportasi benda seenaknya tanpa lewat logika tabrakan.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `protected set` membatasi perubahan posisi hanya lewat class ini/turunannya, bukan dari luar.
    public Vector2 Position { get; protected set; }

    // Tanda `?` = nullable reference: boleh bernilai null. Benda yang belum dimasukkan ke dunia
    // (GameLocation.Add) belum punya lokasi; compiler memaksa memeriksa null sebelum dipakai.
    /// <summary>Lokasi tempat benda ini berada. Diisi oleh GameLocation.Add().</summary>
    public GameLocation? Location { get; set; }

    // --- KONSEP: MEMBER ABSTRACT ---
    // `abstract` pada member = WAJIB dioverride oleh turunan; base class sengaja tidak memberi isi.
    // Ukuran hitbox tiap benda berbeda (burung 8x4, pohon besar), jadi tidak ada nilai default yang
    // masuk akal. Kalau turunan lupa menulis override-nya, program tidak bisa di-compile.
    /// <summary>Ukuran area tabrakan. WAJIB ditentukan oleh kelas turunan.</summary>
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract` member: base class hanya mendeklarasikan, turunan WAJIB mengisi.
    public abstract SizeF HitboxSize { get; }

    /// <summary>Apakah benda ini menghalangi benda lain? Default: tidak.</summary>
    // --- KONSEP: VIRTUAL / OVERRIDE (inti polymorphism) ---
    // `virtual` = member yang BOLEH ditimpa turunan lewat `override`, dan sudah punya isi default.
    // Defaultnya ditulis dengan "expression-bodied property" (`=> nilai`; sama saja dengan
    // `get { return false; }` tetapi ringkas). Contoh pemakaiannya di proyek: Character menulis
    // `public override bool IsSolid => true;` (makhluk saling menabrak) dan Player menulis
    // `public override RectangleF SpriteBounds ...`. Saat kode luar memanggil `obj.IsSolid`, C#
    // memilih versi milik TIPE ASLI objek saat program berjalan (runtime) — inilah polymorphism:
    // panggilan yang sama, perilaku berbeda sesuai class asli objeknya.
    // Kalau IsSolid tidak virtual, semua benda memakai versi GameObject (false) = tidak ada yang
    // bisa ditabrak. Keyword pasangannya: induk pakai `virtual`, turunan pakai `override`.
    public virtual bool IsSolid => false;

    // Computed property (properti hitungan): tidak menyimpan data, dihitung ulang setiap dibaca.
    // Bounds = kotak RectangleF (persegi berkoordinat float) dari posisi + ukuran hitbox.
    public RectangleF Bounds => new(Position.X, Position.Y, HitboxSize.Width, HitboxSize.Height);

    /// <summary>
    /// MVP 5: kotak tabrakan yang SEBENARNYA dipakai saat berjalan. Default = Bounds.
    /// Turunan boleh mengecilkannya (pohon: hanya batang, lampu: hanya tiang) supaya terasa pas,
    /// seperti di game sungguhan: gambar boleh besar, tapi yang menabrak hanya "kaki"-nya.
    /// </summary>
    // Virtual lagi (pola sama dengan IsSolid di atas): default boleh diganti turunan.
    public virtual RectangleF CollisionBox => Bounds;

    /// <summary>MVP 5: jadi tembus pandang kalau pemain berjalan di belakangnya (atap rumah, daun pohon).</summary>
    // Virtual karena hanya SEBAGIAN benda (atap, daun) butuh perilaku ini; pasangannya Opacity
    // di bawah yang diturunkan Renderer saat pemain berjalan di belakangnya.
    public virtual bool FadesWhenBehind => false;

    /// <summary>MVP 5: tingkat kelihatan saat ini (1 = penuh). Diatur Renderer pelan-pelan, bukan langsung.</summary>
    // Bukan virtual: setiap objek punya Opacity miliknya sendiri, diatur Renderer dari luar.
    // `= 1f` = field initializer: nilai awal tanpa perlu menulis constructor.
    public float Opacity { get; set; } = 1f;

    // Dua properti hitungan siap pakai: titik tengah benda, dan tile (kotak peta) tempat benda
    // berada — TileMap.WorldToTile membagi koordinat piksel dengan ukuran satu tile.
    // Bagi dengan 2f (float) bukan 2 (int): pembagian bulat membuang angka di belakang koma.
    public Vector2 Center => new(Position.X + HitboxSize.Width / 2f, Position.Y + HitboxSize.Height / 2f);

    public Point TilePosition => new(TileMap.WorldToTile(Center.X), TileMap.WorldToTile(Center.Y));

    /// <summary>Area gambar. Default sama dengan hitbox; Character membuatnya lebih tinggi.</summary>
    public virtual RectangleF SpriteBounds => Bounds;
    // (override di Character: gambar 16x32 lebih tinggi dari hitbox 12x8.)

    // Virtual lagi: urutan menggambar memakai "painter's algorithm" — benda yang Y-nya lebih besar
    // (lebih ke bawah layar) digambar lebih akhir sehingga tampak berdiri di depan benda lain.
    /// <summary>Y bagian bawah hitbox. Benda yang lebih "ke bawah" digambar belakangan (tampil di depan).</summary>
    /// MVP 1: virtual, supaya HoeDirt bisa selalu digambar paling bawah.
    // (int) = cast eksplisit float -> int.
    public virtual int DrawOrder => (int)Bounds.Bottom;

    // Method biasa (bukan virtual): sekadar set posisi tanpa logika; dipakai saat objek baru
    // dibuat, atau saat burung mendarat di tempat acak (Entities/Bird.cs).
    /// <summary>Pindah langsung tanpa cek tabrakan (dipakai saat spawn).</summary>
    public void PlaceAt(Vector2 position) => Position = position;

    /// <summary>Default tidak melakukan apa-apa. Turunan boleh menimpa (override).</summary>
    // Virtual dengan isi KOSONG: benda yang tidak bergerak (batu, rumah) tidak perlu override
    // apa pun — itulah gunanya default kosong; makhluk hidup (Player, Npc, Bird, Butterfly)
    // menimpanya dengan perilaku masing-masing (contoh terlihat di Entities/Butterfly.cs).
    // deltaSeconds = lama satu frame dalam detik, supaya kecepatan "per detik" tetap benar
    // di komputer cepat maupun lambat (FPS berbeda).
    // [MATERI 4 — Polymorphism] `virtual` memberi default; turunan boleh `override` — pemanggilan lewat GameObject memilih versi objek sebenarnya.
    public virtual void Update(float deltaSeconds) { }

    /// <summary>MVP 4: bayangan di tanah, digambar sebelum SEMUA objek. Default: tidak ada (sprite sudah punya bayangan).</summary>
    // Virtual, default kosong; hanya benda tertentu yang override. Bayangan digambar terpisah
    // (sebelum semua objek) supaya tidak menutupi benda lain.
    public virtual void DrawShadow(Graphics g) { }

    /// <summary>Cara menggambar. WAJIB ditulis oleh kelas turunan.</summary>
    // Abstract lagi (lihat komentar HitboxSize): wajib dioverride, karena base class tidak bisa
    // menebak sprite tiap turunan. Kesimpulan pola class ini: yang SAMA untuk semua benda
    // (posisi, hitbox, urutan gambar) ditulis sekali di sini; yang KHAS tiap benda diserahkan ke
    // turunan lewat abstract (wajib dioverride) atau virtual (boleh ditimpa, ada default).
    public abstract void Draw(Graphics g, IAssetProvider assets);
}
