using System.Media;
using System.Text.RegularExpressions;

namespace FarmGame.Rendering;

/// <summary>
/// Pemutar efek suara (MVP 6): file WAV kecil di Assets/SFX
/// (dibuat Tools/procedural_audio.py, lihat DOKUMENTASI_AUDIO.md).
///
/// Setiap suara punya beberapa varian berakhiran angka: "hoe", "hoe_2", "hoe_3".
/// Semua varian itu dikelompokkan, lalu satu dipilih acak setiap kali diputar
/// supaya pengulangan tidak terdengar seperti robot.
/// File dimuat sekali saat game mulai; nama yang tidak ada = diabaikan (tidak crash).
/// </summary>
public class SoundPlayer
{
    /// <summary>Akhiran varian: "hoe_2" -> "hoe".</summary>
    private static readonly Regex VariantSuffix = new(@"_(\d+)$", RegexOptions.Compiled);

    private readonly Dictionary<string, System.Media.SoundPlayer> _sounds = new();
    private readonly Dictionary<string, List<string>> _variants = new();
    private readonly Dictionary<string, string> _lastVariant = new();
    private readonly Random _rng = new();
    private long _lastPlayed;          // cegah 2 suara sama berturut-turut dalam 0,03 detik (klik dobel)
    private string _lastRequested = "";

    public SoundPlayer()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Assets", "SFX");
        if (!Directory.Exists(folder))
            return;

        foreach (string file in Directory.GetFiles(folder, "*.wav"))
        {
            string key = Path.GetFileNameWithoutExtension(file) ?? file;
            _sounds[key] = new System.Media.SoundPlayer(file);

            // "hoe" dan "hoe_2"/"hoe_3" masuk ke grup yang sama.
            string baseName = VariantSuffix.Replace(key, "");
            if (baseName.Length == 0)
                baseName = key;

            if (!_variants.TryGetValue(baseName, out List<string>? list))
            {
                list = new List<string>();
                _variants[baseName] = list;
            }
            list.Add(key);
        }

        foreach (List<string> list in _variants.Values)
            list.Sort(StringComparer.Ordinal);
    }

    public bool HasAny => _sounds.Count > 0;

    /// <summary>Putar suara by name ("hoe", "coin", ...). Aman dipanggil dari mana saja.</summary>
    public void Play(string name)
    {
        if (_sounds.Count == 0)
            return;

        long now = Environment.TickCount64;
        if (now - _lastPlayed < 30 && name == _lastRequested)
            return;
        _lastRequested = name;
        _lastPlayed = now;

        if (!_variants.TryGetValue(name, out List<string>? options) || options.Count == 0)
        {
            if (_sounds.TryGetValue(name, out System.Media.SoundPlayer? single))
                PlayPlayer(single);
            return;
        }

        string key = PickVariant(name, options);
        if (_sounds.TryGetValue(key, out System.Media.SoundPlayer? player))
            PlayPlayer(player);
    }

    /// <summary>Nama lama dipertahankan supaya pemanggil PlaySound() tidak berubah.</summary>
    public void PlayVaried(string name) => Play(name);

    /// <summary>Pilih varian acak, tapi jangan yang barusan diputar.</summary>
    private string PickVariant(string name, List<string> options)
    {
        string? last = _lastVariant.TryGetValue(name, out string? previous) ? previous : null;

        int index = _rng.Next(options.Count);
        if (options.Count > 1 && options[index] == last)
            index = (index + 1 + _rng.Next(options.Count - 1)) % options.Count;

        string key = options[index];
        _lastVariant[name] = key;
        return key;
    }

    private static void PlayPlayer(System.Media.SoundPlayer player)
    {
        try
        {
            player.Play();   // async internal SoundPlayer: tidak memblok game loop
        }
        catch
        {
            // suara gagal diputar (perangkat sibuk): abaikan, game tetap jalan
        }
    }
}
