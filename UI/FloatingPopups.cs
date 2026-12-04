// =====================================================================
// SUMMARY — FloatingPopups.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: teks melayang di atas dunia ("+6 Kayu", "+15 energi", "-1g") dengan ikon,
//   efek pop, naik pelan, lalu memudar. Posisi disimpan dalam koordinat dunia agar tetap menempel
//   pada lokasi kejadian, tetapi teks digambar di koordinat layar supaya tidak ikut diperbesar.
// Ketergantungan: memakai Camera, IAssetProvider, GameConfig; dimiliki Game (Game.Popups), di-update
//   Game.UpdateWorldExtras, digambar Renderer.RenderOverlays; diisi lewat Game.ShowPickup/ShowFloatingText.
// Materi PBO: composition (Game memiliki FloatingPopups; popup memiliki ikon/warna), encapsulation
//   (class Popup private, koleksi tidak diekspos), MVC (View), GDI+ transformasi teks.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Teks melayang di atas dunia (MVP 5): "+6 Kayu" dengan ikon barang, "+15 energi", "-1g".
/// Muncul dengan efek "pop", naik pelan, lalu memudar. Posisi disimpan dalam koordinat dunia,
/// tapi digambar di koordinat layar (huruf tetap tajam, tidak ikut diperbesar x3).
/// </summary>
public class FloatingPopups
{
    private const float LifeSeconds = 1.3f;
    private const float RiseSpeed = 14f;   // piksel logis per detik

    // Data satu popup. Kelas private = bentuknya tidak diekspos ke luar; luar cukup memanggil Add.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Hanya FloatingPopups yang boleh membuat/mengubah Popup; pemanggil tidak menyentuh Age/WorldPosition.
    private class Popup
    {
        public string Text = "";
        // null = tanpa ikon (mis. "+15 energi")
        public string? Icon;
        public Color Color;
        // koordinat DUNIA, bukan layar -> ikut bergerak bersama kamera
        public Vector2 WorldPosition;
        // umur dalam detik (0..LifeSeconds)
        public float Age;
    }

    // [MATERI 6 — Association, Composition, dan Aggregation] FloatingPopups memiliki List<Popup>; Game memiliki FloatingPopups.
    private readonly List<Popup> _popups = new();
    private readonly Font _font = new("Segoe UI", 11f, FontStyle.Bold);

    // Menambah popup baru. Kalau ada popup lain yang masih muda (<0,3 dtk) dan posisinya berdekatan
    // (<12 px), popup baru digeser ke atas kelipatan 9 px supaya teks tidak saling menimpa.
    // Vector2.Distance = jarak Euclidean; Count(predikat) = hitung yang cocok (LINQ).
    public void Add(string text, Vector2 worldPosition, Color color, string? icon = null)
    {
        // Popup yang muncul hampir bersamaan di tempat sama ditumpuk ke atas supaya tidak saling menimpa
        int stacked = _popups.Count(p => p.Age < 0.3f && Vector2.Distance(p.WorldPosition, worldPosition) < 12);
        _popups.Add(new Popup { Text = text, Icon = icon, Color = color, WorldPosition = worldPosition - new Vector2(0, stacked * 9) });
    }

    // Dipanggil Game.CreateWorld saat dunia dibuat ulang: popup dunia lama tidak boleh tertinggal.
    public void Clear() => _popups.Clear();

    // Dipanggil Game.UpdateWorldExtras tiap frame: tambah umur, naikkan posisi dunia, buang yang kedaluwarsa.
    public void Update(float deltaSeconds)
    {
        foreach (Popup popup in _popups)
        {
            popup.Age += deltaSeconds;
            popup.WorldPosition.Y -= RiseSpeed * deltaSeconds;
        }
        // RemoveAll dengan predikat: hapus semua popup yang umurnya sudah mencapai batas.
        _popups.RemoveAll(p => p.Age >= LifeSeconds);
    }

    // Menggambar semua popup. Posisi dunia diubah ke layar oleh kamera, lalu teks digambar dengan
    // transformasi sendiri (translate + scale) agar efek "pop" tidak mengubah ukuran font global.
    // [MATERI 10 — Windform Pt 2.] GDI+: Save/Translate/Scale/DrawString/Restore untuk teks beranimasi.
    public void Draw(Graphics g, Camera camera, IAssetProvider assets)
    {
        foreach (Popup popup in _popups)
        {
            // Alpha penuh sampai 0,4 detik terakhir, lalu memudar linier ke 0.
            float alpha = Math.Clamp((LifeSeconds - popup.Age) / 0.4f, 0f, 1f);
            // Pop: 0,6 -> 1,2 pada 0,12 detik pertama (membesar), lalu kembali ke 1 (sedikit "memantul").
            float pop = popup.Age < 0.12f ? 0.6f + popup.Age / 0.12f * 0.6f : Math.Max(1f, 1.2f - (popup.Age - 0.12f) * 2f);

            PointF screen = camera.WorldToScreen(popup.WorldPosition);
            SizeF size = g.MeasureString(popup.Text, _font);
            float iconSize = popup.Icon == null ? 0 : 24;
            // lebar total = ikon + teks, untuk memusatkan
            float total = iconSize + size.Width;

            // Simpan state Graphics, pindahkan origin ke titik popup, lalu skala seluruh gambar.
            GraphicsState state = g.Save();
            g.TranslateTransform(screen.X, screen.Y);
            g.ScaleTransform(pop, pop);
            // mulai dari kiri agar total gambar terpusat di origin
            float x = -total / 2;

            if (popup.Icon != null)
            {
                // Opacity milik IAssetProvider diatur sementara mengikuti alpha, lalu dikembalikan.
                float oldOpacity = assets.Opacity;
                assets.Opacity = alpha;
                assets.DrawSprite(g, popup.Icon, new RectangleF(x, -size.Height / 2 - 2, iconSize, iconSize));
                assets.Opacity = oldOpacity;
                x += iconSize;
            }

            // Bayangan gelap 1 px di belakang teks supaya terbaca di latar apa pun.
            using SolidBrush shadow = new(Color.FromArgb((int)(alpha * 200), 30, 20, 10));
            using SolidBrush text = new(Color.FromArgb((int)(alpha * 255), popup.Color));
            g.DrawString(popup.Text, _font, shadow, x + 1, -size.Height / 2 + 2);
            g.DrawString(popup.Text, _font, text, x, -size.Height / 2);
            g.Restore(state);
        }
    }
}
