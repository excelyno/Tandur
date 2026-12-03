// =====================================================================
// SUMMARY — GameDate.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: satu tanggal di kalender game (tahun, musim, hari 1..28). Dipakai HUD, surat, musim
//   tanam, dan ringkasan malam. Objeknya TIDAK diubah setelah dibuat; NextDay() membuat objek tanggal BARU.
// Ketergantungan: memakai enum Season (Systems/Season.cs); dipakai oleh TimeManager, DaySummary, Game (Date),
//   dan lewat IGameServices.Date dibaca item/objek dunia (mis. Seed yang cek musim tanam).
// Materi PBO: immutability (property get-only), enum, override ToString(), operator modulo (%),
//   static readonly array.
// =====================================================================

namespace FarmGame.Systems;

/// <summary>
/// Tanggal di dalam game: tahun, musim, hari (1..28).
/// Tidak bisa diubah. NextDay() membuat objek tanggal BARU.
/// </summary>
public class GameDate
{
    public const int DaysPerSeason = 28;
    private static readonly string[] DayNames = { "Sen", "Sel", "Rab", "Kam", "Jum", "Sab", "Min" };
    // static readonly: array nama hari DIBAGI semua objek tanggal (hanya ada satu salinan) dan tidak boleh
    // diganti setelah dibuat. static = milik kelas, bukan milik satu objek.

    // Get-only (tanpa set) = immutable: setelah constructor selesai, tidak ada yang bisa mengubah tanggal.
    // Keuntungan: satu tanggal aman dibagikan ke bagian mana pun tanpa takut diubah diam-diam.
    public int Year { get; }
    public Season Season { get; }
    public int Day { get; }

    public GameDate(int year, Season season, int day)
    {
        Year = year;
        Season = season;
        Day = day;
    }

    // % (modulo) = sisa pembagian: memetakan hari 1..28 ke indeks array 0..6 berulang (hari 8 -> indeks 0 lagi).
    // -1 karena hari 1 harus jatuh ke indeks 0 (indeks array selalu mulai dari 0).
    public string DayName => DayNames[(Day - 1) % 7];

    public string SeasonName
    {
        get
        {
            if (Season == Season.Spring) return "Semi";
            if (Season == Season.Summer) return "Panas";
            if (Season == Season.Fall) return "Gugur";
            return "Dingin";
        }
    }

    /// <summary>Tanggal besok. 28 Semi -> 1 Panas, 28 Dingin -> tahun berikutnya.</summary>
    // Perhatikan pola immutable: method ini TIDAK mengubah tanggal sendiri, tapi MENGEMBALIKAN objek baru.
    // Yang memanggil harus menampung hasilnya (lihat TimeManager.StartNextDay: Date = Date.NextDay()).
    // Season + 1 bisa dilakukan karena enum di belakang layar adalah angka berurutan (konsep: Systems/Season.cs).
    public GameDate NextDay()
    {
        if (Day < DaysPerSeason)
            return new GameDate(Year, Season, Day + 1);

        if (Season == Season.Winter)
            return new GameDate(Year + 1, Season.Spring, 1);

        return new GameDate(Year, Season + 1, 1);
    }

    /// <summary>Contoh: "Jum, 5 Semi".</summary>
    // override = menimpa method ToString() yang diwarisi dari System.Object (leluhur semua class) supaya
    // tanggal tampil enak dibaca, mis. saat dipakai spanduk hari baru (Game.Hud.ShowBanner(Date.ToString(), ...)).
    public override string ToString() => $"{DayName}, {Day} {SeasonName}";
}
