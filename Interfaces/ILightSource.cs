// =====================================================================
// SUMMARY — ILightSource.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda yang memancarkan cahaya saat malam. Sistem pencahayaan
//   tidak mengenal lampu jalan atau perapian satu per satu — ia mengumpulkan SEMUA objek
//   bertipe ILightSource (teori interface lengkap: lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai Light, Vector2; DIIMPLEMENTASIKAN oleh Building, Fireplace,
//   LampPost (World/Objects/), ParticleSystem (Rendering/Particles.cs); DIPANGGIL oleh
//   Core/Game.cs (`obj is ILightSource source`) saat menggambar pencahayaan malam.
// Materi PBO: interface & kontrak, polymorphism via interface, IEnumerable (abstraksi koleksi).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak (MVP 4): benda yang memancarkan cahaya saat gelap. Lighting mengumpulkan semuanya.</summary>
public interface ILightSource
{
    // Mengembalikan daftar cahaya milik benda ini (bisa lebih dari satu). IEnumerable = "bisa
    // diforeach" tanpa peduli jenis koleksi aslinya. Dipanggil sistem pencahayaan (Core/Game.cs).
    IEnumerable<Light> GetLights();
}
