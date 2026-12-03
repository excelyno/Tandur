// =====================================================================
// SUMMARY — ReelFightTests.cs
// Jenis: satu file berisi 3 class test xUnit — ReelFightTests, FishBehaviorTests, TweenTests
//   (C# .NET 10, proyek xUnit terpisah: Tests/FarmGame.Tests.csproj, net10.0-windows, WinForms-enabled)
// Peran dalam proyek: menguji Model logika murni tanpa UI. (1) ReelFightTests → mesin tarik-ulur
//   ikan Fishing/ReelFight.cs: menahan terus = senar putus, tak pernah menggulung = ikan lepas,
//   menekan berirama = ikan tertangkap, Tension/Distance selalu dalam rentang. (2) FishBehaviorTests
//   → Fishing/FishBehavior.cs: empat gaya ikan menarik di rentang 0..1, nama tak dikenal melempar
//   GameDataException, hanya JumperFish yang melompat. (3) TweenTests → Animation/Animator.cs +
//   Animation/Tween.cs: pose kembali netral, squash tidak menegaskan skala 0, hop naik di tengah.
// Ketergantungan: memakai xUnit + FarmGame.Fishing (ReelFight, FishBehavior, CalmFish, JumperFish) +
//   FarmGame.Animation (Animator, PopTween, WiggleTween, HopTween, SquashTween) + FarmGame.Data
//   (GameDataException). Tidak ada baris using: Xunit, FarmGame.Fishing, FarmGame.Animation
//   di-import global lewat <Using Include="..."/> di Tests/FarmGame.Tests.csproj.
// Materi PBO: pola Arrange-Act-Assert, [Fact] vs [Theory]/[InlineData], method Assert.*, helper
//   privat, pengujian black-box lewat property publik (private set), pemanggilan lewat tipe induk
//   abstract, class library (xUnit + BCL).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Tests;

// [MATERI 2 — Class, Object, Atribute, Method, Namespace] Satu namespace FarmGame.Tests berisi tiga class test: class = wadah field + method test + helper.
public class ReelFightTests
{
    // Delta time palsu: satu langkah = 1/60 detik, supaya Update bisa diputar tanpa Form/Timer game asli.
    private const float Frame = 1f / 60f;

    // Helper Act: menjalankan Update berulang selama N detik (berhenti lebih awal bila IsOver) — dipakai ulang semua test di class ini.
    private static void Run(ReelFight fight, float seconds, bool holding)
    {
        for (float t = 0; t < seconds && !fight.IsOver; t += Frame)
            fight.Update(Frame, holding);
    }

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] [Fact] = attribute dari class library xUnit (global using Xunit di Tests/FarmGame.Tests.csproj) yang menandai method tanpa parameter sebagai satu test.
    // Pola Arrange-Act-Assert: Arrange = new ReelFight(...), Act = Run(...), Assert = cek hasil.
    [Fact]
    public void HoldingForeverSnapsTheLine()
    {
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        Run(fight, 10f, holding: true);

        // [MATERI 5 — Enkapsulasi (Encapsulation)] Hasil hanya dibaca lewat property publik ReelFight (private set, lihat Fishing/ReelFight.cs) — tes tidak bisa menyentuh state internal, itu bukti enkapsulasinya.
        // Assert.True/False = lulus bila kondisi benar/salah.
        Assert.True(fight.IsSnapped);
        Assert.False(fight.IsCaught);
    }

    // Kebalikannya: tanpa pernah menggulung, Distance tidak pernah turun → ikan lepas (IsEscaped).
    [Fact]
    public void NeverReelingLetsTheFishEscape()
    {
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        Run(fight, 10f, holding: false);
        Assert.True(fight.IsEscaped);
    }

    // Test "cara bermain benar": tahan-lepas berirama mengikuti tegangan (lihat komentar di dalam).
    [Fact]
    public void PulsingTheReelCatchesAnEasyFish()
    {
        // Tahan saat tegangan rendah, lepas saat mendekati merah: cara bermain yang benar
        var fight = new ReelFight(new CalmFish(), difficulty: 1);
        for (int frame = 0; frame < 60 * 60 && !fight.IsOver; frame++)
            fight.Update(Frame, holdingReel: fight.Tension < 0.8f);

        Assert.True(fight.IsCaught);
    }

    // Assert.InRange = lulus bila batas bawah ≤ nilai ≤ batas atas; dicek tiap frame selama 600 frame (10 detik) simulasi.
    [Fact]
    public void TensionAndDistanceStayInRange()
    {
        var fight = new ReelFight(new JumperFish(), difficulty: 5);
        for (int frame = 0; frame < 600 && !fight.IsOver; frame++)
        {
            fight.Update(Frame, holdingReel: frame % 90 < 45);
            Assert.InRange(fight.Tension, 0f, 1.3f);
            Assert.InRange(fight.Distance, 0f, 1f);
        }
    }
}

