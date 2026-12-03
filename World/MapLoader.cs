// =====================================================================
// SUMMARY — MapLoader.cs
// Jenis: static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: membaca file peta teks dari disk (Content/Maps/*.txt), mem-parsing huruf per
//   huruf menjadi TileType[,] + titik spawn + daftar hiasan, lalu menyusunnya menjadi TileMap.
// Ketergantungan: memakai TileType, MapMarker, MapFormatException, TileMap, serta File/Path dari
//   System.IO (tersedia via ImplicitUsings — konsep using: GlobalUsings.cs); dipakai oleh
//   GameLocation.LoadMap; MapFormatException-nya ditangkap di Program.cs.
// Materi PBO: File I/O (File.ReadAllLines), parsing teks, validasi input, melempar custom
//   exception, static class.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
// FORMAT FILE MAP di Content/Maps/ (farm.txt, town.txt, farmhouse.txt):
// - Teks polos; SATU HURUF = SATU TILE; setiap baris teks = satu baris tile di grid.
// - Ukuran map ditentukan otomatis: jumlah baris x panjang baris (farm.txt 50x38, town.txt 52x40,
//   farmhouse.txt 12x9).
// - Baris yang diawali '#' = komentar untuk manusia, diabaikan parser.
// - Huruf TILE : G=rumput D=tanah P=jalan W=air F=pagar B=bangunan .=void H=jembatan/dermaga
//   C=batu alun-alun O=lantai rumah X=dinding rumah S=titik spawn pemain ('S' boleh tidak ada).
// - Huruf HIASAN (menjadi MapMarker, bukan jenis tile): T=pohon Y=cemara b=semak R=batu g=rumput
//   liar *=bunga L=teratai w=ranting p=kerikil. Tile di bawahnya ditentukan MapMarker.GroundUnder.
// - Detail lain (kasur, toko, NPC, koordinat warp) TIDAK di file map — dipasang di kode kelas
//   lokasinya (lihat World/Locations/).
namespace FarmGame.World;

