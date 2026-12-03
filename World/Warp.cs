// =====================================================================
// SUMMARY — Warp.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: data titik pindah antar lokasi — pemain menginjak Tile,
//   lalu dipindah ke TargetTile di lokasi bernama TargetLocation.
// Ketergantungan: tidak memakai class proyek lain (hanya tipe bawaan Point);
//   dibuat oleh GameLocation.AddWarp, dibaca Game.TryWarp() (Core/Game.cs) dan
//   dipakai WarpState (Core/States/WarpState.cs) untuk mengeksekusi pindahnya.
// Materi PBO: komposisi data sederhana (objek "pemegang data"), encapsulation
//   (properti get-only/imutabel), loose coupling (lokasi tujuan lewat NAMA).
// =====================================================================
namespace FarmGame.World;

/// <summary>
/// Titik pindah lokasi. Kalau pemain menginjak Tile, ia dipindah ke TargetTile di lokasi TargetLocation.
/// Lokasi tujuan disimpan sebagai NAMA (bukan objek), supaya Farm tidak perlu kenal Town dan sebaliknya.
/// </summary>
// ---------------------------------------------------------------------------
// KONSEP UTAMA — perpindahan antar lokasi (file ini penjelasan penuhnya)
// (1) APA: Warp = "pintu" antar lokasi. Setiap GameLocation menyimpan Warp-nya
//     per tile di Dictionary _warps (lihat World/GameLocation.cs). Saat pemain
//     berdiri di tile yang ber-warp, Game.TryWarp() mengambil warp itu dan
//     mengganti state ke WarpState — dunia lama dilepas, dunia baru dimuat.
// (2) CARA KERJA: class ini murni DATA (mirip "record"): tiga nilai yang diisi
//     sekali di constructor dan tidak pernah berubah (get-only = imutabel).
//     Logika perpindahannya ada di Core/States/WarpState.cs, bukan di sini.
// (3) MENGAPA lokasi tujuan disimpan sebagai NAMA (string), bukan objek lokasi?
//     - Loose coupling (kopling longgar): Farm tidak perlu tahu class Town;
//       cukup menulis "Town". Kalau saling memegang objek, Farm dan Town
//       saling butuh saat dibuat = circular dependency.
//     - Game menyimpan semua lokasi dalam Dictionary<nama, lokasi>
//       (Core/Game.cs), jadi nama langsung bisa dicari di sana.
//     - Salah ketik nama baru ketahuan saat jalan (bukan saat compile); karena
//       itu tiap lokasi punya `const string LocationName` yang dipakai lokasi
//       lain (mis. Town memanggil AddWarp(..., Farm.LocationName, ...)).
// (4) PENERAPAN: AddWarp(ToFarmTile, Farm.LocationName, Farm.FromTownTile) di
//     Town.cs — koordinat pintu berpasangan (keluar/masuk) disimpan sebagai
//     static readonly Point milik CLASS lokasi, dirujuk lintas lokasi.
// (5) KALAU TANPA WARP: tiap lokasi harus tahu cara pindah sendiri; dengan Warp
//     sebagai data seragam, perpindahan bisa dicek/digambar/di-save seragam.
// ---------------------------------------------------------------------------
public class Warp
{
    // Properti get-only (imutabel): dibaca siapa saja, diisi hanya lewat constructor.
    // Point = struct int x,y bawaan System.Drawing — pas untuk indeks tile.
    // Tile            = tile pemicu (tempat berdiri pemain)
    // TargetLocation  = NAMA lokasi tujuan, dicari di Game
    // TargetTile      = tile tempat pemain mendarat di tujuan
    public Point Tile { get; }
    public string TargetLocation { get; }
    public Point TargetTile { get; }

    // Constructor: satu-satunya cara mengisi data — setelah dibuat, tidak bisa diubah.
    public Warp(Point tile, string targetLocation, Point targetTile)
    {
        Tile = tile;
        TargetLocation = targetLocation;
        TargetTile = targetTile;
    }
}
