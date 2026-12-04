// =====================================================================
// SUMMARY — Season.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: daftar 4 musim game; panjang satu musim (28 hari) disimpan di GameDate.DaysPerSeason.
// Ketergantungan: dipakai oleh GameDate, TimeManager, database tanaman (musim tanam), Seed, dan file save.
// Materi PBO: enum — tipe yang isinya daftar konstanta bernama.
// =====================================================================

namespace FarmGame.Systems;

/// <summary>Empat musim. Satu musim = 28 hari.</summary>
// enum = "daftar pilihan resmi": variabel bertipe Season hanya BOLEH berisi Spring/Summer/Fall/Winter.
// Lebih aman daripada angka atau string: salah ketik tertangkap compiler, autocomplete membantu, dan kode
// jadi terbaca (if (Season == Season.Winter)) dibanding if (musim == 3).
// Di belakang layar tiap nama disimpan sebagai angka berurutan (Spring=0, Summer=1, Fall=2, Winter=3); itu
// yang membuat `Season + 1` di GameDate.NextDay() bisa menggeser ke musim berikutnya.
public enum Season
{
    Spring,   // Semi
    Summer,   // Panas
    Fall,     // Gugur
    Winter    // Dingin
}