// Menguji Fishing/FishBehavior.cs: abstract class gaya ikan + empat turunan (calm/dart/jumper/diver).
public class FishBehaviorTests
{
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] [Theory] + [InlineData] = test berparameter dari xUnit: method yang sama dijalankan sekali per baris data (calm/dart/jumper/diver).
    [Theory]
    [InlineData("calm")]
    [InlineData("dart")]
    [InlineData("jumper")]
    [InlineData("diver")]
    public void EveryBehaviorPullsBetweenZeroAndOne(string name)
    {
        // [MATERI 7 — Abstract Class, Interface, dan Class Library] Variabel bertipe induk abstract FishBehavior; PullAt(t) menjalankan override tiap turunan (dynamic dispatch) — satu loop memeriksa empat gaya ikan sekaligus.
        FishBehavior behavior = FishBehavior.FromName(name);
        for (float t = 0; t < 20f; t += 0.05f)
            Assert.InRange(behavior.PullAt(t), 0f, 1f);
    }

    // Assert.Throws = lulus hanya bila blok benar-benar melempar GameDataException (custom exception, lihat Data/GameDataException.cs) untuk nama gaya yang tidak dikenal.
    [Fact]
    public void UnknownBehaviorIsADataError()
    {
        Assert.Throws<FarmGame.Data.GameDataException>(() => FishBehavior.FromName("flying"));
    }

    // Pola polymorphism: virtual IsJumpingAt di-override JumperFish saja; CalmFish tidak pernah melompat.
    [Fact]
    public void OnlyJumpersJump()
    {
        bool jumped = false;
        for (float t = 0; t < 10f; t += 0.05f)
        {
            jumped |= new JumperFish().IsJumpingAt(t);
            Assert.False(new CalmFish().IsJumpingAt(t));
        }
        Assert.True(jumped);
    }
}

// Menguji Animation/Animator.cs + Animation/Tween.cs: Tween abstract + turunan Pop/Wiggle/Hop/Squash.
public class TweenTests
{
    [Fact]
    public void AnimatorReturnsToNormalPoseWhenDone()
    {
        // Arrange: Play mengantre tween (turunan abstract Tween, lihat Animation/Tween.cs); Update memajukan waktu animasi dengan delta time palsu.
        var animator = new Animator();
        animator.Play(new PopTween());
        animator.Play(new WiggleTween());
        animator.Play(new HopTween());

        animator.Update(0.1f);
        Assert.True(animator.IsPlaying);

        for (int i = 0; i < 60; i++)
            animator.Update(1f / 60f);
        animator.Update(0f);

        // [MATERI 5 — Enkapsulasi (Encapsulation)] Pose & IsPlaying hanya dibaca (property publik, lihat Animation/Animator.cs): setelah semua tween selesai pose wajib kembali netral — ScaleX 1, OffsetY 0, Angle 0.
        Assert.False(animator.IsPlaying);
        Assert.Equal(1f, animator.Pose.ScaleX);
        Assert.Equal(0f, animator.Pose.OffsetY);
        Assert.Equal(0f, animator.Pose.AngleDegrees);
    }

    // Squash ekstrim tidak boleh menegaskan skala jadi 0 (menghindari pembagian nol di renderer GDI+).
    [Fact]
    public void ScaleNeverReachesZeroEvenWithHugeSquash()
    {
        var animator = new Animator();
        animator.Play(new SquashTween(amount: 2f));
        for (int i = 0; i < 20; i++)
        {
            animator.Update(1f / 60f);
            Assert.True(animator.Pose.ScaleY > 0f);
            Assert.True(animator.Pose.ScaleX > 0f);
        }
    }

    // Sin pada tengah progress = puncak lompatan; pada layar, Y negatif berarti ke atas.
    [Fact]
    public void HopGoesUpInTheMiddle()
    {
        var animator = new Animator();
        animator.Play(new HopTween(heightPixels: 4f, durationSeconds: 0.3f));
        animator.Update(0.15f);
        Assert.True(animator.Pose.OffsetY < -3.9f);   // negatif = naik
    }
}
