// =====================================================================
// SUMMARY — Relationships.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: pertemanan pemain dengan tiap warga (100 poin = 1 hati, maksimal 10 hati).
//   Menyimpan poin per NPC, batas bicara/hadiah per hari, dan aturan tambah/kurangi poin.
// Ketergantungan: memakai GiftTaste (Social/NpcData.cs); KOMPOSISI di Entities/Player.cs
//   (Player HAS-A Relationships, lihat Player.cs); dipakai Npc, QuestLog, JournalMenu, SaveSystem.
// Materi PBO: enkapsulasi (field private, invariant Math.Clamp), komposisi (Dictionary/HashSet anggota),
//   property IReadOnly*, method static, konstanta.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Social;

/// <summary>
/// Pertemanan pemain dengan setiap warga. 100 poin = 1 hati, maksimal 10 hati.
/// Bicara pertama setiap hari +10 poin. Hadiah maksimal 1x per warga per hari.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: Player HAS-A Relationships
//   (field di Entities/Player.cs), bukan Player IS-A Relationships — lihat Player.cs.
// [MATERI 5 — Enkapsulasi (Encapsulation)] State disimpan private; aturan poin dijaga dari dalam class ini.
public class Relationships
{
    public const int PointsPerHeart = 100;
    // Konstanta public = angka yang dipakai bersama (JournalMenu menggambar MaxHearts,
    // SaveSystem menyimpan poin) tanpa mengulang angka 100/10 di banyak tempat.
    public const int MaxHearts = 10;
    public const int TalkPoints = 10;

    // [MATERI 6 — Association, Composition, dan Aggregation] Dictionary<string,int>: satu entri poin
    //   per Id NPC (kunci = id, nilai = poin). Dua HashSet menyimpan status harian tanpa duplikat.
    private readonly Dictionary<string, int> _points = new();
    private readonly HashSet<string> _talkedToday = new();
    private readonly HashSet<string> _giftedToday = new();

    public int PointsWith(string npcId) => _points.GetValueOrDefault(npcId);

    public int HeartsWith(string npcId) => PointsWith(npcId) / PointsPerHeart;

    public bool HasTalkedToday(string npcId) => _talkedToday.Contains(npcId);

    public bool HasGiftedToday(string npcId) => _giftedToday.Contains(npcId);

    /// <summary>MVP 5: semua poin (untuk file simpanan).</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] IReadOnly*: SaveSystem boleh menyalin data,
    //   tapi tidak bisa mengubah Dictionary asli dari luar class ini.
    public IReadOnlyDictionary<string, int> AllPoints => _points;
    public IReadOnlyCollection<string> TalkedToday => _talkedToday;
    public IReadOnlyCollection<string> GiftedToday => _giftedToday;

    /// <summary>MVP 5: kembalikan keadaan dari file simpanan.</summary>
    // Clear dulu supaya state sesi lama tidak bercampur dengan data simpanan, lalu semua koleksi diisi ulang.
    public void Restore(IReadOnlyDictionary<string, int> points, IEnumerable<string> talked, IEnumerable<string> gifted)
    {
        _points.Clear();
        foreach (var pair in points)
            _points[pair.Key] = pair.Value;
        _talkedToday.Clear();
        _talkedToday.UnionWith(talked);
        _giftedToday.Clear();
        _giftedToday.UnionWith(gifted);
    }

    /// <summary>Tambah (atau kurangi kalau negatif) poin, selalu di antara 0 dan maksimal.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] INVARIANT: Math.Clamp menjaga poin tetap 0..1000
    //   (10 hati). amount negatif = kurangi; semua jalur (bicara/hadiah/quest) lewat method ini.
    public void AddPoints(string npcId, int amount)
    {
        int max = PointsPerHeart * MaxHearts;
        _points[npcId] = Math.Clamp(PointsWith(npcId) + amount, 0, max);
    }

    /// <summary>Catat bicara. Hanya yang pertama setiap hari yang memberi poin.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Aturan "sekali sehari" dijaga di sini: HashSet.Add
    //   mengembalikan false kalau Id sudah ada, jadi AddPoints tidak dipanggil lagi.
    public void RecordTalk(string npcId)
    {
        if (_talkedToday.Add(npcId))
            AddPoints(npcId, TalkPoints);
    }

    /// <summary>Catat hadiah dan beri poin sesuai selera warga.</summary>
    // Memberi hadiah juga dihitung sudah menyapa (lihat _talkedToday.Add), jadi tidak ada bonus
    // bicara +10 di hari yang sama; PointsForGift memetakan selera hadiah ke jumlah poin.
    public int RecordGift(string npcId, GiftTaste taste)
    {
        _giftedToday.Add(npcId);
        _talkedToday.Add(npcId);   // memberi hadiah juga dihitung sudah menyapa
        int points = PointsForGift(taste);
        AddPoints(npcId, points);
        return points;
    }

    public static int PointsForGift(GiftTaste taste)
    {
        if (taste == GiftTaste.Love) return 80;
        if (taste == GiftTaste.Like) return 45;
        if (taste == GiftTaste.Hate) return -40;
        return 20;
    }

    /// <summary>Pagi hari: boleh menyapa dan memberi hadiah lagi.</summary>
    // Hanya batas harian yang direset; poin di _points TIDAK dihapus (dipanggil Core/Game.cs tiap pagi).
    public void OnNewDay()
    {
        _talkedToday.Clear();
        _giftedToday.Clear();
    }
}
