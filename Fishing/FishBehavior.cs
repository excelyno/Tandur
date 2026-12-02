namespace FarmGame.Fishing;

/// <summary>
/// ABSTRAKSI: "cara seekor ikan melawan saat ditarik".
/// ReelFight hanya memanggil PullAt() — ia tidak tahu ikan apa yang sedang dilawan (POLIMORFISME).
/// Ikan baru dengan gaya baru = satu kelas turunan baru, tanpa mengubah ReelFight.
/// Dipilih dari fish.json: "behavior": "calm" | "dart" | "jumper" | "diver".
/// </summary>
public abstract class FishBehavior
{
    /// <summary>Nama gaya untuk ditampilkan ke anak, contoh "Tenang".</summary>
    public abstract string DisplayName { get; }

    /// <summary>Seberapa kuat ikan menarik pada detik ke-sekian. 0 = diam, 1 = sekuat tenaga.</summary>
    public abstract float PullAt(float seconds);

    /// <summary>Ikan sedang melompat keluar air? Hanya ikan pelompat yang menimpanya.</summary>
    public virtual bool IsJumpingAt(float seconds) => false;

    /// <summary>Pabrik kecil: teks dari JSON -> objek. Teks salah = error data yang jelas.</summary>
    public static FishBehavior FromName(string name) => name.ToLowerInvariant() switch
    {
        "calm" => new CalmFish(),
        "dart" => new DartFish(),
        "jumper" => new JumperFish(),
        "diver" => new DiverFish(),
        _ => throw new GameDataException($"Gaya ikan '{name}' tidak dikenal (pakai calm, dart, jumper, atau diver).")
    };
}

/// <summary>Tenang: tarikan lemah dan rata. Cocok untuk ikan pertama anak-anak (Ikan Mas, Mujair).</summary>
public class CalmFish : FishBehavior
{
    public override string DisplayName => "Tenang";

    public override float PullAt(float seconds) => 0.3f + 0.1f * MathF.Sin(seconds * 2f);
}

/// <summary>Pelesat: tiba-tiba melesat sebentar, lalu santai lagi (Nila, Gurame).</summary>
public class DartFish : FishBehavior
{
    private const float CycleSeconds = 1.6f;
    private const float DashSeconds = 0.45f;

    public override string DisplayName => "Pelesat";

    public override float PullAt(float seconds) => seconds % CycleSeconds < DashSeconds ? 0.9f : 0.2f;
}

/// <summary>Pelompat: sesekali melompat keluar air dengan hentakan keras (Ikan Gabus).</summary>
public class JumperFish : FishBehavior
{
    private const float CycleSeconds = 3f;
    private const float JumpSeconds = 0.5f;

    public override string DisplayName => "Pelompat";

    public override bool IsJumpingAt(float seconds) => seconds % CycleSeconds > CycleSeconds - JumpSeconds;

    public override float PullAt(float seconds) => IsJumpingAt(seconds) ? 1f : 0.3f;
}

/// <summary>Penyelam: tarikan panjang dan berat ke dasar (Lele, Belut).</summary>
public class DiverFish : FishBehavior
{
    public override string DisplayName => "Penyelam";

    public override float PullAt(float seconds) => 0.25f + 0.55f * MathF.Max(0f, MathF.Sin(seconds * 0.9f));
}
