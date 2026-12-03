// =====================================================================
// SUMMARY — Tween.cs (abstract class Tween + 5 turunan + static class Ease)
// Jenis: abstract class Tween; turunannya PopTween, HopTween, WiggleTween, SquashTween, LeanTween; ditambah
//   Ease (static class berisi fungsi easing) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: fondasi animasi pendek: "sesuatu yang berubah selama beberapa detik". Kelas dasar
//   menyimpan durasi & waktu berjalan (progres 0..1); kelas turunan mengubah progres jadi efek gambar
//   (gepeng, lompat, goyang, condong).
// Ketergantungan: memakai Pose (Animation/Animator.cs); dipakai oleh Animator, Player (ayunan alat),
//   FishingState, HoeDirt (tanaman), HUD, dsb.
// Materi PBO: abstract class & abstract method, inheritance + override, encapsulation, polymorphism,
//   dan INTERPOLASI / EASING — konsep utama file ini, dijelaskan penuh di bawah.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================

namespace FarmGame.Animation;

/// <summary>
/// ABSTRAKSI: "sesuatu yang berubah selama beberapa detik" (lompat, membal, goyang).
/// Tween hanya tahu waktunya sendiri. Apa efeknya ke gambar ditentukan kelas turunan lewat ApplyTo().
/// Animator memanggil ApplyTo() tanpa tahu jenis tween-nya (POLIMORFISME).
/// </summary>
// KONSEP UTAMA — INTERPOLASI & EASING (dijelaskan penuh di sini):
// (1) INTERPOLASI = menghitung nilai di ANTARA dua keadaan. Contoh: lompatan 4 piksel selama 0,3 detik tidak
//     berpindah sekali jepret; tiap frame dihitung "sekarang sudah naik berapa?" dari kemajuan waktunya.
//     Kuncinya satu angka: PROGRES dari 0 (baru mulai) menuju 1 (selesai).
// (2) TWEEN ("in-between" = "di antara") = animasi antara dua keadaan. Kelas Tween menyimpan DURASI dan waktu
//     yang sudah berjalan (ElapsedSeconds). Tiap frame Animator memanggil Update() -> Elapsed bertambah ->
//     Progress = Elapsed / Duration. Nilai yang tampak berubah-ubah di layar = fungsi dari Progress.
// (3) EASING = kurva yang MENGLENGKUNGKAN progres supaya gerak terasa alami. Progres linear (garis lurus)
//     terasa kaku seperti robot. Contoh di static class Ease di bawah: OutCubic (cepat lalu melambat —
//     mendarat lembut), InOutSine (pelan-cepat-pelan), OutBack (sedikit kebablasan lalu kembali — ayunan yang
//     "nendang"). Rumus turunan tween di file ini juga sering memakai gelombang sin(Progress * PI * n):
//     mulai 0, naik, kembali ke 0 — pas untuk efek naik-turun yang selalu berakhir rapi di posisi awal.
// (4) PENERAPAN (pola abstract + polymorphism): Tween ABSTRACT — punya kerangka (durasi, progres) tetapi
//     TIDAK menentukan efeknya; method abstract ApplyTo(Pose) WAJIB di-override turunan. Animator memanggil
//     ApplyTo() tanpa tahu jenis tween-nya — tiap tween bereaksi dengan caranya sendiri (polymorphism).
//     Kalau konsep ini tidak ada: setiap benda (pemain, tanaman, ikan) harus menulis sendiri timer + rumus
//     animasinya — kode terduplikasi di mana-mana.
// [MATERI 3 — Inheritance dan Class Diagram] Tween adalah induk PopTween/HopTween/WiggleTween/SquashTween/LeanTween.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract`: Tween tidak bisa di-new; hanya efek konkretnya.
public abstract class Tween
{
    /// <summary>Lama animasi (detik).</summary>
    // get-only: durasi ditetapkan SEKALI lewat constructor dan tidak bisa diubah setelahnya (immutable).
    public float DurationSeconds { get; }

    /// <summary>Sudah berjalan berapa detik. Hanya Tween sendiri yang memajukannya (ENKAPSULASI).</summary>
    // private set = hanya kelas Tween yang boleh mengubah waktu berjalan ini; luar hanya bisa membaca.
    public float ElapsedSeconds { get; private set; }

    public bool IsDone => ElapsedSeconds >= DurationSeconds;

    /// <summary>0 = baru mulai, 1 = selesai.</summary>
    // protected = hanya bisa diakses class ini + TURUNANNYA (bukan sembarang kelas).
    // Durasi <= 0 dicek dulu supaya tidak terjadi pembagian nol (bug klasik interpolasi).
    protected float Progress => DurationSeconds <= 0 ? 1f : ElapsedSeconds / DurationSeconds;

    /// <summary>Kuat efek: penuh di awal lalu habis di akhir (supaya berhenti halus).</summary>
    protected float FadeOut => 1f - Progress;

    // protected constructor: kelas abstrak tidak bisa di-new langsung; constructor ini dipanggil oleh kelas
    // turunan lewat ": base(durationSeconds)" (terlihat di PopTween dll. di bawah).
    protected Tween(float durationSeconds)
    {
        DurationSeconds = durationSeconds;
    }

