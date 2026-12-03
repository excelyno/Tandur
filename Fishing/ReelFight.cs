// =====================================================================
// SUMMARY — ReelFight.cs
// Jenis: class (logika murni, tanpa gambar) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mesin state tarik-ulur ikan. Tahan tombol = gulung (Distance turun, Tension naik),
//   lepas = ulur (Tension turun, Distance naik). Senar putus bila tegang > 100% terlalu lama, ikan lepas
//   bila kendur terlalu lama, menang bila Distance = 0. Semua angka hanya diubah dari dalam kelas ini.
// Ketergantungan: memakai FishBehavior/FishData (Fishing/) dan Math.Clamp (BCL); dipakai oleh
//   Core/States/FishingState.cs (Controller: membuat Fight saat Bite, meneruskan UseToolHeld ke Update,
//   mengecek IsSnapped/IsEscaped/IsCaught), UI/FishingView.cs (View: membaca Tension/Distance/FishPull),
//   Tests/ReelFightTests.cs.
// Materi PBO: polimorfisme lewat abstract FishBehavior, komposisi, enkapsulasi (private set + timer internal),
//   state machine berdasarkan flag hasil, MVC (Model logika murni).
// Materi kuliah (referensi): 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Fishing;

// [MATERI 11 — Model, View, Controller] ReelFight = Model (angka & aturan murni); FishingState = Controller yang meneruskan input; FishingView = View yang hanya membaca angkanya.
// Catatan: stamina/energi BUKAN milik ReelFight — biaya lempar ada di FishingState, cadangan tenaga ada di Player.Stamina; di sini yang dijaga hanya tegangan senar.
/// <summary>
/// Tarik-ulur ikan (logika saja, tanpa gambar). Menggantikan minigame jarum lama.
///   - Tahan tombol = gulung: ikan mendekat, tapi senar makin TEGANG.
///   - Lepas tombol = ulur: senar mengendur, ikan menjauh sedikit.
///   - Tegang lebih dari 100% terlalu lama = senar PUTUS.
///   - Kendur hampir 0% terlalu lama = ikan LEPAS.
///   - Jarak 0 = ikan tertangkap.
/// Semua angka hanya bisa diubah dari dalam kelas ini (ENKAPSULASI). FishingView cukup membacanya.
/// </summary>
public class ReelFight
{
    // Nilai yang boleh dibaca View untuk menggambar zona aman/merah: tiga konstanta publik.
    public const float SnapAfterSeconds = 0.6f;     // berapa lama boleh di atas 100% sebelum putus
    public const float EscapeAfterSeconds = 2.5f;   // berapa lama boleh kendur sebelum ikan lepas
    public const float SlackLimit = 0.1f;           // di bawah ini = kendur

    // private const = aturan internal; View tidak perlu tahu kecepatan pastinya.
    private const float ReelSpeed = 0.22f;          // jarak per detik saat menggulung
    private const float SlackRecovery = 0.9f;       // tegangan turun per detik saat mengulur

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Field bertipe abstract FishBehavior: objek konkret (CalmFish/DartFish/...) disuntikkan FishingState lewat konstruktor, kelas ini tidak pernah mengetahui gaya ikan secara langsung.
    private readonly FishBehavior _behavior;
    private readonly float _fishStrength;           // ikan susah = tarikannya lebih kuat
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Dua timer ini tersembunyi: hanya Update yang boleh menghitung dan meresetnya; dari luar tidak bisa "diselamatkan" dengan mengubahnya.
    private float _tooTightSeconds;
    private float _tooSlackSeconds;

