// =====================================================================
// SUMMARY — MapMarker.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mencatat "hiasan" yang ditemukan MapLoader/Forest di peta
//   (hurufnya apa + di tile mana); nanti GameLocation mengubahnya menjadi objek
//   dunia sungguhan (pohon, batu, ...) lewat CreateScenery.
// Ketergantungan: memakai TileType; dibuat oleh MapLoader & Forest.GenerateMap;
//   dikonsumsi TileMap.Markers dan GameLocation (constructor + CreateScenery).
// Materi PBO: static method (utilitas kelas), class data sederhana get-only.
// =====================================================================
namespace FarmGame.World;

/// <summary>Satu hiasan di file map: hurufnya apa dan di tile mana.</summary>
// Kenapa hiasan dicatat TERPISAH dari Tile? Karena satu huruf hiasan BUKAN jenis
// tile: pohon 'T' BERDIRI DI ATAS tile rumput. Jadi parser menanam tile dasarnya
// dulu (GroundUnder: rumput/tanah/air), lalu huruf + posisinya dicatat di sini
// untuk dijadikan objek dunia (GameLocation.CreateScenery).
public class MapMarker
{
    public char Symbol { get; }
    public Point Tile { get; }

    public MapMarker(char symbol, Point tile)
    {
        Symbol = symbol;
        Tile = tile;
    }

    /// <summary>Huruf yang berarti hiasan (bukan jenis tile). MVP 3: w = ranting, p = kerikil. MVP 5: Y = cemara.</summary>
    // static = milik CLASS, bukan objek (panggil: MapMarker.IsMarker(c)) — logikanya
    // sama untuk semua marker, tidak butuh data instans. Cek keanggotaan string:
    // apakah huruf c termasuk daftar huruf hiasan.
    public static bool IsMarker(char c) => "TYbRg*Lwp".Contains(c);

    /// <summary>Jenis tile di bawah hiasan: teratai di air, ranting & kerikil di tanah, sisanya rumput.</summary>
    // Menentukan tile dasar DI BAWAH hiasan: teratai di atas air, ranting & kerikil
    // di atas tanah, sisanya di atas rumput. Static karena murni pemetaan huruf -> enum.
    public static TileType GroundUnder(char symbol)
    {
        if (symbol == 'L') return TileType.Water;
        if (symbol == 'w' || symbol == 'p') return TileType.Dirt;
        return TileType.Grass;
    }
}
