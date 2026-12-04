// =====================================================================
// SUMMARY — MenuList.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: widget daftar pilihan yang dipakai ulang oleh layar judul (TitleState) dan menu
//   jeda (PauseState). State memanggil Update() tiap frame untuk membaca input dan mendapat indeks
//   pilihan; Draw() menggambar kotak pilihan dengan animasi membesar, goyang, dan panah penunjuk.
// Ketergantungan: memakai InputManager (Core/InputManager.cs), UiPanel, GameConfig; dipakai TitleState
//   dan PauseState (keduanya membuat `new MenuList().Add(...)`).
// Materi PBO: composition (List<(Label, Enabled)>), encapsulation (Selected private set, Move private),
//   input polling (bukan event handler), fluent builder sederhana (Add mengembalikan this), GDI+.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace;
//   5 Enkapsulasi (Encapsulation); 9 Winform GUI, OOP, dan Event;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Daftar pilihan menu sederhana (MVP 5) untuk layar judul dan menu jeda.
/// W/S atau panah = pindah, Enter/Spasi/C = pilih. Pilihan yang dimatikan (abu-abu) dilewati.
/// Pilihan terpilih sedikit membesar dan bergoyang pelan.
/// </summary>
// [MATERI 11 — Model, View, Controller] MenuList = View + sedikit state UI (pilihan & animasi); keputusan aksi tetap di TitleState/PauseState.
public class MenuList
{
    // Tuple (string Label, bool Enabled): satu baris menu menyimpan teks + status aktif.
    // Pilihan yang Enabled=false tampil abu-abu dan dilewati saat navigasi.
    // [MATERI 6 — Association, Composition, dan Aggregation] MenuList memiliki daftar item menu (komposisi data sederhana).
    private readonly List<(string Label, bool Enabled)> _items = new();
    private readonly Font _font = new("Segoe UI", 15f, FontStyle.Bold);
    // Dua jam animasi: _clock untuk goyangan terus-menerus, _selectAge untuk animasi sesaat setelah pilihan berubah.
    private float _clock;
    private float _selectAge;

    // Di luar hanya boleh MEMBACA pilihan; hanya method di class ini yang boleh mengubahnya.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set` menjaga Selected tetap indeks valid hasil navigasi.
    public int Selected { get; private set; }

    // Menambah pilihan, lalu mengembalikan `this` supaya bisa dirantai: new MenuList().Add("A").Add("B").
    // Kalau pilihan pertama ternyata disabled, pilih item terakhir yang baru ditambahkan.
    public MenuList Add(string label, bool enabled = true)
    {
        _items.Add((label, enabled));
        if (!_items[Selected].Enabled)
            Selected = _items.Count - 1;
        return this;
    }

    /// <summary>Indeks pilihan yang dipilih frame ini, atau -1.</summary>
    // Dipanggil state tiap frame. Input sudah berupa polling (InputManager), bukan event:
    // MenuUpPressed/MenuDownPressed bernilai true hanya pada frame tombol ditekan.
    // Return -1 = belum ada pilihan; state hanya bertindak kalau hasilnya >= 0.
    public int Update(float deltaSeconds, InputManager input)
    {
        _clock += deltaSeconds;
        _selectAge += deltaSeconds;
        if (input.MenuUpPressed)
            Move(-1);
        if (input.MenuDownPressed)
            Move(1);
        // Enter/C hanya memilih kalau item aktif; item abu-abu tidak bisa dijalankan.
        if (input.MenuSelectPressed && _items[Selected].Enabled)
            return Selected;
        return -1;
    }

    // Pindah ke item aktif terdekat. Loop maksimal sebanyak jumlah item supaya tidak berputar selamanya
    // kalau SEMUA item disabled (tidak ada tujuan). Modulo ganda menjaga indeks tetap 0..Count-1,
    // termasuk saat bergerak mundur dari indeks 0 (hasil -1 di C# -> dibungkus ke Count-1).
    private void Move(int direction)
    {
        for (int step = 1; step <= _items.Count; step++)
        {
            int index = ((Selected + direction * step) % _items.Count + _items.Count) % _items.Count;
            if (_items[index].Enabled)
            {
                Selected = index;
                _selectAge = 0;
                return;
            }
        }
    }

    // Menggambar daftar dari atas ke bawah. Pilihan aktif tumbuh 8 px selama 0,12 detik (animasi halus)
    // dan teksnya bergoyang pelan; pilihan nonaktif berwarna abu-abu.
    // [MATERI 10 — Windform Pt 2.] GDI+: UiPanel untuk kotak, DrawString untuk label, FillPolygon untuk panah.
    public void Draw(Graphics g, int centerX, int top, int width = 280)
    {
        const int rowHeight = 50;
        // Hint rendering teks agar huruf kecil tetap tajam (bukan blur).
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        for (int i = 0; i < _items.Count; i++)
        {
            bool chosen = i == Selected;
            // grow: 0 -> 8 px mengikuti _selectAge/0.12, dibatasi 1 lalu dikali 8.
            float grow = chosen ? Math.Min(1f, _selectAge / 0.12f) * 8f : 0f;
            // Kotak dipusatkan di centerX; grow melebar ke kiri-kanan dan sedikit ke atas.
            var box = new Rectangle((int)(centerX - width / 2 - grow / 2), (int)(top + i * rowHeight - grow / 4),
                                    (int)(width + grow), (int)(40 + grow / 2));
            // paper:true untuk pilihan aktif (krem), false untuk baris lain (kayu gelap).
            UiPanel.Draw(g, box, paper: chosen);

            string label = _items[i].Label;
            SizeF size = g.MeasureString(label, _font);
            // Tiga warna: abu-abu (nonaktif), tinta gelap (aktif di atas krem), krem (baris biasa).
            Color color = !_items[i].Enabled ? Color.FromArgb(140, 130, 120)
                        : chosen ? UiPanel.Ink : Color.FromArgb(250, 236, 200);
            using SolidBrush brush = new(color);
            // Wobble = getaran vertikal ±1,5 px memakai Sin(waktu); hanya untuk pilihan aktif.
            float wobble = chosen ? MathF.Sin(_clock * 4f) * 1.5f : 0;
            g.DrawString(label, _font, brush, box.X + (box.Width - size.Width) / 2, box.Y + (box.Height - size.Height) / 2 + wobble);

            if (chosen)
            {
                // panah kecil di kiri yang maju-mundur
                float arrowX = box.X - 18 + MathF.Sin(_clock * 6f) * 3f;
                float midY = box.Y + box.Height / 2f;
                PointF[] arrow = { new(arrowX, midY - 7), new(arrowX + 10, midY), new(arrowX, midY + 7) };
                using SolidBrush gold = new(Color.Gold);
                g.FillPolygon(gold, arrow);
            }
        }
    }
}
