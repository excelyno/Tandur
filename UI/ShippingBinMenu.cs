// =====================================================================
// SUMMARY — ShippingBinMenu.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggambar menu kotak kirim — tas pemain di kiri, isi kotak di kanan, info barang
//   terpilih, tooltip, dan bayangan drag & drop. Tata letak slot + HitTest disediakan static supaya
//   ShippingBinState memakai rumus yang sama dengan gambar.
// Ketergantungan: memakai ShippingBin & Inventory/ItemStack (model), IAssetProvider, ItemSlotView,
//   UiPanel, GameConfig; dipakai ShippingBinState (Draw, HitTest, SlotRect/Columns).
// Materi PBO: MVC (View), composition (ShippingBin memiliki Inventory isi kotak), static layout helper,
//   polymorphism lewat Item (IsSellable/GetSellPrice/SpriteKey), GDI+.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Gambar menu kotak kirim (koordinat layar). Kiri = tas, kanan = isi kotak.
/// Hanya MENGGAMBAR dan menyediakan tata letak slot (HitTest) untuk mouse.
/// Pilihan, pemindahan barang, dan drag & drop diurus ShippingBinState.
/// </summary>
// [MATERI 11 — Model, View, Controller] ShippingBinMenu = View; ShippingBinState = Controller yang mengatur pilihan, pindah barang, dan drag & drop.
public class ShippingBinMenu
{
    // Grid 6 kolom, slot 44 px + jarak 4 px. Panel 660x436 ditempatkan di tengah layar.
    public const int SlotSize = 44;
    public const int Gap = 4;
    public const int Pitch = SlotSize + Gap;
    public const int Columns = 6;

    public const int PanelWidth = 660;
    public const int PanelHeight = 436;
    public const int PanelX = (GameConfig.ScreenWidth - PanelWidth) / 2;
    public const int PanelY = 100;   // di bawah jam HUD supaya tidak menutupinya

