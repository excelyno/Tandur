// =====================================================================
// SUMMARY — SleepReason.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: alasan hari berakhir; nilainya menentukan berapa banyak energi pemain saat bangun.
// Ketergantungan: dipakai oleh Game (RequestSleep/EndDay di Core/Game.cs), DaySummary, dan DayEndState
//   (Core/States/DayEndState.cs).
// Materi PBO: enum.
// =====================================================================

namespace FarmGame.Systems;

/// <summary>Kenapa hari berakhir. Menentukan energi saat bangun.</summary>
// Normal = pemain tidur sendiri lewat kasur (energi penuh saat bangun); PassedOut = pingsan karena jam sudah
// 02:00 (bangun dengan sebagian energi — lihat GameConfig.PassedOutEnergyRatio dan Game.EndDay).
// Dengan enum, cabang keputusannya terbaca jelas: if (reason == SleepReason.PassedOut) ... (konsep enum: Systems/Season.cs).
public enum SleepReason
{
    Normal,     // tidur lewat pintu rumah
    PassedOut   // pingsan karena sudah jam 02:00
}
