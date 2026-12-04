// =====================================================================
// SUMMARY — PlaceholderAssets.cs
// Jenis: class : IAssetProvider (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: implementasi "darurat" IAssetProvider yang menggambar semua tile dan sprite
//   dengan kotak warna, huruf, dan pena — tanpa file gambar. Dipakai SpriteAssets sebagai fallback
//   ketika PNG hilang, dan sebagai jalur gambar saat folder Assets tidak ada.
// Ketergantungan: implements IAssetProvider; memakai TileMap/TileType, GameConfig, Crop, GDI+
//   (SolidBrush, Pen, Font, StringFormat); dipegang SpriteAssets sebagai _fallback dan bisa disuntikkan
//   ke Game/Renderer/UI karena bertipe interface.
// Materi PBO: implements interface, polymorphism, komposisi, enkapsulasi helper private, parsing kategori.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>
/// Grafis sementara: semua digambar kotak warna, tanpa file gambar.
/// Format nama sprite: "kategori_nama[_detail]", contoh "player_down", "crop_parsnip_2", "tool_hoe".
/// Nama yang tidak dikenal digambar magenta supaya gampang ketahuan.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Implementasi kedua dari IAssetProvider: bisa menggantikan SpriteAssets tanpa mengubah pemanggil.
public class PlaceholderAssets : IAssetProvider
{
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Kamus warna privat: pemanggil tidak bisa mengubah palet tile secara bebas.
    private readonly Dictionary<TileType, Color> _tileColors = new()
    {
        { TileType.Void,     Color.Black },
        { TileType.Grass,    Color.FromArgb(106, 168, 79) },
        { TileType.Dirt,     Color.FromArgb(181, 136, 99) },
        { TileType.Path,     Color.FromArgb(214, 196, 150) },
        { TileType.Water,    Color.FromArgb(74, 134, 196) },
        { TileType.Fence,    Color.FromArgb(120, 84, 50) },
        { TileType.Building, Color.FromArgb(150, 60, 60) },
        { TileType.Floor,    Color.FromArgb(176, 128, 82) },
        { TileType.Wall,     Color.FromArgb(90, 62, 48) },
        { TileType.Bridge,   Color.FromArgb(160, 112, 70) },
        { TileType.Cobble,   Color.FromArgb(170, 166, 160) },
    };

    /// <summary>Kotak warna tidak mendukung tembus pandang; nilainya hanya disimpan.</summary>
    // Auto-property: compiler membuat field privat + getter/setter; initializer 1f = nilai awal.
    public float Opacity { get; set; } = 1f;

