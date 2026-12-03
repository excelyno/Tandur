// =====================================================================
// SUMMARY — BackpackMenu.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar menu tas (tombol B) — grid slot, judul level tas, info barang terpilih,
//   dan bayangan barang yang sedang diseret. Tata letak slot disediakan sebagai static method agar
//   BackpackState bisa melakukan HitTest dengan rumus yang SAMA.
// Ketergantungan: memakai IAssetProvider (Rendering/IAssetProvider.cs), Inventory/ItemStack/Tool (model),
//   ItemSlotView, UiPanel, GameConfig; dipakai oleh BackpackState.
// Materi PBO: MVC (View), komposisi objek (menu memiliki daftar font + referensi asset provider),
//   static helper untuk layout, polymorphism lewat pola `is Tool tool`.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Gambar menu tas (tombol B): grid slot pemain, nama & info barang terpilih,
/// dan petunjuk tombol. Hanya MENGGAMBAR + HitTest; interaksi diurus BackpackState.
/// </summary>
// [MATERI 11 — Model, View, Controller] BackpackMenu = View; BackpackState = Controller yang membaca klik/HitTest dan mengubah Inventory.
public class BackpackMenu
{
    // Ukuran grid: slot 48 px, jarak 6 px, pitch = 54 px, 6 kolom.
    // const = nilai tetap saat compile; static otomatis untuk anggota const.
    public const int SlotSize = 48;
    public const int Gap = 6;
    public const int Pitch = SlotSize + Gap;
    public const int Columns = 6;

    // Tinggi area judul (judul + petunjuk) di atas grid.
    private const int TitleHeight = 64;

    // IAssetProvider = interface sumber sprite; menu tidak tahu implementasinya (SpriteAssets/PlaceholderAssets).
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Interface memisahkan View dari sumber gambar konkret.
    private readonly IAssetProvider _assets;
    private readonly Font _title = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Font _normal = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _text = new("Segoe UI", 9f);
    private readonly Font _small = new("Segoe UI", 8.5f, FontStyle.Italic);

