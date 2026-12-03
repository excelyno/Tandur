// =====================================================================
// SUMMARY — IAssetProvider.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak "sumber gambar". Pemanggil hanya menyebut jenis tile / sprite key;
//   implementator yang memutuskan BAGAIMANA menggambarnya (PNG dari folder Assets atau kotak warna).
//   Abstraksi ini dipakai GameObject, TileMap, Renderer, Animator, HUD, dan semua menu UI.
// Ketergantungan: memakai Graphics, TileMap, ColorMatrix; diimplementasi SpriteAssets & PlaceholderAssets;
//   dipakai Renderer.cs, HeldItem.cs, World/TileMap.cs, Entities/GameObject.cs, UI/* (lihat GameForm.cs).
// Materi PBO: interface sebagai kontrak, polymorphism, dependency injection, default interface member,
//   class library BCL System.Drawing.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 4 Polymorphism; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>
/// Sumber grafis. Kode game hanya bilang "gambar APA" (jenis tile / nama sprite).
/// Kelas yang mengimplementasikan menentukan "BAGAIMANA" (kotak warna sekarang, gambar PNG nanti).
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Interface = kontrak murni: tidak punya kode gambar, hanya daftar method/properti yang wajib ada.
// Dua implementator: SpriteAssets (PNG) dan PlaceholderAssets (kotak warna) — keduanya bisa ditukar tanpa mengubah pemanggil.
public interface IAssetProvider
{
    /// <summary>
    /// Gambar tile (x, y) dari map. Map ikut dikirim supaya penggambar bisa melihat tile tetangga
    /// (misalnya pinggiran rumput di tepi tanah, tepi kolam, pagar yang menyambung).
    /// </summary>
    void DrawTile(Graphics g, TileMap map, int x, int y, RectangleF dest);

    /// <summary>spriteKey berformat "kategori_nama[_detail]", contoh "player_down_2", "crop_parsnip_3".</summary>
    // [MATERI 4 — Polymorphism] Satu panggilan DrawSprite, dua perilaku nyata: cari PNG atau gambar kotak warna.
    void DrawSprite(Graphics g, string spriteKey, RectangleF dest);

    /// <summary>
    /// MVP 5: tingkat kelihatan sprite berikutnya (1 = penuh, 0.4 = tembus pandang).
    /// Renderer mengaturnya sebelum menggambar atap / pohon yang menutupi pemain, lalu mengembalikannya ke 1.
    /// </summary>
    float Opacity { get; set; }

    /// <summary>
    /// Ganti warna sprite berikutnya (cabai hijau = cabai merah dengan kanal merah/hijau ditukar).
    /// null = warna asli. Penggambar tanpa dukungan warna boleh mengabaikannya.
    /// </summary>
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Default interface member: implementasi bawaan memakai `get => null`, jadi PlaceholderAssets tidak perlu menulisnya.
    System.Drawing.Imaging.ColorMatrix? Recolor { get => null; set { } }
}
