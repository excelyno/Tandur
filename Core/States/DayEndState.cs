// =====================================================================
// SUMMARY — DayEndState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: layar tidur & ringkasan hari. Pemain tidur → layar memudar gelap, Game.EndDay()
//   diproses TEPAT SEKALI (jual isi kotak kirim, ganti tanggal, tanaman tumbuh, pulihkan energi, simpan
//   otomatis — urutannya di Core/Game.cs), hasilnya objek DaySummary ditampilkan sebagai layar ringkasan,
//   lalu layar terang dan pulang bermain. Energi bangun tergantung SleepReason (pingsan = pulih lebih sedikit).
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Time, Input, EndDay,
//   ChangeState, Hud.DrawFade/DrawDaySummary), SleepReason + DaySummary (Systems/). Dipakai oleh:
//   Game.RequestSleep() (Core/Game.cs) yang dipanggil kasur (World/Objects/Furniture.cs), pingsan jam
//   02:00 (PlayingState.cs langkah 5), dan perintah admin (Admin/AdminCommand.cs). Keluar: PlayingState.
// Materi PBO: inheritance + override, komposisi, NESTED ENUM + state machine 3 fase, nullable reference
//   (DaySummary?), phase-guard "jalankan tepat sekali", const.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode pergantian hari, urutannya:
///   1. FadeOut  : layar pelan-pelan gelap
///   2. (sekali)  : Game.EndDay() -> jual barang, ganti tanggal, tanaman tumbuh
///   3. Summary  : tampilkan ringkasan, tunggu Enter / C
///   4. FadeIn   : layar terang lagi, kembali ke PlayingState
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] DayEndState : GameState — pergantian hari adalah mode tersendiri, bukan kode tidur yang ditumpuk di PlayingState.
// [MATERI 11 — Model, View, Controller] DayEndState = Controller malam: memanggil EndDay (Model), mengatur fase, Hud menggambar ringkasan (View).
public class DayEndState : GameState
{
    // Enum privat = state machine KECIL di dalam state besar. Fase hanya dipakai kelas ini, jadi
    // tidak perlu diekspos; menyimpannya sebagai enum lebih aman daripada tiga bool yang bisa saling
    // bertentangan (mis. FadeOut dan FadeIn true bersamaan).
    private enum Phase { FadeOut, Summary, FadeIn }

    private const float FadeSeconds = 0.8f;
    private const float MinSummarySeconds = 0.5f;   // supaya ringkasan tidak langsung terlewat

    // _reason = alasan tidur (Normal/PassedOut) dari RequestSleep; memengaruhi energi saat bangun.
    // _timer = detik sejak fase sekarang mulai; _summary = hasil EndDay, null selama fade out.
    private readonly SleepReason _reason;
    private Phase _phase = Phase.FadeOut;
    private float _timer;
    private DaySummary? _summary;

    // Konstruktor menyimpan alasan tidur; tidak ada kerja berat di sini — EndDay baru dipanggil
    // setelah layar selesai menggelap (lihat Update), supaya perubahan dunia tidak terlihat mendadak.
    public DayEndState(Game game, SleepReason reason) : base(game)
    {
        _reason = reason;
    }

    // Dipanggil sekali oleh Game.ChangeState(new DayEndState(this, reason)) di Game.RequestSleep.
    // Jam di-Pause dan pemain dihentikan; dunia di belakang hanya latar selama layar tidur.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);   // pemain berhenti
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame: naikkan timer, lalu jalankan fase yang sedang aktif.
    // FadeOut selesai → EndDay() dipanggil TEPAT sekali (penjaga: fase langsung diganti Summary,
    // sehingga cabang yang sama tidak dieksekusi dua kali). EndDay mengembalikan DaySummary yang
    // nanti digambar; ia juga mengganti tanggal, menumbuhkan tanaman, memulihkan energi, dan auto-save.
    // Summary → tunggu ConfirmPressed (Enter/Space/C/X) setelah jeda minimum, lalu FadeIn.
    // FadeIn selesai → ChangeState(new PlayingState) yang menyalakan lagi jam game.
    public override void Update(float deltaSeconds)
    {
        _timer += deltaSeconds;

        if (_phase == Phase.FadeOut && _timer >= FadeSeconds)
        {
            _summary = Game.EndDay(_reason);   // dipanggil TEPAT sekali
            _phase = Phase.Summary;
            _timer = 0;
        }
        else if (_phase == Phase.Summary && _timer >= MinSummarySeconds && Game.Input.ConfirmPressed)
        {
            _phase = Phase.FadeIn;
            _timer = 0;
        }
        else if (_phase == Phase.FadeIn && _timer >= FadeSeconds)
        {
            Game.ChangeState(new PlayingState(Game));
        }
    }

    // Gambar dunia + HUD sebagai latar, lalu tirai gelap yang tebalnya mengikuti fase:
    //   FadeOut: 0 → 1 (makin gelap), FadeIn: 1 → 0 (makin terang), Summary: tetap 1 (hitam).
    // Math.Clamp menjaga nilai tetap 0..1 walau timer sedikit melewati batas.
    // Ringkasan hanya digambar saat fase Summary DAN datanya sudah ada (null check).
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);

        // Seberapa gelap layar: 0 = terang, 1 = hitam
        float darkness = 1f;
        if (_phase == Phase.FadeOut) darkness = _timer / FadeSeconds;
        if (_phase == Phase.FadeIn) darkness = 1f - _timer / FadeSeconds;
        Game.Hud.DrawFade(g, Math.Clamp(darkness, 0f, 1f));

        if (_phase == Phase.Summary && _summary != null)
            Game.Hud.DrawDaySummary(g, _summary);
    }
}