    public BackpackMenu(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <summary>Ukuran panel mengikuti jumlah slot (1..4 baris).</summary>
    // Rumus baris: (capacity + Columns - 1) / Columns = pembagian BULAT yang membulatkan ke ATAS
    // (12 slot -> 2 baris; 13 slot -> 3 baris). Math.Max(1, ...) menjamin minimal satu baris.
    public static Rectangle PanelRect(int capacity)
    {
        int rows = Math.Max(1, (capacity + Columns - 1) / Columns);
        int width = Columns * Pitch + 24 * 2;
        int height = TitleHeight + rows * Pitch + 76;
        return new Rectangle((GameConfig.ScreenWidth - width) / 2,
                             Math.Max(16, (GameConfig.ScreenHeight - height) / 2 - 20),
                             width, height);
    }

    /// <summary>Kotak slot ke-i di layar.</summary>
    // index -> kolom & baris: % Columns untuk kolom, / Columns untuk baris (pembagian bulat).
    // static karena tidak butuh data instance; BackpackState memanggilnya untuk HitTest.
    public static Rectangle SlotRect(int index, int capacity)
    {
        Rectangle panel = PanelRect(capacity);
        int column = index % Columns;
        int row = index / Columns;
        return new Rectangle(panel.X + 24 + column * Pitch, panel.Y + TitleHeight + row * Pitch, SlotSize, SlotSize);
    }

    /// <summary>Slot di bawah mouse, atau -1.</summary>
    // Pemeriksaan berurutan; -1 = tidak ada slot (pemanggil tidak melakukan apa-apa).
    public static int HitTest(Point mouse, int capacity)
    {
        for (int i = 0; i < capacity; i++)
        {
            if (SlotRect(i, capacity).Contains(mouse))
                return i;
        }
        return -1;
    }

    /// <param name="dragFrom">slot yang sedang diseret (-1 = tidak ada): ikonnya dibuat redup, salinannya ikut mouse.</param>
    // [MATERI 10 — Windform Pt 2.] GDI+: UiPanel, UiPanel.RoundedRect via ItemSlotView, DrawString dengan ellipsis, opacity saat drag.
    // Menggambar seluruh menu. Parameter:
    //   selected = indeks tersorot, hover = indeks di bawah mouse (-1 = tidak ada),
    //   dragFrom = slot yang sedang diseret (-1 = tidak ada), mouse = posisi untuk ghost.
    // Semua keputusan pemilihan/pemindahan barang sudah dilakukan BackpackState sebelum method ini.
    public void Draw(Graphics g, Inventory inventory, int selected, int hover = -1, int dragFrom = -1, Point mouse = default)
    {
        Rectangle panel = PanelRect(inventory.Capacity);
        // Panel kayu standar (UiPanel) -> tampilan seragam dengan menu lain.
        UiPanel.Draw(g, panel);
        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(145, 105, 75));

        // Switch expression: 0/1/lainnya -> nama level tas. Data level berasal dari Inventory (Model).
        string levelName = inventory.BackpackLevel switch
        {
            0 => "Tas Kanvas",
            1 => "Tas Besar",
            _ => "Tas Raksasa",
        };

        // Judul dipotong (ellipsis) supaya tidak menabrak jumlah slot di kanan
        // MeasureString dulu: kalau judul muat, gambar biasa; kalau tidak, gambar dengan StringFormat
        // EllipsisCharacter yang otomatis menambahkan "...".
        string title = $"{levelName}  ({inventory.UsedSlots}/{inventory.Capacity} slot terpakai)";
        float titleWidth = g.MeasureString(title, _title).Width;
        var titleClip = new RectangleF(panel.X + 24, panel.Y + 10, panel.Width - 48, 30);
        using StringFormat trim = new() { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        if (titleWidth <= titleClip.Width)
            g.DrawString(title, _title, ink, panel.X + 24, panel.Y + 12);
        else
            g.DrawString(title, _title, ink, titleClip, trim);

        // Petunjuk di baris kedua, rata kiri dan di-clip ke dalam panel
        g.DrawString("Seret = susun (bisa ke toolbar)  ·  X = makan  ·  Esc = tutup", _small, faded,
                     new RectangleF(panel.X + 24, panel.Y + 40, panel.Width - 48, 16), trim);

        // Slot
        // Setiap slot digambar oleh ItemSlotView (reuse), dengan sorotan pilihan & hover.
        for (int i = 0; i < inventory.Capacity; i++)
        {
            bool isSelected = i == selected;
            bool isHovered = i == hover;
            // Slot sumber drag dibuat 30% transparan -> terlihat "terangkat"; opacity dikembalikan setelahnya.
            if (i == dragFrom)
                _assets.Opacity = 0.3f;
            ItemSlotView.Draw(g, _assets, SlotRect(i, inventory.Capacity), inventory.GetSlot(i), isSelected, isHovered);
            _assets.Opacity = 1f;
        }

        // Info barang terpilih di bawah grid (deskripsi di-clip supaya tidak keluar panel)
        ItemStack? stack = inventory.SelectedStack;
        int infoY = panel.Bottom - 62;
        if (stack != null)
        {
            // Ikon besar di kiri, nama & deskripsi di kanan.
            _assets.DrawSprite(g, stack.Item.SpriteKey, new RectangleF(panel.X + 24, infoY, 40, 40));
            float textLeft = panel.X + 74;
            // Kalau barang adalah Tool, sisakan 150 px di kanan untuk info daya tahan.
            float textWidth = panel.Width - 48 - 50 - (stack.Item is Tool ? 150 : 0);
            g.DrawString(stack.Item.Name, _normal, ink, new RectangleF(textLeft, infoY - 2, textWidth, 18), trim);
            g.DrawString(stack.Item.Description, _text, faded, new RectangleF(textLeft, infoY + 16, textWidth, 30), trim);
            // Pattern matching: hanya Tool yang punya Durability/MaxDurability/IsBroken.
            if (stack.Item is Tool tool)
            {
                string daya = tool.IsBroken ? "HANCUR" : $"Daya tahan: {tool.Durability}/{tool.MaxDurability} pemakaian";
                g.DrawString(daya, _small, faded, new RectangleF(panel.Right - 174, infoY + 4, 150, 16), trim);
            }
        }
        else
        {
            g.DrawString("Slot kosong. Klik barang untuk memilihnya.", _small, faded, panel.X + 24, infoY + 6);
        }

        // Ghost mengikuti mouse; hanya digambar kalau dragFrom menunjuk slot berisi.
        if (inventory.GetSlot(dragFrom) is { } dragged)
            ItemSlotView.DrawGhost(g, _assets, dragged, mouse, SlotSize);
    }
}
