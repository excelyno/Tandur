namespace FarmGame.Fishing;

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
    public const float SnapAfterSeconds = 0.6f;     // berapa lama boleh di atas 100% sebelum putus
    public const float EscapeAfterSeconds = 2.5f;   // berapa lama boleh kendur sebelum ikan lepas
    public const float SlackLimit = 0.1f;           // di bawah ini = kendur

    private const float ReelSpeed = 0.22f;          // jarak per detik saat menggulung
    private const float SlackRecovery = 0.9f;       // tegangan turun per detik saat mengulur

    private readonly FishBehavior _behavior;
    private readonly float _fishStrength;           // ikan susah = tarikannya lebih kuat
    private float _tooTightSeconds;
    private float _tooSlackSeconds;

    /// <summary>1 = ikan jauh, 0 = sudah di tangan.</summary>
    public float Distance { get; private set; } = 1f;

    /// <summary>0..1.3. Di atas 1 = zona merah.</summary>
    public float Tension { get; private set; } = 0.35f;

    /// <summary>Tarikan ikan sekarang 0..1 (untuk animasi ikan meronta).</summary>
    public float FishPull { get; private set; }

    public float ElapsedSeconds { get; private set; }
    public bool IsReeling { get; private set; }
    public bool IsSnapped { get; private set; }
    public bool IsEscaped { get; private set; }
    public bool IsCaught => Distance <= 0f;
    public bool IsOver => IsCaught || IsSnapped || IsEscaped;
    public bool IsFishJumping => _behavior.IsJumpingAt(ElapsedSeconds);
    public string StyleName => _behavior.DisplayName;

    /// <summary>Bahaya putus: dipakai untuk getar &amp; warna merah.</summary>
    public bool IsDanger => Tension > 0.85f;

    public ReelFight(FishBehavior behavior, int difficulty)
    {
        _behavior = behavior;
        _fishStrength = 0.35f + 0.13f * difficulty;   // difficulty 1 = 0,48 (ramah anak) ... 5 = 1,0
    }

    public void Update(float deltaSeconds, bool holdingReel)
    {
        if (IsOver)
            return;

        ElapsedSeconds += deltaSeconds;
        IsReeling = holdingReel;
        FishPull = _behavior.PullAt(ElapsedSeconds);
        float pull = FishPull * _fishStrength;

        if (holdingReel)
        {
            Tension += (0.35f + pull * 0.9f) * deltaSeconds;
            Distance -= ReelSpeed * (1f - pull * 0.6f) * deltaSeconds;
        }
        else
        {
            Tension -= SlackRecovery * deltaSeconds;
            Distance += pull * 0.12f * deltaSeconds;
        }

        Tension = Math.Clamp(Tension, 0f, 1.3f);
        Distance = Math.Clamp(Distance, 0f, 1f);

        _tooTightSeconds = Tension > 1f ? _tooTightSeconds + deltaSeconds : 0f;
        _tooSlackSeconds = Tension < SlackLimit ? _tooSlackSeconds + deltaSeconds : 0f;

        if (_tooTightSeconds >= SnapAfterSeconds)
            IsSnapped = true;
        else if (_tooSlackSeconds >= EscapeAfterSeconds)
            IsEscaped = true;
    }
}