/// <summary>
/// Membaca file map teks (1 huruf = 1 tile) menjadi TileMap.
/// Legenda tile : G=rumput D=tanah P=jalan W=air F=pagar B=bangunan .=void S=spawn pemain
///                O=lantai X=dinding dalam rumah (MVP 3), H=jembatan/dermaga C=batu alun-alun (MVP 5)
/// Legenda hiasan: T=pohon Y=cemara b=semak R=batu g=rumput liar *=bunga L=teratai w=ranting p=kerikil
///   (hiasan dicatat sebagai MapMarker; tile di bawahnya rumput, air untuk teratai, tanah untuk ranting & kerikil)
/// Baris yang diawali '#' adalah komentar. 'S' boleh tidak ada (MVP 2).
/// </summary>
public static class MapLoader
// Static class: tidak bisa di-new, semua anggotanya static. Cocok untuk "alat" tanpa status pribadi
// seperti parser — cukup dipanggil MapLoader.LoadFromFile(...).
{
    // Alur satu-satunya method ini: cek file ada -> baca semua baris -> buang komentar/kosong ->
    // validasi -> isi array TileType[,] -> kembalikan TileMap siap pakai.
    public static TileMap LoadFromFile(string path)
    {
        // VALIDASI #1: file harus ada. Kalau tidak, lempar MapFormatException berisi path-nya.
        // Prinsip "fail fast": lebih baik gagal jelas di awal daripada lanjut dengan data kosong.
        if (!File.Exists(path))
            throw new MapFormatException("File map tidak ditemukan: " + path);

        string fileName = Path.GetFileName(path);

        // Ambil baris yang berisi saja (abaikan baris kosong dan komentar '#')
        // FILE I/O: File.ReadAllLines (System.IO) membaca SELURUH file sekaligus menjadi string[],
        // satu elemen = satu baris tanpa karakter newline. Untuk map kecil (puluhan KB) ini paling
        // sederhana; file raksasa baru butuh StreamReader baca per baris. Bandingkan JsonDataFile.cs
        // (Data/) yang membaca JSON dengan cara yang sama sekali berbeda.
        // TrimEnd() menghapus spasi di ujung baris (editor kadang meninggalkan trailing space).
        List<string> rows = new();
        foreach (string line in File.ReadAllLines(path))
        {
            string row = line.TrimEnd();
            if (row.Length > 0 && row[0] != '#')
                rows.Add(row);
        }

        // VALIDASI #2: setelah komentar dan baris kosong dibuang, minimal harus ada satu baris map.
        if (rows.Count == 0)
            throw new MapFormatException(fileName + ": map kosong.");

        // Lebar map diambil dari baris PERTAMA; semua baris lain wajib sama panjang (dicek di bawah).
        int width = rows[0].Length;
        int height = rows.Count;
        // Array 2D jenis tile mentah — hasil akhir parsing, dikirim ke konstruktor TileMap.
        // Konsep array 2D grid: lihat World/TileMap.cs.
        // Point? = nullable: belum tentu ada huruf 'S' di map (MVP 2 mengizinkan kota tanpa spawn).
        TileType[,] layout = new TileType[width, height];
        Point? spawn = null;
        List<MapMarker> markers = new();

        for (int y = 0; y < height; y++)
        {
            // VALIDASI #3: baris pegel (panjang tidak seragam). Pesan error memuat nama file, nomor
            // baris (y + 1 supaya manusiawi, bukan indeks mulai-0), panjang aktual dan yang seharusnya.
            if (rows[y].Length != width)
                throw new MapFormatException(
                    $"{fileName}: baris map ke-{y + 1} panjangnya {rows[y].Length}, seharusnya {width}.");

            for (int x = 0; x < width; x++)
            {
                char c = rows[y][x];

                // Tiga kemungkinan untuk satu huruf: (a) 'S' = titik spawn pemain,
                // (b) huruf hiasan (T, R, *...), (c) jenis tile biasa (G, D, W, ...).
                if (c == 'S')
                {
                    // VALIDASI #4: 'S' hanya boleh satu — dua spawn membuat posisi awal pemain ambigu.
                    if (spawn != null)
                        throw new MapFormatException(fileName + ": titik spawn 'S' lebih dari satu.");
                    spawn = new Point(x, y);
                    layout[x, y] = TileType.Dirt;   // di bawah titik spawn dianggap tanah
                }
                else if (MapMarker.IsMarker(c))
                {
                    markers.Add(new MapMarker(c, new Point(x, y)));
                    layout[x, y] = MapMarker.GroundUnder(c);
                }
                else
                {
                    layout[x, y] = CharToTile(c, fileName, x, y);
                }
            }
        }

        // MVP 2: 'S' boleh tidak ada (kota tidak butuh). Kalau tidak ada, pakai tengah map.
        // Operator ?? (null-coalescing): "pakai spawn kalau tidak null; kalau null pakai nilai lain".
        Point spawnTile = spawn ?? new Point(width / 2, height / 2);

        return new TileMap(layout, spawnTile, markers);
    }

    // Kamus huruf -> TileType (konsep enum: World/TileType.cs). switch dengan default yang MELEMPAR
    // exception: huruf tak dikenal dianggap salah tulis di file map, bukan diam-diam dianggap rumput.
    private static TileType CharToTile(char c, string fileName, int x, int y)
    {
        switch (c)
        {
            case '.': return TileType.Void;
            case 'G': return TileType.Grass;
            case 'D': return TileType.Dirt;
            case 'P': return TileType.Path;
            case 'W': return TileType.Water;
            case 'F': return TileType.Fence;
            case 'B': return TileType.Building;
            case 'O': return TileType.Floor;
            case 'X': return TileType.Wall;
            case 'H': return TileType.Bridge;
            case 'C': return TileType.Cobble;
            default:
                // VALIDASI #5: huruf asing -> MapFormatException dengan posisi persis (kolom x baris),
                // sehingga penulis map langsung tahu huruf ke-tidak-dikenalnya ada di mana.
                throw new MapFormatException(
                    $"{fileName}: karakter '{c}' tidak dikenal di kolom {x + 1}, baris map ke-{y + 1}.");
        }
    }
}
