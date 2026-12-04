// =====================================================================
// SUMMARY — IUpdatable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak "punya logika per-frame". Dipanggil sekali tiap frame oleh game
//   loop, sehingga semua yang bergerak/menghitung waktu memakai pola yang sama.
// Ketergantungan: diimplementasikan oleh GameObject (Entities/GameObject.cs — semua objek dunia),
//   GameLocation (World/GameLocation.cs), TimeManager (Systems/TimeManager.cs).
// Materi PBO: interface & kontrak — lihat Interfaces/ActionContext.cs; game loop & delta time.
// =====================================================================
namespace FarmGame.Interfaces;

// deltaSeconds = lama frame terakhir dalam detik (float). Semua gerakan dikali nilai ini supaya
// kecepatannya SAMA di komputer cepat maupun lambat (frame-rate independent), alih-alih
// "satu langkah per frame".
/// <summary>Kontrak: sesuatu yang berubah seiring waktu, dipanggil sekali setiap frame.</summary>
public interface IUpdatable
{
    // deltaSeconds = berapa detik (float) yang berlalu sejak frame sebelumnya. Dengan mengalikan
    // kecepatan benda dengan angka ini, gerakan tetap benar meski FPS naik-turun (frame-rate
    // independent) — bukan "1 langkah per frame" yang akan melompat-lompat saat komputer cepat.
    void Update(float deltaSeconds);
}
