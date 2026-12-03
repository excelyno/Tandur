// =====================================================================
// SUMMARY — Tile.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mewakili SATU petak peta: posisinya (X,Y), jenisnya
//   (TileType), dan aturan mainnya (bisa dilewati? bisa dicangkul?).
// Ketergantungan: memakai TileType; dibuat oleh TileMap (constructor), diisi
//   MapLoader/Forest; jenisnya diubah sistem farming lewat ChangeType.
// Materi PBO: encapsulation (properti get-only + private set + method pengubah),
//   computed property, pattern matching `is ... or ...`.
// =====================================================================
namespace FarmGame.World;

/// <summary>Satu petak di map. Tahu posisinya, jenisnya, dan apakah bisa dilewati.</summary>
// Tile adalah bagian dari grid 2D — konsep grid & koordinat tile dijelaskan penuh
// di World/TileMap.cs; daftar jenis petaknya di World/TileType.cs.
public class Tile
{
    // Encapsulation tiga lapis:
    // - X, Y get-only            : posisi tile TIDAK PERNAH berubah (petak tak pindah).
    // - Type get + private set   : boleh dibaca siapa saja, ditulis HANYA dari dalam
    //   class ini — dan satu-satunya jalan dari luar adalah method ChangeType di bawah,
    //   sehingga perubahan jenis tile selalu lewat satu pintu yang jelas.
    public int X { get; }
    public int Y { get; }
    public TileType Type { get; private set; }   // hanya bisa diubah lewat ChangeType

    // Constructor: tile dilahirkan lengkap dengan jenisnya (hasil parsing file map).
    public Tile(int x, int y, TileType type)
    {
        X = x;
        Y = y;
        Type = type;
    }

    // Computed property (=>): tidak disimpan, dihitung setiap dibaca dari Type.
    // `is A or B or C` = pattern matching or-pattern (C# 9+) — pengganti rantai `||`
    // yang lebih ringkas dan tetap type-safe.
    public bool IsWalkable => Type is TileType.Grass or TileType.Dirt or TileType.Path or TileType.Floor
                                   or TileType.Bridge or TileType.Cobble;

    /// <summary>MVP 1: hanya tanah (Dirt) yang bisa dicangkul.</summary>
    // TileType adalah enum — penjelasan lengkapnya di World/TileType.cs.
    public bool IsTillable => Type == TileType.Dirt;

    /// <summary>Mengubah jenis tile (MVP 1: tanah dicangkul).</summary>
    public void ChangeType(TileType newType) => Type = newType;
}