    private readonly Font _letterFont = new("Segoe UI", 7f, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly StringFormat _center = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

    // [MATERI 10 — Windform Pt 2.] GDI+ primitif: FillRectangle + DrawRectangle memakai SolidBrush dan Pen (bukan sprite).
    public void DrawTile(Graphics g, TileMap map, int x, int y, RectangleF dest)
    {
        TileType type = map.GetTile(x, y)!.Type;
        // Tipe yang tidak ada di palet sengaja magenta supaya bug terlihat jelas.
        Color color = _tileColors.ContainsKey(type) ? _tileColors[type] : Color.Magenta;

        // `using` = Dispose otomatis: kuas/pena GDI+ memakai resource native yang harus dilepas.
        using SolidBrush brush = new(color);
        using Pen outline = new(Color.FromArgb(40, 0, 0, 0), 1f / GameConfig.Scale);
        g.FillRectangle(brush, dest);
        g.DrawRectangle(outline, dest.X, dest.Y, dest.Width, dest.Height);
    }

    // [MATERI 4 — Polymorphism] Method dengan tanda tangan sama seperti SpriteAssets.DrawSprite, tetapi isinya kotak warna.
    public void DrawSprite(Graphics g, string spriteKey, RectangleF dest)
    {
        // spriteKey "kategori_nama_detail" dipecah jadi bagian-bagian; bagian pertama menentukan bentuk.
        string[] parts = spriteKey.Split('_');
        string category = parts[0];

        if (category == "player")
        {
            Fill(g, Color.FromArgb(60, 90, 200), dest);
            DrawFacingMarker(g, parts[1], dest);   // "player_down_2" -> "down"
        }
        else if (category == "npc")
        {
            Fill(g, ColorFromName(parts[1]), dest);
            DrawFacingMarker(g, parts[2], dest);   // "npc_sari_down_0" -> "down"
        }
        else if (category == "counter")
        {
            Fill(g, Color.FromArgb(150, 100, 55), new RectangleF(dest.X, dest.Y + dest.Height / 3, dest.Width, dest.Height * 2 / 3));
        }
        else if (category == "sign")
        {
            Fill(g, Color.FromArgb(170, 125, 75), new RectangleF(dest.X + 1, dest.Y + 2, dest.Width - 2, dest.Height / 2));
            DrawLetter(g, "i", new RectangleF(dest.X, dest.Y + 2, dest.Width, dest.Height / 2));
        }
        else if (category is "bed" or "table" or "plant" or "fireplace" or "stump")
        {
            Fill(g, Color.FromArgb(120, 80, 50), dest);   // MVP 3: perabot & tunggul
        }
        else if (category is "rug" or "doormat" or "window" or "twig" or "pebble")
        {
            Fill(g, Color.FromArgb(90, 160, 140, 110), dest);   // benda tipis: kotak tembus pandang
        }
        else if (category == "resource" || category == "fish")
        {
            DrawIcon(g, ColorFromName(parts[1]), parts[1], dest);
        }
        else if (category == "shop")
        {
            // tile Building sudah terlihat; cukup tanda "$" di atasnya
            DrawLetter(g, "$", new RectangleF(dest.X, dest.Y, dest.Width, dest.Height / 2));
        }
        else if (category == "hoedirt")
        {
            bool wet = parts[1] == "wet";
            Fill(g, wet ? Color.FromArgb(95, 62, 40) : Color.FromArgb(140, 95, 60), dest);
        }
        else if (category == "crop")
        {
            DrawCrop(g, parts, dest);
        }
        else if (category == "bin")
        {
            Fill(g, Color.FromArgb(150, 110, 60), new RectangleF(dest.X, dest.Y + dest.Height * 0.25f, dest.Width, dest.Height * 0.75f));
            DrawLetter(g, "$", dest);
        }
        else if (category == "tree" || category == "bush")
        {
            Fill(g, Color.FromArgb(50, 110, 45), dest);
        }
        else if (category == "rock")
        {
            Fill(g, Color.Gray, dest);
        }
        else if (category == "tuft" || category == "flowers" || category == "lily" || category == "butterfly")
        {
            // hiasan kecil: tidak digambar di mode placeholder
        }
        else if (category == "house")
        {
            // kotak placeholder: rumah sudah terlihat dari tile Building, tidak perlu digambar
        }
        else if (category == "door")
        {
            Fill(g, Color.FromArgb(90, 50, 30), new RectangleF(dest.X + dest.Width * 0.2f, dest.Y, dest.Width * 0.6f, dest.Height));
        }
        else if (category == "marker")
        {
            Fill(g, parts[1] == "new" ? Color.Gold : Color.DeepSkyBlue, dest);   // MVP 4: tanda quest
            DrawLetter(g, parts[1] == "new" ? "!" : "?", dest);
        }
        else if (category == "heart")
        {
            Fill(g, parts[1] == "full" ? Color.FromArgb(220, 60, 80) : Color.FromArgb(120, 90, 80), dest);
        }
        else if (category == "lamppost")
        {
            Fill(g, Color.FromArgb(60, 60, 70), new RectangleF(dest.X + dest.Width * 0.4f, dest.Y, dest.Width * 0.2f, dest.Height));
            Fill(g, Color.FromArgb(255, 210, 120), new RectangleF(dest.X + dest.Width * 0.25f, dest.Y, dest.Width * 0.5f, dest.Height * 0.25f));
        }
        else if (category == "tool")
        {
            DrawIcon(g, Color.FromArgb(150, 150, 160), parts[1], dest);
        }
        else if (category == "seed")
        {
            DrawIcon(g, Color.FromArgb(170, 130, 80), parts[1], dest);
        }
        else if (category == "produce")
        {
            DrawIcon(g, ColorFromName(parts[1]), parts[1], dest);
        }
        else
        {
            Fill(g, Color.Magenta, dest);
        }
    }

    /// <summary>Tanaman: kotak hijau makin besar tiap tahap. Tahap siap panen diberi "buah" bulat.</summary>
    // Helper private = enkapsulasi: detail tahap tanaman tidak mengotori cabang DrawSprite utama.
    private void DrawCrop(Graphics g, string[] parts, RectangleF r)
    {
        if (parts[1] == "dead")
        {
            Fill(g, Color.FromArgb(120, 100, 70), new RectangleF(r.X + r.Width * 0.3f, r.Y + r.Height * 0.4f, r.Width * 0.4f, r.Height * 0.5f));
            return;
        }

        int stage = int.Parse(parts[^1]);
        float size = r.Width * (0.2f + stage * 0.17f);   // 20% .. 88% lebar tile
        Fill(g, Color.FromArgb(60, 150, 50), new RectangleF(r.X + (r.Width - size) / 2, r.Bottom - size - 1, size, size));

        if (stage >= Crop.StageCount - 1)
        {
            using SolidBrush fruit = new(ColorFromName(parts[1]));
            g.FillEllipse(fruit, r.X + r.Width * 0.3f, r.Y + r.Height * 0.15f, r.Width * 0.4f, r.Width * 0.4f);
        }
    }

    /// <summary>Ikon item: kotak warna + huruf pertama nama.</summary>
    private void DrawIcon(Graphics g, Color color, string name, RectangleF r)
    {
        Fill(g, color, r);
        DrawLetter(g, name[..1].ToUpper(), r);
    }

    private void DrawLetter(Graphics g, string text, RectangleF r)
    {
        // Ukuran huruf mengikuti tinggi kotak (dipakai di dunia 16px DAN di toolbar 28px)
        using Font font = new("Segoe UI", Math.Max(4f, r.Height * 0.55f), FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString(text, font, Brushes.White, r, _center);
    }

    /// <summary>Warna tetap dari nama, supaya tiap tanaman punya warna sendiri tanpa ditulis manual.</summary>
    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] Method static murni: hasil hanya bergantung argumen, bisa dipanggil tanpa objek.
    private static Color ColorFromName(string name)
    {
        int h = 17;
        foreach (char c in name)
            h = unchecked(h * 31 + c);
        return Color.FromArgb(120 + Math.Abs(h % 120), 80 + Math.Abs(h / 7 % 140), 60 + Math.Abs(h / 13 % 120));
    }

    private static void Fill(Graphics g, Color color, RectangleF r)
    {
        using SolidBrush brush = new(color);
        g.FillRectangle(brush, r);
    }

    /// <summary>Kotak kecil gelap di sisi arah hadap, supaya arah karakter terlihat walau belum ada art.</summary>
    private void DrawFacingMarker(Graphics g, string direction, RectangleF r)
    {
        const float s = 4f;
        RectangleF marker;

        if (direction == "up") marker = new RectangleF(r.X + (r.Width - s) / 2, r.Y, s, s);
        else if (direction == "down") marker = new RectangleF(r.X + (r.Width - s) / 2, r.Bottom - s, s, s);
        else if (direction == "left") marker = new RectangleF(r.X, r.Y + (r.Height - s) / 2, s, s);
        else if (direction == "right") marker = new RectangleF(r.Right - s, r.Y + (r.Height - s) / 2, s, s);
        else return;

        Fill(g, Color.FromArgb(30, 30, 30), marker);
    }
}
