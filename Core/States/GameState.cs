// =====================================================================
// SUMMARY — GameState.cs
// Jenis: abstract class — kelas dasar (parent) untuk semua "mode" game (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: fondasi STATE PATTERN. Game hanya menyimpan SATU state aktif dan tiap frame
//   memanggil Update/Draw milik state itu, tanpa if-else bertumpuk "kalau sedang menu lakukan X,
//   kalau sedang bermain lakukan Y". Semua mode game (bermain, judul, jeda, toko, dialog, memancing,
//   minigame tanam, warp, ganti hari, tas, jurnal, kotak kirim) adalah subclass kelas ini.
// Ketergantungan: memakai Game (Core/Game.cs — referensi ke dunia, input, waktu, kamera) dan
//   Graphics (System.Drawing — kanvas GDI+ untuk Draw). Dipakai oleh: 13 kelas state di folder
//   Core/States/ (subclass), serta Core/Game.cs yang menyimpan _state dan memanggil methodnya.
// Materi PBO: abstract class & abstract member, virtual/override (dynamic dispatch), polymorphism,
//   komposisi (state has-a Game), hook method (Enter/Exit), constructor chaining (base).
// Materi kuliah (referensi): 4 Polymorphism; 7 Abstract Class, Interface, dan Class Library;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Kelas induk "mode" game (STATE PATTERN). Game hanya memanggil Update/Draw milik state aktif,
/// tanpa if-else bertumpuk. Sekarang ada 2 mode: bermain dan pergantian hari.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] GameState abstract: tidak bisa di-new; hanya mode konkret (PlayingState, ShopState, ...) yang dibuat.
// [MATERI 11 — Model, View, Controller] Tiap state adalah Controller untuk satu mode: mengatur Model dan meminta View menggambar.
public abstract class GameState
{
    // MATERI: STATE PATTERN — penjelasan bertahap:
    // (1) Apa itu: pola desain untuk program yang punya banyak "mode", dengan cara menjadikan SETIAP
    //     MODE satu class tersendiri, semuanya turunan dari satu abstract class dasar (kelas ini).
    // (2) Cara kerja: pemilik konteks (di sini Game) menyimpan SATU field `private GameState _state;`
    //     (lihat Core/Game.cs). Tiap frame Game hanya memanggil _state.Update() dan _state.Draw().
    //     Karena variabelnya bertipe kelas DASAR, objek subclass mana pun bisa menempatinya — saat
    //     mode ganti, cukup ganti isinya; kode Game tidak berubah. Inilah polymorphism (dynamic
    //     dispatch): method yang jalan = milik objek ASLI, bukan milik tipe variabel.
    // (3) Mengapa dipakai: game ini punya 13 mode. Tanpa state pattern, Game.Update harus berisi
    //     if-else bertumpuk "kalau sedang di toko → ..., kalau sedang dialog → ..." yang bercampur
    //     jadi satu method raksasa, dan tiap mode baru makin membebani. Dengan state pattern,
    //     menambah mode = menulis class baru di folder ini; Game hampir tidak perlu disentuh.
    // (4) Penerapan di kode ini: subclass-nya 13 (semua di Core/States/). SATU-SATUNYA pintu pindah
    //     mode adalah Game.ChangeState(stateBaru): state lama di-Exit(), field diganti, state baru
    //     di-Enter() — method itu di Core/Game.cs, pencariannya: grep "ChangeState(new ".
    // (5) Kenapa HARUS satu mode aktif (state machine): keyboard/mouse hanya boleh bermakna satu hal
    //     pada satu waktu — tombol C = "pakai alat" saat bermain, tapi = "beli" saat di toko, dan =
    //     "lanjut" saat dialog. Kalau dua mode aktif bersamaan, keduanya bisa bereaksi ke tombol yang
    //     sama (menutup dialog SEKALIGUS memakai alat). Dengan satu field _state yang selalu
    //     digantikan utuh lewat ChangeState, mode lama otomatis berhenti menerima input — bentrok
    //     mustahil terjadi. Inilah alasan game memilih state machine, bukan banyak flag boolean.
    //     (Inheritance/virtual/override/polymorphism dasar: lihat Entities/GameObject.cs.)

    // KOMPOSISI (has-a): setiap state "memegang" referensi Game — pintu ke semua layanan global
    // (Player, Input, Time, Camera, Toasts, ChangeState, ...). protected = hanya kelas ini dan
    // subclass-nya yang boleh membaca, kelas luar tidak. Pembahasan komposisi: lihat
    // Entities/Components/Stamina.cs.
    protected Game Game { get; }

    // Konstruktor WAJIB menerima Game: subclass memanggil `base(game)` (constructor chaining —
    // konstruktor induk dieksekusi lebih dulu sebelum isi subclass). Contoh: PlayingState.cs.
    protected GameState(Game game)
    {
        Game = game;
    }

    /// <summary>Dipanggil sekali saat state mulai aktif.</summary>
    // HOOK METHOD (virtual, isi default kosong): kesempatan state menyiapkan diri TEPAT SEKALI saat
    // masuk — di proyek ini hampir selalu: Game.Time.Pause() (jam berhenti) + SetMovementIntent(Zero)
    // (pemain berhenti jalan). virtual (bukan abstract) supaya state yang tidak butuh persiapan
    // tidak WAJIB meng-override. Dipanggil dari Game.ChangeState() di Core/Game.cs.
    public virtual void Enter() { }

    /// <summary>Dipanggil sekali saat state diganti.</summary>
    // Hook kebalikan Enter: membereskan diri SEBELUM digantikan. Di proyek ini hampir tidak ada yang
    // meng-override-nya: "pembersihan" justru dikerjakan Enter() milik state BERIKUTNYA (mis.
    // PlayingState.Enter() mem-Resume jam yang sebelumnya di-Pause oleh state menu).
    public virtual void Exit() { }

    // ABSTRACT METHOD: induk tidak menyediakan isi sama sekali → SETIAP subclass WAJIB menulis
    // logika per-framenya sendiri (kalau tidak, kode gagal compile — itulah "kontrak" abstract;
    // materi lengkap: Entities/GameObject.cs). Dipanggil Game.Update() tiap tick via dynamic
    // dispatch. deltaSeconds = detik sejak frame lalu, untuk gerak/animasi yang mulus.
    // [MATERI 4 — Polymorphism] `abstract` + dipanggil lewat GameState: versi Update milik state aktif yang dieksekusi (dynamic dispatch).
    public abstract void Update(float deltaSeconds);

    // Kembaran Update untuk menggambar: dipanggil Game.Draw() tiap repaint GDI+ (pembahasan
    // double buffering: Rendering/Renderer.cs). APA yang terlihat di layar sepenuhnya ditentukan
    // state aktif: bermain menggambar dunia+HUD, TitleState menggambar dunia+logo, dst.
    public abstract void Draw(Graphics g);
}
