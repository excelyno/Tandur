// =====================================================================
// SUMMARY — AdminPanel.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: panel bantu presentasi/demo (toggle F9). Menampilkan daftar tombol AdminCommand di
//   sisi kanan layar, mendeteksi klik, dan menggambar status saklar; isi aksi ada di kelas command-nya.
// Ketergantungan: memakai Game (Core/Game.cs), AdminCommand beserta turunannya (Admin/AdminCommand.cs),
//   GameConfig; dipakai oleh PlayingState (Toggle, HandleClick, Draw).
// Materi PBO: polymorphism (abstract AdminCommand → Execute/IsOn), composition (panel memiliki List<AdminCommand>),
//   encapsulation (IsOpen private set), abstraksi lewat abstract class.
// Materi kuliah (referensi): 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library;
//   10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================

namespace FarmGame.UI;

/// <summary>
/// Panel admin untuk presentasi (F9). Daftar tombol di sisi kanan layar, diklik dengan mouse.
/// Panel hanya tahu "daftar AdminCommand"; isi tiap tombol ada di kelas perintahnya masing-masing.
/// </summary>
// [MATERI 11 — Model, View, Controller] AdminPanel = View + input handler ringan; aksi sesungguhnya ada di AdminCommand (bukan di panel).
public class AdminPanel
{
    // Tata letak tombol: lebar 240, tinggi 26, jarak 4, judul 30, margin 10.
    private const int ButtonWidth = 240;
    private const int ButtonHeight = 26;
    private const int Gap = 4;
    private const int HeaderHeight = 30;
    private const int Margin = 10;

    private readonly Font _font = new("Segoe UI", 9.5f, FontStyle.Bold);
    private readonly Font _header = new("Segoe UI", 11f, FontStyle.Bold);

    // Komposisi + polymorphism: panel menyimpan daftar bertipe ABSTRAK AdminCommand. Panel tidak tahu
    // kelas konkretnya (SkipHourCommand, NextDayCommand, ...); ia hanya memanggil Label/IsOn/Execute.
    // Tombol baru = tambahkan satu turunan AdminCommand ke daftar ini, tanpa mengubah logika panel.
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `List<AdminCommand>` = koleksi tipe abstract; objek konkretnya bermacam-macam.
    private readonly List<AdminCommand> _commands = new()
    {
        new SkipHourCommand(),
        new NextDayCommand(),
        new PauseClockCommand(),
        new NextSeasonCommand(),
        new WaterAllCommand(),
        new GrowOneDayCommand(),
        new RipenAllCommand(),
        new FastGrowthCommand(),
        new SpawnPestCommand(),
        new InstantBiteCommand(),
        new AddGoldCommand(),
        new AddSeedsCommand(),
    };

    // Status buka/tutup hanya bisa diubah lewat Toggle(); luar hanya membaca.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set` mencegah state lain membuka panel tanpa melewati aturan F9.
    public bool IsOpen { get; private set; }

    // Dipanggil PlayingState saat tombol F9 baru ditekan.
    public void Toggle() => IsOpen = !IsOpen;

    // Panel menempel di kanan: x = lebar layar - lebar tombol - 3*margin; tinggi mengikuti jumlah tombol.
    private static Rectangle PanelRect(int count) => new(
        GameConfig.ScreenWidth - ButtonWidth - Margin * 3,
        60,
        ButtonWidth + Margin * 2,
        HeaderHeight + count * (ButtonHeight + Gap) + Margin);

    // Kotak tombol ke-index: di bawah header, digeser vertical sesuai index.
    private static Rectangle ButtonRect(Rectangle panel, int index) => new(
        panel.X + Margin,
        panel.Y + HeaderHeight + index * (ButtonHeight + Gap),
        ButtonWidth,
        ButtonHeight);

    /// <summary>Klik kiri. True kalau klik mengenai panel (jadi tidak ikut memakai alat).</summary>
    // Return true juga saat klik di panel tapi bukan tombol: PlayingState memakai nilai ini untuk
    // "menelan" klik agar tidak diteruskan sebagai pemakaian alat di kebun.
    public bool HandleClick(Game game, Point mouse)
    {
        Rectangle panel = PanelRect(_commands.Count);
        // Panel tertutup atau klik di luar panel -> bukan urusan panel (false), game boleh memproses klik.
        if (!IsOpen || !panel.Contains(mouse))
            return false;

        for (int i = 0; i < _commands.Count; i++)
        {
            // Bukan tombol ini -> lanjut ke tombol berikutnya.
            if (!ButtonRect(panel, i).Contains(mouse))
                continue;

            // POLYMORFISME: `_commands[i]` bertipe AdminCommand, tetapi Execute() yang berjalan adalah
            // override milik objek konkret (mis. NextDayCommand). Panel tidak perlu switch-case per tombol.
            string message = _commands[i].Execute(game);   // polimorfisme: tombol apa pun, cara panggilnya sama
            game.Toasts.Push("Admin: " + message, true);
            game.PlaySound("select");
            // satu klik hanya mengenai satu tombol
            break;
        }
        return true;
    }

    // Menggambar panel hanya kalau terbuka. Semua koordinat sudah dalam ruang game 960x576.
    // [MATERI 10 — Windform Pt 2.] GDI+: FillRectangle/DrawRectangle untuk panel, DrawString untuk label.
    public void Draw(Graphics g, Game game, Point mouse)
    {
        if (!IsOpen)
            return;

        Rectangle panel = PanelRect(_commands.Count);
        // Latar gelap transparan (alpha 225) + bingkai emas 2 px + judul.
        using SolidBrush back = new(Color.FromArgb(225, 25, 25, 35));
        using Pen border = new(Color.FromArgb(255, 200, 80), 2);
        g.FillRectangle(back, panel);
        g.DrawRectangle(border, panel);
        g.DrawString("ADMIN  (F9 = tutup)", _header, Brushes.Gold, panel.X + Margin, panel.Y + 6);

        // Tiga warna tombol: biasa (biru tua), hover (biru terang), saklar menyala (hijau).
        using SolidBrush button = new(Color.FromArgb(70, 75, 95));
        using SolidBrush hover = new(Color.FromArgb(105, 115, 150));
        using SolidBrush on = new(Color.FromArgb(60, 150, 80));
        for (int i = 0; i < _commands.Count; i++)
        {
            AdminCommand command = _commands[i];
            Rectangle rect = ButtonRect(panel, i);
            // IsOn bertipe bool? (nullable): null = tombol biasa; true/false = saklar nyala/mati.
            bool? isOn = command.IsOn(game);

            // Urutan prioritas warna: saklar menyala > mouse hover > biasa.
            Brush fill = isOn == true ? on : rect.Contains(mouse) ? hover : button;
            g.FillRectangle(fill, rect);

            // Tombol saklar menampilkan statusnya; tombol biasa hanya label.
            string label = isOn == null ? command.Label : $"{command.Label}: {(isOn.Value ? "NYALA" : "mati")}";
            g.DrawString(label, _font, Brushes.White, rect.X + 8, rect.Y + 5);
        }
    }
}
