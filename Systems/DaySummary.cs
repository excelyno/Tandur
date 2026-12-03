// =====================================================================
// SUMMARY — DaySummary.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: wadah data (data holder) untuk layar "Ringkasan Malam": tanggal lama & baru, alasan
//   tidur, daftar barang yang terjual dari kotak kirim, uang setelah penjualan, dan rasio energi saat bangun.
// Ketergantungan: memakai GameDate, SleepReason, ShipmentLine (semuanya di Systems/); dibuat oleh
//   Game.EndDay() (Core/Game.cs) dan digambar oleh DayEndState (Core/States/DayEndState.cs).
// Materi PBO: encapsulation (property get-only / data tidak berubah lagi setelah dibuat), komposisi data,
//   constructor yang menghitung nilai, perulangan foreach.
// =====================================================================

namespace FarmGame.Systems;

/// <summary>Ringkasan akhir hari yang tampil di layar gelap setelah tidur.</summary>
public class DaySummary
{
    public GameDate EndedDate { get; }
    public GameDate NewDate { get; }
    public SleepReason Reason { get; }
    public List<ShipmentLine> SoldItems { get; }
    // TotalEarned TIDAK lewat parameter: dihitung sendiri di constructor (lihat foreach di bawah).
    public int TotalEarned { get; }
    public int GoldAfter { get; }
    public float EnergyRatio { get; }   // 1 = 100%

    public DaySummary(GameDate endedDate, GameDate newDate, SleepReason reason,
                      List<ShipmentLine> soldItems, int goldAfter, float energyRatio)
    {
        EndedDate = endedDate;
        NewDate = newDate;
        Reason = reason;
        SoldItems = soldItems;
        GoldAfter = goldAfter;
        EnergyRatio = energyRatio;

        // foreach: kunjungi tiap baris penjualan; += menambahkan ke penghitung. Dihitung di constructor
        // berarti begitu objek jadi, TotalEarned sudah benar dan tidak akan berubah lagi (konsisten dengan
        // property get-only lainnya).
        foreach (ShipmentLine line in soldItems)
            TotalEarned += line.Total;
    }
}
