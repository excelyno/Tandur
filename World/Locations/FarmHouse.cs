// =====================================================================
// SUMMARY — FarmHouse.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: lokasi interior rumah pemain — kasur untuk tidur, perapian,
//   meja, jendela, karpet, dan keset keluar (warp kembali ke Farm).
// Ketergantungan: mewarisi GameLocation; memakai Bed/Fireplace/Furniture
//   (World/Objects/); warp-nya merujuk Farm.FrontOfDoorTile; dibuat oleh Core/Game.cs.
// Materi PBO: inheritance lokasi (contoh paling ramping), override anggota
//   abstract, komposisi furnitur.
// =====================================================================
namespace FarmGame.World.Locations;

/// <summary>
/// Dalam rumah pemain (MVP 3): kasur untuk tidur, perapian, meja, karpet.
/// Masuk lewat pintu rumah di kebun (X), keluar lewat keset di dinding bawah.
/// Setiap pagi pemain bangun di samping kasur.
/// </summary>
// Contoh inheritance lokasi yang paling ramping (pola induk lihat World/GameLocation.cs,
// contoh lengkap lihat World/Locations/Farm.cs): FarmHouse hanya
//   (1) memuat farmhouse.txt lewat base(),
//   (2) menaruh furnitur dengan Add(),
//   (3) memasang satu warp keluar,
//   (4) mengisi IsOutdoors => false (interior — logika cuaca tidak berlaku di sini).
public class FarmHouse : GameLocation
{
    public const string LocationName = "FarmHouse";

    // Koordinat tile penting (static readonly = konstanta milik class); dipakai
    // Core/Game.cs saat pemain tidur, bangun, dan masuk rumah.
    public static readonly Point BedTile = new(10, 2);         // kasur 1x2 tile
    public static readonly Point WakeUpTile = new(9, 3);       // samping kasur
    public static readonly Point EntranceTile = new(5, 7);     // berdiri di sini saat masuk dari kebun
    public static readonly Point ExitTile = new(5, 8);         // keset: injak = keluar

    // base(...) membaca farmhouse.txt (12x9 tile: X=dinding, O=lantai).
    public FarmHouse() : base(LocationName, "farmhouse.txt")
    {
        Add(new Bed(BedTile));
        Add(new Fireplace(new Point(5, 1)));
        Add(new Furniture(new Point(2, 1), "window", new Size(1, 1), isSolid: false));
        Add(new Furniture(new Point(8, 1), "window", new Size(1, 1), isSolid: false));
        Add(new Furniture(new Point(3, 4), "table", new Size(2, 1), extraHeight: 8));
        Add(new Furniture(new Point(1, 2), "plant", new Size(1, 1), extraHeight: 8));
        Add(new Furniture(new Point(6, 4), "rug", new Size(3, 2), isSolid: false, isFlat: true));
        Add(new Furniture(ExitTile, "doormat", new Size(1, 1), isSolid: false, isFlat: true));

        // Keluar rumah: menginjak keset (5,8) -> pindah ke depan pintu di kebun.
        // Tujuan ditulis sebagai NAMA lokasi (teori warp: World/Warp.cs).
        AddWarp(ExitTile, Farm.LocationName, Farm.FrontOfDoorTile);
    }

    // Anggota abstract induk WAJIB diisi: rumah = dalam ruangan.
    public override bool IsOutdoors => false;
}
