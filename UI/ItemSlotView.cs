// =====================================================================
// SUMMARY — ItemSlotView.cs
// Jenis: static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: satu-satunya tempat menggambar SATU slot barang (latar, bingkai, ikon, jumlah,
//   bar daya tahan/air). Dipakai BackpackMenu dan ShippingBinMenu supaya tampilan slot konsisten;
//   juga menyediakan DrawGhost untuk barang yang sedang di-drag.
// Ketergantungan: memakai IAssetProvider, ItemStack/Item (model), GDI+; dipakai BackpackMenu &
//   ShippingBinMenu (dan tidak menyimpan state apa pun).
// Materi PBO: static utility class, abstraction lewat parameter IAssetProvider (View tidak tahu
//   apakah sprite asli atau placeholder), polymorphism lewat properti Item.SpriteKey/MeterRatio,
//   reuse (DrawGhost memanggil Draw), GDI+.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   7 Abstract Class, Interface, dan Class Library; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Menggambar SATU slot barang (latar, bingkai, ikon, jumlah, bar kecil).
/// Dipakai menu kotak kirim supaya tampilan slot sama di semua tempat.
/// Hanya menggambar; tidak tahu aturan game apa pun.
/// </summary>
// Utility statis: tidak menyimpan state, sehingga aman dipakai bersama oleh menu mana pun.
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] ItemSlotView = static class berisi method gambar; dipanggil `ItemSlotView.Draw(...)`.
public static class ItemSlotView
{
    // Font jumlah barang dibuat sekali (static readonly) agar tidak dialokasikan ulang tiap frame.
    private static readonly Font CountFont = new("Segoe UI", 9f, FontStyle.Bold);

    // Menggambar satu slot. Urutan: latar -> bingkai -> sorotan hover -> ikon -> jumlah -> bar kecil.
    // Parameter `selected`/`hovered` hanya mengubah warna & ketebalan bingkai; aturan klik tidak ada di sini.
    public static void Draw(Graphics g, IAssetProvider assets, Rectangle slot, ItemStack? stack,
                            bool selected = false, bool hovered = false)
    {
        // Warna latar: kuning cerah saat terpilih, krem saat biasa.
        using SolidBrush back = new(selected ? Color.FromArgb(255, 250, 214, 140)
                                             : Color.FromArgb(242, 236, 214, 170));
        g.FillRectangle(back, slot);

        // Bingkai: merah-oranye tebal (3 px) untuk pilihan, cokelat tipis (2 px) untuk biasa.
        using Pen border = new(selected ? Color.OrangeRed : Color.FromArgb(150, 100, 60), selected ? 3 : 2);
        g.DrawRectangle(border, slot);

        // Hover = bingkai biru di dalam slot; tidak menimpa bingkai pilihan.
        if (hovered)
        {
            var inner = new Rectangle(slot.X + 1, slot.Y + 1, slot.Width - 2, slot.Height - 2);
            using Pen hover = new(Color.FromArgb(255, 110, 180, 240), 2);
            g.DrawRectangle(hover, inner);
        }

        // Slot kosong: setelah latar & bingkai, tidak ada lagi yang digambar.
        // (guard clause: menghindari if bertingkat untuk seluruh isi slot)
        if (stack == null)
            return;

        // Ikon 32x32 dari sprite item. `assets` bertipe interface IAssetProvider, jadi kelas ini tidak
        // peduli apakah sprite berasal dari PlaceholderAssets atau SpriteAssets (abstraction/polymorphism).
        var icon = new RectangleF(slot.X + 6, slot.Y + 5, 32, 32);
        assets.DrawSprite(g, stack.Item.SpriteKey, icon);

        // Angka jumlah hanya perlu tampil kalau lebih dari satu.
        if (stack.Quantity > 1)
            DrawCount(g, stack.Quantity.ToString(), slot);

        // Bar kecil di bawah: penyiram = sisa air, alat = daya tahan. Nilainya datang dari Item (polymorphism:
        // tiap jenis item boleh menghitung MeterRatio/MeterColor sendiri).
        float? meter = stack.Item.MeterRatio;
        if (meter != null)
        {
            using SolidBrush back2 = new(Color.FromArgb(60, 40, 30));
            using SolidBrush fill = new(stack.Item.MeterColor);
            g.FillRectangle(back2, slot.X + 6, slot.Bottom - 8, slot.Width - 12, 4);
            g.FillRectangle(fill, slot.X + 6, slot.Bottom - 8, (slot.Width - 12) * meter.Value, 4);
        }
    }

    /// <summary>Barang yang sedang dipegang mouse, di tengah kursor (drag & drop).</summary>
    // Reuse Draw: kotak dibuat di sekitar posisi mouse, lalu digambar dengan aturan slot yang sama.
    // [MATERI 6 — Association, Composition, dan Aggregation] DrawGhost "menggunakan" Draw; ItemStack membawa Item + Quantity.
    public static void DrawGhost(Graphics g, IAssetProvider assets, ItemStack stack, Point mouse, int size = 48)
    {
        Draw(g, assets, new Rectangle(mouse.X - size / 2, mouse.Y - size / 2, size, size), stack);
    }

    // Angka jumlah di pojok kanan bawah: bayangan hitam 1 px + teks putih agar terbaca di ikon apa pun.
    private static void DrawCount(Graphics g, string text, Rectangle slot)
    {
        SizeF size = g.MeasureString(text, CountFont);
        float x = slot.Right - size.Width - 3;
        float y = slot.Bottom - size.Height - 1;
        g.DrawString(text, CountFont, Brushes.Black, x + 1, y + 1);
        g.DrawString(text, CountFont, Brushes.White, x, y);
    }
}