    // Posisi awal dua grid: tas di kiri, isi kotak di kanan; GridY = baris pertama.
    private const int LeftX = PanelX + 24;
    private const int RightX = PanelX + 356;
    private const int GridY = PanelY + 82;

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] IAssetProvider dipakai lewat interface; View tidak membuat sprite sendiri.
    private readonly IAssetProvider _assets;
    private readonly Font _title = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Font _heading = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _text = new("Segoe UI", 9f);
    private readonly Font _small = new("Segoe UI", 8.5f, FontStyle.Italic);

    public ShippingBinMenu(IAssetProvider assets)
    {
        _assets = assets;
    }

    /// <summary>Kotak satu slot di layar. inBin = true untuk grid kotak, false untuk grid tas.</summary>
    // Posisi kolom/baris dihitung dari index; `inBin` memilih origin kiri atau kanan.
    public static Rectangle SlotRect(bool inBin, int index)
    {
        int column = index % Columns;
        int row = index / Columns;
        return new Rectangle((inBin ? RightX : LeftX) + column * Pitch, GridY + row * Pitch, SlotSize, SlotSize);
    }

    /// <summary>Slot mana yang ada di bawah mouse? null kalau tidak kena slot mana pun.</summary>
    // Tipe balikan tuple nullable `(bool InBin, int Index)?`: null = tidak kena; selain itu memberi tahu
    // grid mana (tas/kotak) dan index slotnya. Dipakai ShippingBinState untuk hover & drag.
    public static (bool InBin, int Index)? HitTest(Point mouse, int bagCapacity, int binCapacity)
    {
        for (int i = 0; i < bagCapacity; i++)
        {
            if (SlotRect(false, i).Contains(mouse))
                return (false, i);
        }
        for (int i = 0; i < binCapacity; i++)
        {
            if (SlotRect(true, i).Contains(mouse))
                return (true, i);
        }
        return null;
    }

    // [MATERI 10 — Windform Pt 2.] GDI+: panel kayu, slot via ItemSlotView, tooltip dengan batas layar.
    // Menggambar kedua grid + info. `focusBin` memilih grid yang sedang aktif untuk `selected`;
    // `hover` adalah hasil HitTest (atau null). Jika `dragStack` tidak null, barang itu menempel di mouse.
    public void Draw(Graphics g, ShippingBin bin, Inventory bag, bool focusBin, int selected,
                     (bool InBin, int Index)? hover, ItemStack? dragStack, Point mouse)
    {
        var panel = new Rectangle(PanelX, PanelY, PanelWidth, PanelHeight);
        UiPanel.Draw(g, panel);

        using SolidBrush ink = new(UiPanel.Ink);
        using SolidBrush faded = new(Color.FromArgb(145, 105, 75));
        using SolidBrush gold = new(Color.FromArgb(150, 100, 15));

        // Judul + penjelasan singkat aturan jual otomatis.
        g.DrawString("Kotak Kirim", _title, ink, PanelX + 24, PanelY + 14);
        g.DrawString("Barang di dalam kotak dijual otomatis saat kamu tidur.", _small, faded,
                     PanelX + 24, PanelY + 42);

        DrawHeaders(g, bin, ink, faded);

        // Grid TAS: hanya tersorot kalau fokus ada di tas (!focusBin).
        for (int i = 0; i < bag.Capacity; i++)
        {
            bool isSelected = !focusBin && i == selected;
            bool isHovered = hover.HasValue && !hover.Value.InBin && hover.Value.Index == i;
            ItemSlotView.Draw(g, _assets, SlotRect(false, i), bag.GetSlot(i), isSelected, isHovered);
        }

        // Grid ISI KOTAK: `bin.Contents` juga sebuah Inventory (kapasitas 36).
        for (int i = 0; i < bin.Contents.Capacity; i++)
        {
            bool isSelected = focusBin && i == selected;
            bool isHovered = hover.HasValue && hover.Value.InBin && hover.Value.Index == i;
            ItemSlotView.Draw(g, _assets, SlotRect(true, i), bin.Contents.GetSlot(i), isSelected, isHovered);
        }

        DrawInfo(g, bin, bag, focusBin, selected, ink, faded, gold);
        DrawHelp(g, faded);

        // Barang di tangan (drag): gambar ghost di posisi mouse.
        if (dragStack != null)
            ItemSlotView.DrawGhost(g, _assets, dragStack, mouse, SlotSize);

        // Tooltip hanya saat TIDAK menyeret, dan mouse di atas slot berisi.
        if (dragStack == null && hover.HasValue)
        {
            ItemStack? hovered = hover.Value.InBin ? bin.Contents.GetSlot(hover.Value.Index)
                                                   : bag.GetSlot(hover.Value.Index);
            if (hovered != null)
                DrawTooltip(g, hovered, mouse);
        }
    }

    // Judul kedua kolom + jumlah slot terpakai (rata kanan di kolom kotak)
    private void DrawHeaders(Graphics g, ShippingBin bin, Brush ink, Brush faded)
    {
        g.DrawString("Tas", _heading, ink, LeftX, GridY - 24);
        g.DrawString("klik = ambil & geser", _small, faded, LeftX + 36, GridY - 22);

        g.DrawString("Isi Kotak", _heading, ink, RightX, GridY - 24);
        string count = $"{bin.Contents.UsedSlots}/{bin.Contents.Capacity} slot";
        SizeF size = g.MeasureString(count, _small);
        // Kanan kolom = RightX + 284; teks digeser selebar teks agar rata kanan.
        g.DrawString(count, _small, faded, RightX + 284 - size.Width, GridY - 22);
    }

    // Info barang yang sedang dipilih + perkiraan pendapatan seluruh isi kotak.
    // Harga dihitung Item (model), bukan View: View hanya menampilkan hasilnya.
    private void DrawInfo(Graphics g, ShippingBin bin, Inventory bag, bool focusBin, int selected,
                          Brush ink, Brush faded, Brush gold)
    {
        int x = LeftX;
        // tepat di bawah 2 baris grid
        int y = GridY + 2 * Pitch + 10;

        // Ambil slot dari grid yang sedang fokus (tas atau kotak).
        ItemStack? chosen = focusBin ? bin.Contents.GetSlot(selected) : bag.GetSlot(selected);
        g.DrawString("Barang dipilih", _heading, ink, x, y);
        y += 20;

        if (chosen == null)
        {
            g.DrawString("(slot kosong)", _text, faded, x, y);
            y += 20;
        }
        else
        {
            g.DrawString(chosen.Item.Name, _heading, ink, x, y);
            y += 18;
            // Ternary: hanya item yang IsSellable punya harga jual.
            string price = chosen.Item.IsSellable ? $"{chosen.Item.GetSellPrice()} g / buah" : "tidak bisa dijual";
            g.DrawString(price, _text, faded, x, y);
            y += 22;
        }

        g.DrawString($"Isi kotak: {bin.Contents.UsedSlots}/{bin.Contents.Capacity} slot", _text, faded, x, y);
        y += 18;
        g.DrawString($"Perkiraan pendapatan: {bin.Contents.TotalSellValue} g", _heading, gold, x, y);
    }

    // Baris petunjuk di dasar panel, dipusatkan dengan MeasureString.
    private void DrawHelp(Graphics g, Brush faded)
    {
        const string help = "Drag & drop dengan mouse  ·  klik kanan = pindah semua  ·  Q/E ganti panel  ·  X/Esc tutup";
        SizeF size = g.MeasureString(help, _small);
        g.DrawString(help, _small, faded, PanelX + (PanelWidth - size.Width) / 2, PanelY + PanelHeight - 26);
    }

    /// <summary>Keterangan barang di bawah kursor: nama, harga, dan petunjuk pindah.</summary>
    // Kotak tooltip mengikuti mouse, tetapi di-Clamp agar tidak keluar layar (4 px dari tepi).
    private void DrawTooltip(Graphics g, ItemStack stack, Point mouse)
    {
        string name = stack.Item.Name;
        string price = stack.Item.IsSellable ? $"{stack.Item.GetSellPrice()} g / buah" : "tidak bisa dijual";
        string hint = "klik kanan: pindah semua";

        SizeF nameSize = g.MeasureString(name, _heading);
        SizeF priceSize = g.MeasureString(price, _text);
        SizeF hintSize = g.MeasureString(hint, _small);
        // Lebar = teks terlebar + padding; tinggi = total tinggi ketiga baris + padding.
        int width = (int)Math.Max(nameSize.Width, Math.Max(priceSize.Width, hintSize.Width)) + 20;
        int height = (int)(nameSize.Height + priceSize.Height + hintSize.Height) + 18;

        int x = Math.Clamp(mouse.X + 16, 4, GameConfig.ScreenWidth - width - 4);
        int y = Math.Clamp(mouse.Y + 16, 4, GameConfig.ScreenHeight - height - 4);

        using SolidBrush back = new(Color.FromArgb(235, 42, 30, 22));
        using Pen border = new(Color.FromArgb(200, 214, 152, 92), 1.5f);
        g.FillRectangle(back, x, y, width, height);
        g.DrawRectangle(border, x, y, width, height);

        g.DrawString(name, _heading, Brushes.White, x + 10, y + 6);
        g.DrawString(price, _text, Brushes.Gainsboro, x + 10, y + 6 + nameSize.Height);
        g.DrawString(hint, _small, Brushes.DarkGray, x + 10, y + 8 + nameSize.Height + priceSize.Height);
    }
}
