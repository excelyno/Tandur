// =====================================================================
// SUMMARY — DialogueState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mode dialog (bicara warga, surat kakek): teks muncul huruf demi huruf (efek mesin
//   tik), tombol lanjut mempercepat / pindah halaman / menutup. Saat ditutup, callback onFinished dijalankan
//   (misalnya: quest dimulai). Jam berhenti selama dialog.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, Time, ChangeState,
//   DialogueBox), System.Action (delegate callback), IReadOnlyList<string>. Dipakai oleh:
//   Game.ShowDialogue() (Core/Game.cs) — pemanggilnya Npc.cs (dialog warga & quest) dan Game.ShowIntro
//   (surat kakek), semuanya lewat IGameServices. Keluar: Close() → PlayingState DULU, baru onFinished.
// Materi PBO: inheritance + override, komposisi, DELEGATE/Action (callback) — teori lengkap di file ini,
//   null-conditional `?.Invoke()`, optional parameter, range operator `[..n]`, expression-bodied property.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode dialog (MVP 4): teks muncul huruf demi huruf (efek mesin tik).
/// Tombol lanjut (C / X / Enter / Spasi / Esc):
///   - teks belum selesai -> langsung tampil semua
///   - teks sudah selesai -> halaman berikutnya, atau tutup kalau halaman terakhir
/// Setelah ditutup, onFinished dipanggil (misalnya: quest dimulai). Jam berhenti selama dialog.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] DialogueState : GameState — dialog adalah mode sementara yang menggantikan PlayingState selama terbuka.
// [MATERI 11 — Model, View, Controller] DialogueState = Controller dialog: mengatur halaman & progres ketikan, DialogueBox menggambar (View).
public class DialogueState : GameState
{
    private const float CharactersPerSecond = 45f;

    // _speaker = nama penutur; _pages = daftar teks per halaman (hanya dibaca, tidak diubah state);
    // _onFinished = callback yang dijalankan setelah dialog ditutup (boleh null); _portrait = nama file gambar.
    // Action? = delegate "method tanpa parameter & tanpa hasil" yang disimpan sebagai nilai — pola callback.
    private readonly string _speaker;
    private readonly IReadOnlyList<string> _pages;
    private readonly Action? _onFinished;
    private readonly string? _portrait;
    private int _page;
    private float _typedCharacters;

    // Konstruktor menerima SEMUA data dialog dari pemanggil (Game.ShowDialogue). State tidak mencari
    // NPC/teks sendiri — ini yang membuat DialogueState bisa dipakai ulang untuk surat, papan, NPC, dll.
    public DialogueState(Game game, string speaker, IReadOnlyList<string> pages, Action? onFinished, string? portrait = null) : base(game)
    {
        _speaker = speaker;
        _pages = pages;
        _onFinished = onFinished;
        _portrait = portrait;
    }

    // Dua property turunan (computed): halaman yang sedang tampil dan apakah efek ketikan sudah selesai.
    // Tidak disimpan sebagai field terpisah supaya tidak ada dua sumber kebenaran yang bisa berbeda.
    private string CurrentPage => _pages[_page];
    private bool PageDone => _typedCharacters >= CurrentPage.Length;

    // Dipanggil sekali oleh Game.ChangeState(new DialogueState(...)) di Game.ShowDialogue.
    // Jam di-Pause dan pemain dihentikan; dialog tidak boleh berjalan bersamaan dengan gameplay.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame:
    //   1. halaman kosong = langsung tutup (mencegah index out of range),
    //   2. tambah progres ketikan (45 huruf/detik * deltaSeconds),
    //   3. kalau tidak ada tombol konfirmasi/Esc, selesai untuk frame ini,
    //   4. tombol ditekan: belum selesai → tampilkan semua; masih ada halaman → halaman berikutnya;
    //      halaman terakhir → Close().
    // ConfirmPressed = Enter/Space/C/X (lihat Core/InputManager.cs); Esc ditambahkan manual.
    public override void Update(float deltaSeconds)
    {
        if (_pages.Count == 0)
        {
            Close();
            return;
        }

        _typedCharacters += CharactersPerSecond * deltaSeconds;

        InputManager input = Game.Input;
        if (!input.ConfirmPressed && !input.WasPressed(Keys.Escape))
            return;

        if (!PageDone)
            _typedCharacters = CurrentPage.Length;       // lewati efek mesin tik
        else if (_page < _pages.Count - 1)
        {
            _page++;
            _typedCharacters = 0;
        }
        else
            Close();
    }

    /// <summary>Kembali bermain DULU, baru onFinished (yang boleh membuka dialog lain).</summary>
    // URUTAN INI PENTING: ChangeState(new PlayingState) lebih dulu, baru callback. Kalau dibalik,
    // callback yang memanggil ShowDialogue akan memasang DialogueState baru — lalu baris ChangeState
    // setelahnya menimpanya dengan PlayingState, sehingga dialog baru langsung hilang.
    private void Close()
    {
        Game.ChangeState(new PlayingState(Game));
        _onFinished?.Invoke();
    }

    // Gambar dunia + HUD tanpa toolbar (dialog bukan saatnya memakai alat), lalu kotak dialog.
    // `shown` = potongan teks sepanjang progres ketikan; CurrentPage[..shown] = range operator (C# 8+).
    // Kalau halaman kosong, tidak ada yang digambar supaya tidak ada kotak kosong.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        if (_pages.Count == 0)
            return;

        int shown = Math.Min(CurrentPage.Length, (int)_typedCharacters);
        Game.DialogueBox.Draw(g, _speaker, CurrentPage[..shown], PageDone, _page, _pages.Count, _portrait);
    }
}
