// =====================================================================
// SUMMARY — PauseState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menu jeda (Esc saat bermain): Lanjut Main, Simpan, Simpan & ke Judul. Dunia tetap
//   tergambar di belakang lapisan gelap, tetapi jam berhenti dan input permainan tidak diproses.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, ChangeState,
//   SaveGame, ReturnToTitle, Notify, Date/Time/Wallet), MenuList (UI). Dipakai oleh: PlayingState.cs
//   (tombol Esc). Keluar: Esc/menu → PlayingState; atau menu ke-3 → SaveGame + ReturnToTitle → TitleState.
// Materi PBO: inheritance + override, komposisi (MenuList), fluent interface (Add berantai), delegasi kerja
//   ke Game, alpha blending (lapisan gelap), named argument untuk parameter opsional.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>Menu jeda (MVP 5): Esc saat bermain. Jam berhenti. Lanjut / Simpan / Keluar ke judul.</summary>
// [MATERI 3 — Inheritance dan Class Diagram] PauseState : GameState — mode jeda adalah subclass state, bukan if-else di dalam PlayingState.
// [MATERI 11 — Model, View, Controller] PauseState = Controller: menerima pilihan menu, memanggil SaveGame/ReturnToTitle, MenuList menggambar.
public class PauseState : GameState
{
    // MenuList dirangkai dengan fluent API: Add mengembalikan this. Indeks pilihan = urutan Add (0,1,2),
    // sehingga Update cukup membandingkan `chosen` dengan angka — tidak ada string yang dibandingkan.
    private readonly MenuList _menu = new MenuList().Add("Lanjut Main").Add("Simpan").Add("Simpan & ke Judul");
    private readonly Font _titleFont = new("Segoe UI", 22f, FontStyle.Bold);
    private readonly Font _smallFont = new("Segoe UI", 10f, FontStyle.Bold);

    // Konstruktor hanya meneruskan Game ke induk (constructor chaining). Tidak ada persiapan lain:
    // menu sudah dibuat saat field diinisialisasi, dan data dunia dibaca langsung saat Draw.
    public PauseState(Game game) : base(game)
    {
    }

    // Dipanggil sekali oleh Game.ChangeState(new PauseState(Game)) dari PlayingState (tombol Esc).
    // Jam di-Pause supaya waktu tidak berjalan selama pemain membuka menu; pemain dihentikan supaya
    // tidak terus meluncur di belakang layar. Enter() milik PlayingState nanti yang me-Resume jam.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame. Dua jalur keluar:
    //   - Esc = jalan pintas "Lanjut Main" (tanpa memilih menu).
    //   - MenuList = pilihan eksplisit; hasilnya indeks atau -1.
    // Simpan & ke Judul sengaja hanya jalan kalau SaveGame() berhasil: kalau penulisan file gagal,
    // pemain TETAP di menu jeda supaya progres tidak hilang percuma.
    public override void Update(float deltaSeconds)
    {
        if (Game.Input.WasPressed(Keys.Escape))
        {
            Game.ChangeState(new PlayingState(Game));
            return;
        }

        int chosen = _menu.Update(deltaSeconds, Game.Input);
        if (chosen == 0)
        {
            // Kembali ke mode bermain; PlayingState.Enter() menyalakan lagi jam game.
            Game.ChangeState(new PlayingState(Game));
        }
        else if (chosen == 1)
        {
            // Simpan tanpa keluar: state tidak berubah, pemain bisa lanjut memilih.
            if (Game.SaveGame())
                Game.Notify("Permainan disimpan.");
        }
        else if (chosen == 2)
        {
            // Simpan dulu, baru buang dunia dan tampilkan judul (Game.ReturnToTitle → TitleState).
            if (Game.SaveGame())
                Game.ReturnToTitle();
        }
        // Toast tetap di-update supaya pesan "disimpan" muncul dan memudar walaupun jam game berhenti.
        Game.Toasts.Update(deltaSeconds);
    }

    // Gambar dunia + HUD di belakang (toolbar disembunyikan agar tidak terlihat seperti bisa dipakai),
    // lalu lapisan gelap 140/255, judul, menu, dan satu baris info tanggal/jam/uang.
    // Semua teks memakai MeasureString agar posisinya benar-benar di tengah layar.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        using (SolidBrush dim = new(Color.FromArgb(140, 0, 0, 0)))
            g.FillRectangle(dim, 0, 0, GameConfig.ScreenWidth, GameConfig.ScreenHeight);

        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        const string title = "Jeda";
        SizeF size = g.MeasureString(title, _titleFont);
        g.DrawString(title, _titleFont, Brushes.White, (GameConfig.ScreenWidth - size.Width) / 2, 150);

        _menu.Draw(g, GameConfig.ScreenWidth / 2, 220);

        // Interpolasi string ($"...") menyusun info dari objek: GameDate, TimeManager.ClockText, Wallet.Gold.
        string info = $"{Game.Date}  -  {Game.Time.ClockText}  -  {Game.Player.Wallet.Gold}g";
        SizeF infoSize = g.MeasureString(info, _smallFont);
        g.DrawString(info, _smallFont, Brushes.Gainsboro, (GameConfig.ScreenWidth - infoSize.Width) / 2, 390);
        Game.Toasts.Draw(g);
    }
}
