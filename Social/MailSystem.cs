// =====================================================================
// SUMMARY — MailSystem.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kotak surat (MVP 5). Surat dari mail.json masuk antrean "belum dibaca" setiap pagi
//   sesuai harinya; bendera merah di kotak menandakan ada surat, X = baca yang paling lama.
// Ketergantungan: memakai JsonDataFile + GameDataException (Data/JsonDataFile.cs), Letter (Social/Letter.cs),
//   GameDate; dipakai oleh Core/Game.cs (property Mail), Interfaces/IGameServices.cs,
//   World/Objects/Interactives.cs, Saving/SaveSystem.cs.
// Materi PBO: komposisi (List<Letter>, List/Hanset id), enkapsulasi (field private + IReadOnly...),
//   deserialisasi JSON generic, static method, filter LINQ.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Social;

/// <summary>
/// Kotak surat (MVP 5). Setiap pagi, surat yang sudah waktunya masuk ke antrean "belum dibaca".
/// Kotak surat di kebun menampilkan bendera merah kalau ada surat; X = baca surat paling lama.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] MailSystem "memiliki" List<Letter> + dua kumpulan id: komposisi, bukan pewarisan.
// [MATERI 5 — Enkapsulasi (Encapsulation)] Koleksi disimpan private; luar hanya melihat versi IReadOnly*.
public class MailSystem
{
    // _all = semua surat hasil JSON (urutan asli). _unread = ANTREAN: indeks 0 = surat paling lama.
    // _read = HashSet karena yang perlu hanya cek anggota cepat & tanpa duplikat, bukan urutan.
    private readonly List<Letter> _all;
    private readonly List<string> _unread = new();
    private readonly HashSet<string> _read = new();

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `JsonDataFile.ReadList<Letter>` memakai
    //   class library BCL System.Text.Json; detail aturan baca/File I/O ada di Data/JsonDataFile.cs.
    public MailSystem(string path)
    {
        _all = JsonDataFile.ReadList<Letter>(path);
    }

    // Enkapsulasi: pemanggil boleh membaca status, tapi tidak boleh menambah/menghapus id langsung;
    // perubahan lewat Deliver/TakeNext/Restore. Bendera merah kotak surat memakai HasUnread.
    public bool HasUnread => _unread.Count > 0;
    public IReadOnlyCollection<string> ReadIds => _read;
    public IReadOnlyList<string> UnreadIds => _unread;

    /// <summary>Hari ke berapa sejak mulai (1 = hari pertama). 28 hari per musim, 4 musim per tahun.</summary>
    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static`: dipanggil lewat nama class
    //   (MailSystem.DayNumber(date)) tanpa membuat object; dipakai juga World/Objects/Interactives.cs.
    public static int DayNumber(GameDate date) =>
        // tahun penuh (Year-1)*4 musim + musim berjalan + hari pada musim ini.
        (date.Year - 1) * 4 * GameDate.DaysPerSeason + (int)date.Season * GameDate.DaysPerSeason + date.Day;

    /// <summary>Masukkan surat yang sudah waktunya (dan belum pernah datang).</summary>
    // [MATERI 6 — Association, Composition, dan Aggregation] Surat dari _all masuk ke antrean _unread;
    //   _read dipakai untuk melarang pengiriman ulang.
    public void Deliver(GameDate date)
    {
        int today = DayNumber(date);
        // Syarat kirim: hari surat <= hari ini DAN belum dibaca DAN belum antre.
        // Cek ketiga mencegah satu Id masuk dua kali (HashSet + List dipakai bersama).
        foreach (Letter letter in _all)
        {
            if (letter.Day <= today && !_read.Contains(letter.Id) && !_unread.Contains(letter.Id))
                _unread.Add(letter.Id);
        }
    }

    /// <summary>Ambil surat paling lama yang belum dibaca dan tandai sudah dibaca.</summary>
    // FIFO: indeks 0 = surat paling lama; Id dipindah ke _read agar tidak dikirim ulang.
    public Letter? TakeNext()
    {
        // Antrean kosong = kotak surat tidak punya surat untuk dibaca.
        if (_unread.Count == 0)
            return null;
        string id = _unread[0];
        _unread.RemoveAt(0);
        _read.Add(id);
        return _all.First(letter => letter.Id == id);
    }

    /// <summary>Dipakai saat memuat simpanan.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Saat muat, state lama dibuang dulu agar tidak menumpuk;
    //   id yang tidak ada di _all dibuang (lihat Where) — invariant antrean tetap valid.
    public void Restore(IEnumerable<string> read, IEnumerable<string> unread)
    {
        _read.Clear();
        _unread.Clear();
        _read.UnionWith(read);
        _unread.AddRange(unread.Where(id => _all.Any(letter => letter.Id == id)));
    }
}
