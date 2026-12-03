// =====================================================================
// SUMMARY — TimeManager.cs
// Jenis: class (implements IUpdatable) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: jam & kalender game — memajukan menit game otomatis tiap frame, menghitung pingsan jam
//   02:00, menyediakan teks jam untuk HUD, dan mengganti tanggal saat tidur. Satu-satunya sumber kebenaran
//   "sekarang jam/tanggal berapa": objek lain membaca lewat Game.Time / Game.Date.
// Ketergantungan: memakai GameConfig (SecondsPerTenMinutes) dan GameDate; mengimplementasikan IUpdatable
//   (Interfaces/); dimiliki oleh Game (komposisi, Game.Time) dan di-update oleh PlayingState tiap frame
//   (terlihat: Game.Time.Update(deltaSeconds) di Core/States/PlayingState.cs).
// Materi PBO: interface sebagai kontrak (IUpdatable — pola sama di Interfaces/), encapsulation (private set),
//   GAME TICK dengan akumulasi delta time — konsep utama file ini, dijelaskan penuh di bawah; konversi satuan.
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library
// =====================================================================

namespace FarmGame.Systems;

/// <summary>
/// Jam dan kalender game. 10 menit di game = 7 detik nyata.
/// Hari dimulai 06:00. Jam 02:00 (= 26:00) pemain pingsan.
/// </summary>
// KONSEP UTAMA — WAKTU GAME & TICK (dijelaskan penuh di sini):
// (1) SKALA WAKTU: jam game tidak mengikuti jam dinding. Aturannya ada di GameConfig: 10 menit game = 7 detik
//     nyata (SecondsPerTenMinutes = 7). Satu hari bermain penuh (06:00 -> 26:00) = 1200 menit game = 840 detik
//     nyata (14 menit) kalau tanpa jeda menu.
// (2) TICK & DELTA TIME: game berjalan per FRAME dan panjang tiap frame (deltaSeconds, detik nyata) tidak
//     selalu sama. Karena itu jam TIDAK BOLEH "tambah 10 menit tiap frame". Caranya: AKUMULASI — Update()
//     menumpuk detik nyata di _timer; setiap kali tumpukan mencukupi satu tick (>= 7 detik), tumpukan
//     dikurangi 7 dan jam maju 10 menit. while (bukan if) dipakai supaya tetap benar bila satu frame
//     membawa sisa lebih dari satu tick. Inilah alasan TimeManager mengimplementasikan IUpdatable: kontrak
//     "punya method Update(float deltaSeconds)" yang dipanggil PlayingState tiap frame.
// (3) MENIT vs TANGGAL: TimeOfDay = menit sejak 00:00 dan BOLEH melewati 1440 (24:00) — jam 02:00 dini hari
//     disimpan sebagai 1560. Tanggal hanya berganti lewat StartNextDay() saat tidur, BUKAN otomatis lewat
//     tengah malam — hari "diperpanjang" sampai pemain tidur/pingsan (persis Stardew Valley).
// (4) PAUSE & PINGSAN: AddMinutes membatasi TimeOfDay maksimum PassOutMinutes; saat menyentuhnya Pause()
//     dipanggil — jam berhenti dan PlayingState-lah yang memicu pingsan (masuk DayEndState dengan
//     SleepReason.PassedOut). IsPaused juga dipakai saat menu/dialog terbuka supaya waktu tidak berjalan
//     diam-diam di belakang layar.
// (5) KALAU TANPA KELAS INI: tiap fitur (jam buka toko, tanaman, cahaya malam, admin panel) harus menghitung
//     waktunya sendiri dan bisa jadi tidak sepakat "jam berapa sekarang". Memusatkan waktu di satu objek =
//     satu kebenaran yang dibagi semua sistem.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `: IUpdatable` = TimeManager memenuhi kontrak "punya Update"; Game memanggilnya lewat interface.
public class TimeManager : IUpdatable
{
    // const: angka kunci sepanjang hari. PassOutMinutes = 26*60 = jam 02:00 dini hari (ditulis "26:00"
    // karena waktu melewati tengah malam tanpa mengganti tanggal).
    public const int DayStartMinutes = 6 * 60;    // 06:00
    public const int MidnightMinutes = 24 * 60;   // 24:00
    public const int PassOutMinutes = 26 * 60;    // 02:00 dini hari

    private float _timer;   // penghitung detik nyata

    // private set = tanggal hanya boleh diganti oleh kelas ini sendiri (Restore dari save / StartNextDay) —
    // encapsulation. Target expression `new(1, Season.Spring, 1)` = compiler tahu tipenya dari kiri.
    public GameDate Date { get; private set; } = new(1, Season.Spring, 1);

    /// <summary>Menit sejak 00:00 hari ini. Bisa lebih dari 1440 kalau sudah lewat tengah malam.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: waktu hanya maju lewat Update/Advance, tidak bisa dilompati dari luar.
    public int TimeOfDay { get; private set; } = DayStartMinutes;

    public bool IsPaused { get; private set; }

    public bool HasPassedOut => TimeOfDay >= PassOutMinutes;

    /// <summary>Teks jam, contoh "06:00", "01:30".</summary>
    public string ClockText => $"{TimeOfDay / 60 % 24:00}:{TimeOfDay % 60:00}";

    /// <summary>MVP 5: kembalikan tanggal & jam dari file simpanan.</summary>
    public void Restore(GameDate date, int timeOfDay)
    {
        Date = date;
        TimeOfDay = timeOfDay;
        _timer = 0;
    }

    public void Pause() => IsPaused = true;
    public void Resume() => IsPaused = false;

    // Tick utama (rincian di blok konsep atas): tumpuk detik nyata, tukar dengan menit game saat mencukupi.
    public void Update(float deltaSeconds)
    {
        if (IsPaused)
            return;

        _timer += deltaSeconds;
        while (_timer >= GameConfig.SecondsPerTenMinutes && !IsPaused)
        {
            _timer -= GameConfig.SecondsPerTenMinutes;
            AddMinutes(10);
        }
    }

    /// <summary>Majukan jam. Public supaya bisa dipakai panel admin (+1 jam).</summary>
    // Math.Max... di sini Math.Min = batas ATAS: jam tidak pernah lewat dari 02:00 (PassOutMinutes).
    public void AddMinutes(int minutes)
    {
        TimeOfDay = Math.Min(TimeOfDay + minutes, PassOutMinutes);
        if (HasPassedOut)
            Pause();   // jam berhenti, PlayingState akan memicu pingsan
    }

    /// <summary>Pindah ke pagi hari berikutnya (dipanggil saat tidur).</summary>
    // Dipanggil Game.EndDay saat tidur. Date.NextDay() MENGEMBALIKAN objek tanggal baru (GameDate immutable,
    // lihat Systems/GameDate.cs), lalu jam direset ke 06:00 dan sisa tumpukan tick dibuang.
    public void StartNextDay()
    {
        Date = Date.NextDay();
        TimeOfDay = DayStartMinutes;
        _timer = 0;
    }
}
