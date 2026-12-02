namespace FarmGame.Fishing;

/// <summary>Data satu jenis ikan, dibaca dari Content/Data/fish.json. Ikan baru = baris JSON baru.</summary>
public class FishData
{
    public string Id { get; set; } = "";            // "carp" (juga Id item, sprite "fish_carp")
    public string Name { get; set; } = "";          // "Ikan Mas"
    public int SellPrice { get; set; }
    public int EnergyRestore { get; set; }
    public int Difficulty { get; set; }             // 1 (gampang) .. 5 (susah)
    public List<Season> Seasons { get; set; } = new();
    public string Behavior { get; set; } = "calm";  // gaya melawan: calm | dart | jumper | diver (lihat FishBehavior)
    public int MinSize { get; set; } = 10;          // ukuran terkecil (cm)
    public int MaxSize { get; set; } = 30;          // ukuran terbesar (cm)
    public string Fact { get; set; } = "";          // satu fakta singkat untuk anak, tampil di kartu tangkapan

    public bool IsAvailableIn(Season season) => Seasons.Contains(season);

    /// <summary>Objek gaya melawan baru untuk satu kali tarik-ulur.</summary>
    public FishBehavior CreateBehavior() => FishBehavior.FromName(Behavior);

    /// <summary>Ukuran acak ikan yang baru tertangkap (cm).</summary>
    public int RollSize(Random rng) => rng.Next(MinSize, MaxSize + 1);
}