    // "Posisi ikan vs bar": Distance 1 = ikan di ujung, turun ke 0 = di tangan; Tension = penunjuk tegangan 0..1,3 yang digambar FishingView.
    /// <summary>1 = ikan jauh, 0 = sudah di tangan.</summary>
    public float Distance { get; private set; } = 1f;

    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set` = jendela baca untuk FishingView; hanya method di kelas ini yang boleh menulis, jadi aturan tidak bisa ditimpa View.
    /// <summary>0..1.3. Di atas 1 = zona merah.</summary>
    public float Tension { get; private set; } = 0.35f;

    /// <summary>Tarikan ikan sekarang 0..1 (untuk animasi ikan meronta).</summary>
    public float FishPull { get; private set; }

    public float ElapsedSeconds { get; private set; }
    public bool IsReeling { get; private set; }
    public bool IsSnapped { get; private set; }
    public bool IsEscaped { get; private set; }
    // Flag TURUNAN (computed): tidak disimpan, dihitung ulang dari angka di atas tiap kali dibaca.
    public bool IsCaught => Distance <= 0f;
    public bool IsOver => IsCaught || IsSnapped || IsEscaped;
    // Delegasi ke gaya ikan: informasi lompat dan nama gaya "diteruskan", bukan dihitung ulang di sini.
    public bool IsFishJumping => _behavior.IsJumpingAt(ElapsedSeconds);
    public string StyleName => _behavior.DisplayName;

    /// <summary>Bahaya putus: dipakai untuk getar &amp; warna merah.</summary>
    public bool IsDanger => Tension > 0.85f;

    // Dependency injection lewat konstruktor: FishingState mengirim Fish.CreateBehavior() + Fish.Difficulty.
    // difficulty 1 -> 0,48 (ramah anak), difficulty 5 -> 1,00 (tarikan maksimal).
    public ReelFight(FishBehavior behavior, int difficulty)
    {
        _behavior = behavior;
        _fishStrength = 0.35f + 0.13f * difficulty;   // difficulty 1 = 0,48 (ramah anak) ... 5 = 1,0
    }

    // Satu-satunya jalan masuk state: deltaSeconds dari game loop, holdingReel = input UseToolHeld (ditahan/dilepas).
    // State machine: sekali IsOver bernilai benar, Update tidak melakukan apa-apa lagi (terminal state).
    public void Update(float deltaSeconds, bool holdingReel)
    {
        if (IsOver)
            return;

        ElapsedSeconds += deltaSeconds;
        IsReeling = holdingReel;
        // [MATERI 4 — Polymorphism] Dynamic dispatch: panggilan ini masuk ke PullAt milik CalmFish/DartFish/JumperFish/DiverFish; ReelFight tidak pernah mengecek `is JumperFish` dan karenanya tidak perlu diubah saat gaya baru ditambahkan.
        FishPull = _behavior.PullAt(ElapsedSeconds);
        // kekuatan gaya ikan diskalakan difficulty
        float pull = FishPull * _fishStrength;

        // Input tahan/tarik: tahan = gulung (mendekat + tegang), lepas = ulur (mengendur + menjauh).
        if (holdingReel)
        {
            // Ikan yang kuat menaikkan tegangan lebih cepat dan memperlambat laju gulung.
            Tension += (0.35f + pull * 0.9f) * deltaSeconds;
            Distance -= ReelSpeed * (1f - pull * 0.6f) * deltaSeconds;
        }
        else
        {
            // Melepas tombol menurunkan tegangan; ikan memanfaatkannya untuk menjauh sedikit.
            Tension -= SlackRecovery * deltaSeconds;
            Distance += pull * 0.12f * deltaSeconds;
        }

        // Invariant: Clamp menjaga angka tetap di rentang sah meski delta besar (mis. frame tersendat).
        Tension = Math.Clamp(Tension, 0f, 1.3f);
        Distance = Math.Clamp(Distance, 0f, 1f);

        // Timer bukan langsung "putus/lepas", tetapi akumulasi durasi: harus melewati ambang batas dulu.
        _tooTightSeconds = Tension > 1f ? _tooTightSeconds + deltaSeconds : 0f;
        _tooSlackSeconds = Tension < SlackLimit ? _tooSlackSeconds + deltaSeconds : 0f;

        // Kemenangan/kegagalan: FishingState membaca tiga flag ini untuk memutus fase Leaping / Finish.
        if (_tooTightSeconds >= SnapAfterSeconds)
            IsSnapped = true;
        else if (_tooSlackSeconds >= EscapeAfterSeconds)
            IsEscaped = true;
    }
}
