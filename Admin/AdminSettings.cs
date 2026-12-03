// =====================================================================
// SUMMARY — AdminSettings.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: state saklar mode demo untuk presentasi (clock pause, fast growth, instant bite).
//   Tidak disimpan ke save.json: setiap game dibuka, semua saklar mati lagi.
// Ketergantungan: memakai Environment.GetCommandLineArgs + Debugger.IsAttached (BCL); dipakai lewat
//   Game.Admin oleh Admin/AdminCommand.cs (Toggle...), UI/AdminPanel.cs (status lewat IsOn), Core/Game.cs.
// Materi PBO: enkapsulasi (private set + Toggle... sebagai satu-satunya jalan ubah), get-only
//   computed property, class/object/property (state), MVC (state untuk mode demo).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Admin;

/// <summary>
/// Saklar mode demo (untuk presentasi). Hanya bisa diubah lewat Toggle..., tidak bisa di-set sembarangan (ENKAPSULASI).
/// Tidak disimpan ke file: setiap game dibuka, semua saklar mati lagi.
/// </summary>
public class AdminSettings
{
    /// <summary>Panel admin boleh dibuka? Hanya kalau game dijalankan dengan "--admin" atau dari debugger (Visual Studio).</summary>
    public bool IsAllowed { get; } =
        Environment.GetCommandLineArgs().Contains("--admin") || Debugger.IsAttached;

    /// <summary>Tanaman yang sudah disiram tumbuh 1 hari setiap 1 jam game.</summary>
    public bool FastGrowth { get; private set; }

    /// <summary>Ikan langsung menggigit tanpa menunggu.</summary>
    public bool InstantBite { get; private set; }

    /// <summary>Jam berhenti (tidak ada pingsan jam 2 pagi saat presentasi).</summary>
    public bool ClockPaused { get; private set; }

    public void ToggleFastGrowth() => FastGrowth = !FastGrowth;
    public void ToggleInstantBite() => InstantBite = !InstantBite;
    public void ToggleClockPaused() => ClockPaused = !ClockPaused;
}
