// =====================================================================
// SUMMARY — JournalState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: jurnal (tombol J): halaman daftar quest + halaman Buku Tani (Tab) berisi bintang
//   minigame bercocok tanam dan tombol latihan ulang (angka 1..9 atau klik baris). Jam berhenti selama
//   jurnal terbuka.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Input, LessonData.All,
//   StartPracticeLesson, Journal.Draw, ChangeState), CropLesson (data pelajaran), JournalMenu (UI).
//   Dipakai oleh: PlayingState.cs (tombol J). Keluar: J/MenuClose → PlayingState; pilih latihan →
//   Game.StartPracticeLesson() → CropLessonState (Core/Game.cs).
// Materi PBO: inheritance + override, komposisi, aritmetika enum (Keys.D1 + i), bool sebagai gate (return),
//   toggle boolean dengan negasi.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode jurnal (MVP 4): J membuka, J / Esc / X menutup. Jam berhenti selama jurnal terbuka.
/// Versi baru: Tab = halaman Buku Tani (bintang minigame + latihan ulang).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] JournalState : GameState — jurnal adalah mode tersendiri yang menggantikan PlayingState selama terbuka.
// [MATERI 11 — Model, View, Controller] JournalState = Controller: mengatur halaman aktif & aksi latihan, JournalMenu menggambar isi jurnal (View).
public class JournalState : GameState
{
    // Satu bool cukup untuk dua halaman (quest ↔ Buku Tani). Tidak perlu class state baru:
    // keduanya masih "mode jurnal" dengan input dan latar yang sama — menghindari over-engineering.
    private bool _showBook;

    // Konstruktor hanya meneruskan Game ke induk; data quest/lesson dibaca langsung dari Game saat Draw.
    public JournalState(Game game) : base(game)
    {
    }

    // Dipanggil sekali oleh Game.ChangeState(new JournalState(Game)) dari PlayingState (tombol J).
    // Jam di-Pause dan pemain dihentikan; jurnal adalah layar baca, bukan tempat beraksi di dunia.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Urutan Update:
    //   1. Tab = ganti halaman (langsung return, supaya Tab tidak ikut memicu aksi lain),
    //   2. kalau halaman Buku Tani, coba mulai latihan minigame,
    //   3. J / tombol tutup = kembali bermain.
    // Tombol 1..9 dan klik baris HANYA aktif di halaman Buku Tani (TryStartPractice).
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;

        if (input.WasPressed(Keys.Tab))
        {
            Game.PlaySound("select");
            _showBook = !_showBook;
            return;
        }

        if (_showBook && TryStartPractice(input))
            return;

        if (input.WasPressed(Keys.J) || input.MenuClosePressed)
        {
            Game.PlaySound("ui_close");
            Game.ChangeState(new PlayingState(Game));
        }
    }

    /// <summary>Tombol 1..9 atau klik baris = main lagi minigame itu (latihan, dunia tidak berubah).</summary>
    // Daftar lesson berasal dari database JSON (Game.LessonData.All) — jurnal tidak menyimpan salinan.
    // `byKey` = tombol angka 1..9; `byMouse` = klik di kotak baris (JournalMenu.BookRowRect).
    // Game.StartPracticeLesson membuat CropLessonState dengan apply = null: latihan TIDAK mengubah
    // dunia (tidak memanen/menghilangkan hama), hanya mencatat bintang. CropLessonState nanti kembali
    // ke PlayingState — jadi jurnal ikut tertutup, bukan ditumpuk di belakang minigame.
    private bool TryStartPractice(InputManager input)
    {
        IReadOnlyList<CropLesson> lessons = Game.LessonData.All;

        for (int i = 0; i < lessons.Count; i++)
        {
            bool byKey = i < 9 && input.WasPressed(Keys.D1 + i);
            bool byMouse = input.MouseDownPressed(MouseButtons.Left)
                           && JournalMenu.BookRowRect(i).Contains(input.MousePosition);
            if (byKey || byMouse)
            {
                Game.StartPracticeLesson(lessons[i]);
                return true;
            }
        }
        return false;
    }

    // Gambar dunia + HUD tanpa toolbar (jurnal menutupi sebagian layar dan bukan saatnya memakai alat),
    // lalu JournalMenu menggambar halaman sesuai _showBook. State tidak menggambar teks sendiri.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        Game.Journal.Draw(g, Game, _showBook);
    }
}