    // Math.Min menjaga Elapsed tidak pernah melewati durasi (maksimal tepat "selesai").
    public void Update(float deltaSeconds) => ElapsedSeconds = Math.Min(DurationSeconds, ElapsedSeconds + deltaSeconds);

    /// <summary>Tambahkan efek tween ini ke pose gambar. WAJIB diisi turunan.</summary>
    // Abstract method: TANPA isi (tanpa kurung kurawal), dan SEMUA turunan WAJIB mengisinya lewat override —
    // kalau tidak, program tidak bisa di-compile. Inilah "kontrak" yang memaksa tiap tween punya efek.
    // [MATERI 4 — Polymorphism] `abstract` + `override`: Animator memanggil ApplyTo lewat Tween, versi turunan yang berjalan.
    public abstract void ApplyTo(Pose pose);
}

/// <summary>Membal: gepeng melebar lalu kembali (squash &amp; stretch). Untuk tanaman baru tumbuh, ikan tertangkap.</summary>
public class PopTween : Tween
{
    private readonly float _strength;

    public PopTween(float strength = 0.35f, float durationSeconds = 0.35f) : base(durationSeconds)
    {
        _strength = strength;
    }

    public override void ApplyTo(Pose pose)
    {
        // Gelombang PENUH sin(Progress * 2π): 0 -> naik -> balik 0 -> turun -> balik 0 = gepeng melebar lalu
        // kembali; dikali FadeOut supaya berakhir mulus, bukan terpotong mendadak.
        float wave = MathF.Sin(Progress * MathF.PI * 2f) * _strength * FadeOut;
        pose.ScaleX *= 1f + wave;
        pose.ScaleY *= 1f - wave;
    }
}

/// <summary>Lompat kecil ke atas lalu turun.</summary>
public class HopTween : Tween
{
    private readonly float _heightPixels;

    public HopTween(float heightPixels = 4f, float durationSeconds = 0.3f) : base(durationSeconds)
    {
        _heightPixels = heightPixels;
    }

    // sin(Progress * π) = SETENGAH gelombang: 0 -> puncak -> 0 = naik lalu turun kembali ke tanah.
    public override void ApplyTo(Pose pose) => pose.OffsetY -= MathF.Sin(Progress * MathF.PI) * _heightPixels;
}

/// <summary>Goyang kiri-kanan dari pangkal (tanaman senang disiram, tanaman dipanen).</summary>
public class WiggleTween : Tween
{
    private readonly float _degrees;

    public WiggleTween(float degrees = 10f, float durationSeconds = 0.5f) : base(durationSeconds)
    {
        _degrees = degrees;
    }

    // sin(Progress * 6π) = TIGA ayunan kiri-kanan selama durasinya; FadeOut membuat goyangan makin mereda.
    public override void ApplyTo(Pose pose) => pose.AngleDegrees += MathF.Sin(Progress * MathF.PI * 6f) * _degrees * FadeOut;
}

/// <summary>Tertekan ke bawah sebentar (badan pemain saat mencangkul / mengayun).</summary>
public class SquashTween : Tween
{
    private readonly float _amount;

    public SquashTween(float amount = 0.18f, float durationSeconds = 0.22f) : base(durationSeconds)
    {
        _amount = amount;
    }

    public override void ApplyTo(Pose pose)
    {
        float squash = MathF.Sin(Progress * MathF.PI) * _amount;
        pose.ScaleY *= 1f - squash;
        pose.ScaleX *= 1f + squash * 0.6f;
    }
}

/// <summary>Badan condong ke depan sebentar (ikut ayunan alat).</summary>
public class LeanTween : Tween
{
    private readonly float _degrees;

    public LeanTween(float degrees = 6f, float durationSeconds = 0.25f) : base(durationSeconds)
    {
        _degrees = degrees;
    }

    public override void ApplyTo(Pose pose) => pose.AngleDegrees += MathF.Sin(Progress * MathF.PI) * _degrees;
}

/// <summary>
/// Kurva kecepatan (0..1 -> 0..1) supaya gerak tidak kaku seperti robot.
/// OutCubic = cepat lalu melambat (hantaman). InOutSine = pelan-cepat-pelan (menuang, kembali ke posisi).
/// OutBack = sedikit kebablasan lalu kembali (ayunan yang "nendang").
/// </summary>
// Fungsi EASING murni: input t (0..1) -> output yang melengkung (0..1; OutBack boleh sedikit lewat 1/0 —
// itulah "kebablasan"-nya). static class: tidak perlu objek, cukup dipanggil Ease.OutCubic(0.5f).
// Math.Clamp menjaga input tetap di 0..1. Dipakai luas di proyek: ayunan alat pemain (Entities/Player.cs),
// kartu ikan, HUD, tampilan minigame.
public static class Ease
{
    public static float OutCubic(float t) => 1f - MathF.Pow(1f - Math.Clamp(t, 0f, 1f), 3f);

    public static float InOutSine(float t) => (1f - MathF.Cos(Math.Clamp(t, 0f, 1f) * MathF.PI)) / 2f;

    public static float OutBack(float t)
    {
        t = Math.Clamp(t, 0f, 1f) - 1f;
        const float overshoot = 1.7f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }
}
