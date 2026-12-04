// =====================================================================
// SUMMARY — ToastQueue.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: antrean pesan singkat di kiri bawah ("+1 Parsnip", "Gagal menanam") yang hilang
//   sendiri setelah 2,5 detik. Hijau = berhasil, oranye = gagal; maksimal 4 pesan. Game memilikinya
//   dan mengeksposnya lewat Game.Notify/Game.Toasts; state memanggil Update/Draw.
// Ketergantungan: memakai GameConfig; dimiliki Game (Game.Toasts); di-update & digambar hampir semua
//   state (PlayingState, ShopState, ShippingBinState, FishingState, TitleState, ...).
// Materi PBO: composition (queue memiliki List<Toast>), encapsulation (class Toast private, TimeLeft
//   tidak bisa diubah luar), MVC (View), GDI+ (teks + kotak berwarna dengan alpha).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Pesan singkat di kiri bawah yang hilang sendiri setelah 2,5 detik.
/// Hijau = berhasil, oranye = gagal. Maksimal 4 pesan sekaligus.
/// </summary>
public class ToastQueue
{
    private const int MaxToasts = 4;
    private const float LifeSeconds = 2.5f;
    private const float FadeSeconds = 0.5f;

    /// <summary>Satu pesan.</summary>
    // Kelas private: hanya ToastQueue yang boleh tahu bentuk pesan. Ini encapsulation —
    // state.TimeLeft tidak bisa diubah state lain; mereka hanya boleh memanggil Push/Clear.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Detail `Toast` disembunyikan; publik hanya `Push`, `Clear`, `Update`, `Draw`.
    private class Toast
    {
        public string Text = "";
        public bool Success;
        public float TimeLeft;
    }

    // Komposisi: queue MEMILIKI daftar Toast dan font. Keduanya dibuat/diurus di dalam class ini.
    // [MATERI 6 — Association, Composition, dan Aggregation] `List<Toast>` = queue memiliki banyak toast (has-a).
    private readonly List<Toast> _toasts = new();
    private readonly Font _font = new("Segoe UI", 11f, FontStyle.Bold);

    // Menambah pesan baru. Aturan: teks yang sama TIDAK ditumpuk (cukup perpanjang umurnya),
    // dan antrean dibatasi 4 — yang paling lama dibuang agar layar tidak penuh.
    public void Push(string text, bool success)
    {
        // Pesan yang sama tidak ditumpuk, cukup diperpanjang
        foreach (Toast existing in _toasts)
        {
            if (existing.Text == text)
            {
                existing.TimeLeft = LifeSeconds;
                return;
            }
        }

        _toasts.Add(new Toast { Text = text, Success = success, TimeLeft = LifeSeconds });
        if (_toasts.Count > MaxToasts)
            _toasts.RemoveAt(0);   // buang yang paling lama
    }

    // Dipanggil saat dunia dibuat ulang (Game.CreateWorld) supaya pesan dunia lama tidak terbawa.
    public void Clear() => _toasts.Clear();

    // Dipanggil tiap frame oleh state: kurangi umur, lalu hapus semua yang sudah habis.
    // RemoveAll menerima predikat (lambda) — koleksi "menyaring diri" tanpa loop hapus manual.
    public void Update(float deltaSeconds)
    {
        foreach (Toast toast in _toasts)
            toast.TimeLeft -= deltaSeconds;
        _toasts.RemoveAll(toast => toast.TimeLeft <= 0);
    }

    // Menggambar di kiri bawah, ditumpuk ke atas. Yang terbaru berada paling bawah (loop mundur).
    // [MATERI 10 — Windform Pt 2.] GDI+: FillRectangle untuk latar/aksen, DrawString untuk teks, alpha memudar.
    public void Draw(Graphics g)
    {
        const int height = 30, gap = 4, left = 8;
        int y = GameConfig.ScreenHeight - 70;   // di atas toolbar

        // Yang terbaru paling bawah
        for (int i = _toasts.Count - 1; i >= 0; i--)
        {
            Toast toast = _toasts[i];
            // Alpha 255 -> 0 hanya pada 0,5 detik terakhir (TimeLeft/FadeSeconds), selebihnya penuh.
            int alpha = (int)(255 * Math.Clamp(toast.TimeLeft / FadeSeconds, 0f, 1f));   // memudar di akhir
            int width = (int)g.MeasureString(toast.Text, _font).Width + 24;
            y -= height;

            // Latar hitam transparan, garis aksen kiri hijau (berhasil) / oranye (gagal), teks putih.
            using SolidBrush background = new(Color.FromArgb(alpha * 200 / 255, 30, 30, 30));
            using SolidBrush accent = new(toast.Success
                ? Color.FromArgb(alpha, 90, 200, 90)
                : Color.FromArgb(alpha, 240, 150, 50));
            using SolidBrush text = new(Color.FromArgb(alpha, 255, 255, 255));

            g.FillRectangle(background, left, y, width, height);
            g.FillRectangle(accent, left, y, 6, height);
            g.DrawString(toast.Text, _font, text, left + 14, y + 6);

            y -= gap;
        }
    }
}
