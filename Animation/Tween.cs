namespace FarmGame.Animation;

/// <summary>
/// ABSTRAKSI: "sesuatu yang berubah selama beberapa detik" (lompat, membal, goyang).
/// Tween hanya tahu waktunya sendiri. Apa efeknya ke gambar ditentukan kelas turunan lewat ApplyTo().
/// Animator memanggil ApplyTo() tanpa tahu jenis tween-nya (POLIMORFISME).
/// </summary>
public abstract class Tween
{
    /// <summary>Lama animasi (detik).</summary>
    public float DurationSeconds { get; }

    /// <summary>Sudah berjalan berapa detik. Hanya Tween sendiri yang memajukannya (ENKAPSULASI).</summary>
    public float ElapsedSeconds { get; private set; }

    public bool IsDone => ElapsedSeconds >= DurationSeconds;

    /// <summary>0 = baru mulai, 1 = selesai.</summary>
    protected float Progress => DurationSeconds <= 0 ? 1f : ElapsedSeconds / DurationSeconds;

    /// <summary>Kuat efek: penuh di awal lalu habis di akhir (supaya berhenti halus).</summary>
    protected float FadeOut => 1f - Progress;

    protected Tween(float durationSeconds)
    {
        DurationSeconds = durationSeconds;
    }

    public void Update(float deltaSeconds) => ElapsedSeconds = Math.Min(DurationSeconds, ElapsedSeconds + deltaSeconds);

    /// <summary>Tambahkan efek tween ini ke pose gambar. WAJIB diisi turunan.</summary>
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
