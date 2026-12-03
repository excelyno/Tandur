// =====================================================================
// SUMMARY — Direction.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: daftar arah hadap karakter. Dipakai Character/Player/Npc untuk memilih
//   nama sprite ("player_down_2"), menghitung tile depan (Player.FacingTile), dan arah gerak.
// Ketergantungan: dipakai oleh Character, Player, Npc, ActionPoses (semuanya di Entities/).
// Materi PBO: enum (tipe data pilihan bernama).
// =====================================================================
namespace FarmGame.Entities;

// --- KONSEP: ENUM ---
// Enum = tipe data yang nilainya HANYA boleh salah satu dari daftar pilihan bernama.
// Secara teknis tiap nama disimpan sebagai angka sesuai urutan penulisan (Up = 0, Down = 1,
// Left = 2, Right = 3), tetapi kode kita membandingkan namanya (mis. Facing == Direction.Up)
// sehingga jauh lebih terbaca dan aman daripada angka mentah 0-3 atau string "down" (bisa salah
// ketik tanpa diketahui compiler). Bandingkan juga dengan 4 bool terpisah ("hadapAtas",
// "hadapKiri", ...): enum menjamin HANYA SATU arah yang aktif, tidak mungkin dua-duanya true.
/// <summary>Arah hadap karakter.</summary>
public enum Direction
{
    Up,
    Down,
    Left,
    Right
}
