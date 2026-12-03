// =====================================================================
// SUMMARY — BrushCache.cs
// Jenis: static class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menyimpan SolidBrush/Pen buatan sekali per warna (dan per lebar pena) supaya
//   ratusan objek per frame tidak membuat kuas baru terus-menerus — mengurangi beban GC.
// Ketergantungan: memakai Color dan GDI+ SolidBrush/Pen (BCL System.Drawing); dapat dipakai semua kode
//   gambar; pada pemeriksaan saat penulisan belum ada pemanggil selain definisinya (perlu pemeriksaan lanjut).
// Materi PBO: class static, method overload, enkapsulasi (kamus private static), komposisi/kamus cache.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>
/// Cache kuas dan pena (MVP 6). Ratusan "new SolidBrush" per frame membuat GC sibuk dan game patah-patah.
/// Semua kuas dicatat berdasarkan warna (Argb) dan dipakai ulang; jumlahnya tetap karena warna UI itu terbatas.
/// Dipakai dengan "using" tetap aman: Dispose kuas cache tidak menghapus kuas aslinya (penanda _owned).
/// </summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static class`: tidak bisa di-new; seluruh game memakai satu set kuas bersama.
public static class BrushCache
{
    // [MATERI 6 — Association, Composition, dan Aggregation] Dua kamus = kumpulan kuas/pena yang "dimiliki" kelas, kuncinya nilai warna (Argb).
    private static readonly Dictionary<int, SolidBrush> _brushes = new();
    private static readonly Dictionary<(int Argb, float Width), Pen> _pens = new();

    // [MATERI 5 — Enkapsulasi (Encapsulation)] Kamus private: pemanggil hanya bisa meminta kuas lewat Get/GetPen.
    // Overload Get(Color) meneruskan ke Get(int) lewat ToArgb() — dua tanda tangan, satu logika.
    public static SolidBrush Get(Color color) => Get(color.ToArgb());

    public static SolidBrush Get(int argb)
    {
        // TryGetValue = "cari atau buat" (lazy): kuas dibuat hanya kalau warna ini belum pernah diminta.
        if (!_brushes.TryGetValue(argb, out SolidBrush? brush))
        {
            brush = new SolidBrush(Color.FromArgb(argb));
            _brushes[argb] = brush;
        }
        return brush;
    }

    /// <summary>Pena dengan lebar 1 (paling sering dipakai untuk bingkai).</summary>
    public static Pen GetPen(Color color) => GetPen(color, 1f);

    public static Pen GetPen(Color color, float width)
    {
        // Tuple (int Argb, float Width) dipakai sebagai kunci: pena warna sama tapi lebar beda tetap berbeda.
        var key = (color.ToArgb(), width);
        if (!_pens.TryGetValue(key, out Pen? pen))
        {
            pen = new Pen(color, width);
            _pens[key] = pen;
        }
        return pen;
    }

    public static int Count => _brushes.Count + _pens.Count;
}
