// =====================================================================
// SUMMARY — TileType.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: daftar semua jenis petak (tile) yang mungkin ada di peta;
//   hasil parsing MapLoader disimpan di Tile.Type dan menjadi acuan gambar tile
//   di IAssetProvider (Rendering/).
// Ketergantungan: tidak memakai class proyek lain; dipakai oleh Tile, TileMap,
//   MapLoader, MapMarker, Forest (generator prosedural), dan renderer tile.
// Materi PBO: enum — dijelaskan mandiri singkat di bawah.
// =====================================================================
namespace FarmGame.World;

/// <summary>Jenis petak (tile) di map.</summary>
// enum (enumeration) = tipe data yang nilainya TERBATAS pada daftar konstanta bernama.
// (1) APA: kumpulan "pilihan resmi" — TileType.Water, TileType.Grass, dan seterusnya.
// (2) CARA KERJA: di belakang layar tiap nama disimpan sebagai angka int berurutan
//     (Void=0, Grass=1, ...), tapi kode menulis NAMA-nya, bukan angkanya.
// (3) MENGAPA: tanpa enum, jenis tile dibandingkan pakai huruf/angka ajaib
//     (magic number) tersebar di banyak file — salah ketik tidak terdeteksi compiler.
//     Dengan enum, kesalahan nilai tertangkap saat compile.
// (4) PENERAPAN: MapLoader menerjemahkan huruf file map -> TileType; Tile menyimpan
//     satu TileType; Tile.IsWalkable memeriksanya dengan pattern matching.
// (5) KALAU TANPA ENUM: string "rumput" bisa salah ketik tanpa peringatan apa pun.
public enum TileType
{
    Void,       // di luar dunia (hitam), tidak bisa dilewati
    Grass,      // rumput
    Dirt,       // tanah (MVP 1: bisa dicangkul)
    Path,       // jalan setapak
    Water,      // air, tidak bisa dilewati (MVP 3: tempat memancing)
    Fence,      // pagar, tidak bisa dilewati
    Building,   // dinding bangunan, tidak bisa dilewati
    Floor,      // MVP 3: lantai kayu di dalam rumah
    Wall,       // MVP 3: dinding dalam rumah, tidak bisa dilewati
    Bridge,     // MVP 5: jembatan / dermaga kayu di atas air (bisa dilewati, bisa memancing dari sini)
    Cobble      // MVP 5: batu alun-alun
}
