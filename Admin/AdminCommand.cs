// =====================================================================
// SUMMARY — AdminCommand.cs
// Jenis: abstract class + turunan konkret (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: perintah mode demo (panel admin). Teks tombol (Label) dipetakan ke aksi
//   (Execute) lewat override polimorfik, bukan switch-case; tombol baru = satu kelas turunan.
// Ketergantungan: memakai Game (Core/Game.cs: Time, Date, Player, Items, Crops, Locations),
//   AdminSettings (Admin/AdminSettings.cs lewat game.Admin), HoeDirt/CropData; dipakai oleh
//   UI/AdminPanel.cs yang menyimpan List<AdminCommand> dan memanggil Label/IsOn/Execute
//   (sisi View ada di sana — rujuk, jangan diulang di sini).
// Materi PBO: abstract class & abstract/virtual member, inheritance, polymorphism (override,
//   dynamic dispatch), komposisi object-graph Game, enkapsulasi (protected helper), MVC (command = aksi).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library;
//   11 Model, View, Controller
// =====================================================================
namespace FarmGame.Admin;

/// <summary>
/// ABSTRAKSI: satu tombol di panel admin. Panel tidak tahu apa isi tombolnya;
/// ia cukup memanggil Execute() (POLIMORFISME). Tombol baru = satu kelas turunan baru.
/// </summary>
public abstract class AdminCommand
{
    /// <summary>Tulisan di tombol.</summary>
    public abstract string Label { get; }

    /// <summary>Saklar menyala? null = tombol biasa (bukan saklar).</summary>
    public virtual bool? IsOn(Game game) => null;

    /// <summary>Jalankan perintah. Kembalikan pesan singkat untuk toast.</summary>
    public abstract string Execute(Game game);

    /// <summary>Semua petak tanah di semua lokasi (tanaman ada di sini).</summary>
    protected static IEnumerable<HoeDirt> AllSoil(Game game) =>
        game.Locations.SelectMany(location => location.Objects.OfType<HoeDirt>());
}

// ---------- Waktu ----------

public class SkipHourCommand : AdminCommand
{
    public override string Label => "+1 Jam";

    public override string Execute(Game game)
    {
        game.Time.AddMinutes(60);
        return $"Jam sekarang {game.Time.ClockText}";
    }
}

/// <summary>Tidur sekarang lewat jalur yang SAMA dengan kasur: jual kiriman, tanaman tumbuh, simpan otomatis.</summary>
public class NextDayCommand : AdminCommand
{
    public override string Label => "Hari Berikutnya";

    public override string Execute(Game game)
    {
        game.RequestSleep();
        return "Tidur... hari berganti.";
    }
}

public class PauseClockCommand : AdminCommand
{
    public override string Label => "Jam Berhenti";
    public override bool? IsOn(Game game) => game.Admin.ClockPaused;

    public override string Execute(Game game)
    {
        game.Admin.ToggleClockPaused();
        return game.Admin.ClockPaused ? "Jam berhenti." : "Jam berjalan lagi.";
    }
}

/// <summary>Lompat ke tanggal 1 musim berikutnya. Tanaman di luar musim mati saat ganti hari (sama seperti main biasa).</summary>
public class NextSeasonCommand : AdminCommand
{
    public override string Label => "Musim Berikutnya";

    public override string Execute(Game game)
    {
        GameDate today = game.Date;
        bool newYear = today.Season == Season.Winter;
        Season next = newYear ? Season.Spring : today.Season + 1;
        game.Time.Restore(new GameDate(today.Year + (newYear ? 1 : 0), next, 1), game.Time.TimeOfDay);
        return $"Sekarang {game.Date.SeasonName}. Tanaman di luar musim akan mati besok pagi.";
    }
}

// ---------- Kebun ----------

public class WaterAllCommand : AdminCommand
{
    public override string Label => "Siram Semua";

    public override string Execute(Game game)
    {
        int watered = AllSoil(game).Count(soil => soil.Water());
        return $"{watered} petak disiram.";
    }
}

/// <summary>Siram lalu tumbuh 1 hari. Tetap pakai air: pelajarannya sama, tanaman butuh disiram.</summary>
public class GrowOneDayCommand : AdminCommand
{
    public override string Label => "Tumbuh +1 Hari";

    public override string Execute(Game game)
    {
        int grown = 0;
        foreach (HoeDirt soil in AllSoil(game))
        {
            soil.Water();
            if (soil.GrowNow(game.Date.Season))
                grown++;
        }
        return $"{grown} tanaman tumbuh.";
    }
}

public class RipenAllCommand : AdminCommand
{
    public override string Label => "Siap Panen Semua";

    public override string Execute(Game game)
    {
        int ripened = 0;
        foreach (HoeDirt soil in AllSoil(game))
        {
            soil.Water();
            bool grew = false;
            while (soil.GrowNow(game.Date.Season))
                grew = true;
            if (grew)
                ripened++;
        }
        return $"{ripened} tanaman siap panen.";
    }
}

public class FastGrowthCommand : AdminCommand
{
    public override string Label => "Tumbuh Cepat (1 jam = 1 hari)";
    public override bool? IsOn(Game game) => game.Admin.FastGrowth;

    public override string Execute(Game game)
    {
        game.Admin.ToggleFastGrowth();
        return game.Admin.FastGrowth ? "Tumbuh cepat: tanaman yang disiram tumbuh tiap jam." : "Tumbuh normal.";
    }
}

public class SpawnPestCommand : AdminCommand
{
    public override string Label => "Datangkan Hama";

    public override string Execute(Game game)
    {
        List<HoeDirt> candidates = AllSoil(game).ToList();
        foreach (HoeDirt soil in candidates.OrderBy(_ => Random.Shared.Next()))
        {
            if (soil.TryStartPest())
                return "Hama datang!";
        }
        return "Tidak ada tanaman yang bisa didatangi hama (tanam & tumbuhkan dulu).";
    }
}

// ---------- Barang ----------

public class AddGoldCommand : AdminCommand
{
    public override string Label => "+500 Uang";

    public override string Execute(Game game)
    {
        game.Player.Wallet.Earn(500);
        return "+500g";
    }
}

public class AddSeedsCommand : AdminCommand
{
    public override string Label => "+5 Semua Bibit";

    public override string Execute(Game game)
    {
        foreach (CropData crop in game.Crops.All)
            game.Player.Inventory.TryAdd(game.Items.Create(crop.SeedId), 5);
        return "+5 semua bibit";
    }
}

public class InstantBiteCommand : AdminCommand
{
    public override string Label => "Ikan Langsung Gigit";
    public override bool? IsOn(Game game) => game.Admin.InstantBite;

    public override string Execute(Game game)
    {
        game.Admin.ToggleInstantBite();
        return game.Admin.InstantBite ? "Ikan langsung menggigit." : "Ikan menggigit normal.";
    }
}
