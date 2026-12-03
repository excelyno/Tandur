// =====================================================================
// SUMMARY — CropLessonState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: minigame bercocok tanam (menanam/panen/hama): pemain menggerakkan tangan (mouse atau
//   WASD) di atas widget pelajaran, mencetak bintang, lalu AKSI ASLINYA dijalankan (callback _apply).
//   Pertama kali = pelajaran lengkap (Intro → Playing → Result/bintang); sesudahnya = versi cepat. Bintang
//   dicatat di Buku Tani; tingkat Muda ke atas memberi bonus panen.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Lessons, LessonData, Input,
//   ChangeState), CropLesson + LessonWidget (aturan main minigame ada di sana, dibuat via LessonWidget.Create),
//   CropLessonView, System.Action (delegate — teori: Core/States/DialogueState.cs). Dipakai oleh:
//   Game.OpenLesson()/StartPracticeLesson() (Core/Game.cs) — dari World/Objects/HoeDirt.cs (panen & hama
//   lewat IGameServices) dan JournalState.cs (latihan). Keluar: Complete/Cancel → PlayingState.
// Materi PBO: inheritance + override, komposisi, delegate/callback (rujuk DialogueState.cs), static factory
//   (LessonWidget.Create), lambda untuk callback OnFeedback, enum fase (rujuk DayEndState.cs).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Mode minigame bercocok tanam. Jam berhenti, pemain diam.
///
/// Pelajaran lengkap (pertama kali): Intro (cara main) -> Playing -> Result (bintang) -> kembali bermain.
/// Versi cepat (sudah pernah):        Playing -> sorak sebentar -> kembali bermain. Spasi = lewati.
/// X/Esc = batal (aksi tidak terjadi). Selesai = bintang dicatat di Buku Tani, lalu aksi aslinya dijalankan.
///
/// Mouse atau keyboard: panah/WASD menggerakkan tangan, C = tahan/klik.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] CropLessonState : GameState — minigame adalah mode sementara; Game hanya memanggil Update/Draw lewat tipe GameState.
// [MATERI 11 — Model, View, Controller] CropLessonState = Controller minigame: mengatur fase & input, LessonWidget (Model) menghitung hasil, CropLessonView menggambar (View).
public class CropLessonState : GameState
{
    // Tiga fase pelajaran lengkap. Versi cepat melewati Intro dan Result, jadi langsung Playing.
    public enum LessonPhase { Intro, Playing, Result }

    private const float QuickOutroSeconds = 0.7f;
    private const float KeyboardPointerSpeed = 0.75f;   // papan per detik

    // _apply = aksi dunia yang DITUNDA: panen/hilangkan hama baru dijalankan kalau minigame selesai
    // (atau dilewati dengan Spasi). Kalau pemain membatalkan, callback ini tidak pernah dipanggil.
    // _phase & _phaseSeconds = fase sekarang dan usianya; _keyboardPointer = tangan virtual 0..1.
    private readonly Action? _apply;
    private LessonPhase _phase;
    private float _phaseSeconds;
    private Vector2 _keyboardPointer = new(0.5f, 0.45f);
    private bool _usingKeyboard;
    private Point _lastMouse;

    // Konstruktor menerima lesson, sprite tanaman, aksi yang ditunda, dan mode cepat/panjang.
    // Widget dibuat SEKARANG (bukan saat Playing) supaya layar Intro bisa menampilkan adegan yang sama.
    // OnFeedback = callback widget untuk suara benar/salah dan getar kamera saat jawaban salah.
    public CropLessonState(Game game, CropLesson lesson, string plantSprite, Action? apply, bool quick) : base(game)
    {
        Lesson = lesson;
        PlantSprite = plantSprite;
        IsQuick = quick;
        _apply = apply;
        _phase = quick ? LessonPhase.Playing : LessonPhase.Intro;
        Widget = LessonWidget.Create(lesson);   // dibuat sekarang supaya Intro bisa menampilkan adegannya
        Widget.OnFeedback = success =>
        {
            Game.PlaySound(success ? "pop" : "wrong");
            if (!success)
                Game.ShakeCamera(2f, 0.12f);
        };
    }

    // Property get-only: data yang ditentukan saat konstruksi dan tidak boleh diubah dari luar.
    // Widget bertipe abstract LessonWidget — view hanya tahu cara menggambar widget, bukan jenis konkretnya.
    public CropLesson Lesson { get; }
    public LessonWidget Widget { get; }
    public LessonPhase Phase => _phase;
    public string PlantSprite { get; }

    /// <summary>Versi cepat: tanpa penjelasan & layar bintang.</summary>
    public bool IsQuick { get; }

    /// <summary>Detik sejak fase sekarang dimulai (animasi masuk, bintang muncul satu-satu).</summary>
    public float PhaseSeconds => _phaseSeconds;

    /// <summary>Tingkat Muda ke atas: panen dapat +1 buah (diberitahu di layar).</summary>
    // Delegasi ke LessonBook: aturan bonus ada di sistem, bukan di state minigame.
    public bool GradeBonus => Game.Lessons.Grade >= 2;

    // Dipanggil sekali oleh Game.ChangeState(new CropLessonState(...)) di Game.OpenLesson/
    // StartPracticeLesson. Jam di-Pause, pemain dihentikan, dan posisi mouse terakhir dicatat
    // supaya gerakan mouse pertama tidak dianggap "mouse baru dipakai" secara palsu.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
        _lastMouse = Game.Input.MousePosition;
    }

    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Update tiap frame. Batal (Esc/X) dicek PALING AWAL dan berlaku di semua fase — kecuali
    // konsekuensinya: batal berarti aksi dunia tidak dijalankan dan bintang tidak dicatat.
    // Setelah itu switch fase:
    //   Intro   → tunggu C/Enter/klik (mulai) atau Spasi (lewati),
    //   Playing → teruskan ke widget sampai selesai,
    //   Result  → tunggu 0,35 dtk (klik terakhir tidak ikut menutup) lalu ConfirmPressed.
    // [MATERI 4 — Polymorphism] Update meng-override GameState.Update; switch memilih logika per fase, sementara Widget.Update memanggil implementasi widget konkret.
    public override void Update(float deltaSeconds)
    {
        InputManager input = Game.Input;
        Game.Toasts.Update(deltaSeconds);
        _phaseSeconds += deltaSeconds;

        if (input.WasPressed(Keys.Escape) || input.WasPressed(Keys.X))
        {
            Cancel();
            return;
        }

        switch (_phase)
        {
            case LessonPhase.Intro:
                UpdateIntro(input);
                break;
            case LessonPhase.Playing:
                UpdatePlaying(deltaSeconds, input);
                break;
            case LessonPhase.Result:
                if (_phaseSeconds >= 0.35f && input.ConfirmPressed)   // klik terakhir tadi tidak ikut menutup
                    Complete(Widget.Stars);
                break;
        }
    }

    // Intro: Spasi = "sudah paham" → langsung jalankan aksi tanpa bintang (Complete(0)).
    // C/Enter/klik kiri = mulai bermain. Dua jalur ini sengaja dibedakan agar pemain lama tidak
    // dipaksa menonton penjelasan, tetapi tetap mendapat aksi yang benar.
    private void UpdateIntro(InputManager input)
    {
        if (input.WasPressed(Keys.Space))
        {
            Complete(0);   // "sudah paham": langsung jalankan aksi tanpa bintang
            return;
        }

        if (input.WasPressed(Keys.C) || input.WasPressed(Keys.Enter) || input.MouseDownPressed(MouseButtons.Left))
            GoTo(LessonPhase.Playing);
    }

    // Playing: versi cepat boleh dilewati dengan Spasi (tetap Complete(0), bukan batal).
    // Widget.Update menghitung gerakan tangan & hasil; kalau belum selesai, tunggu frame berikutnya.
    // Pelajaran lengkap → layar Result (bintang). Versi cepat → biarkan hasil terbang ke keranjang
    // selama QuickOutroSeconds, baru Complete. `_finishedSeconds` mencegah suara "good" berulang.
    private void UpdatePlaying(float deltaSeconds, InputManager input)
    {
        if (IsQuick && input.WasPressed(Keys.Space) && !Widget.IsFinished)
        {
            Complete(0);   // lewati gerakan, panen langsung
            return;
        }

        Widget.Update(deltaSeconds, ReadInput(deltaSeconds, input));
        if (!Widget.IsFinished)
            return;

        if (!IsQuick)
        {
            Game.PlaySound(Widget.Stars >= 2 ? "win" : "good");
            GoTo(LessonPhase.Result);
            return;
        }

        // Versi cepat: biarkan hasil terbang ke keranjang sebentar, lalu kembali bermain
        if (_finishedSeconds == 0)
            Game.PlaySound("good");
        _finishedSeconds += deltaSeconds;
        if (_finishedSeconds >= QuickOutroSeconds)
            Complete(Widget.Stars);
    }

    private float _finishedSeconds;

    /// <summary>Mouse di atas papan, atau tangan digerakkan panah/WASD. Yang terakhir dipakai yang menang.</summary>
    // Sumber input "terakhir dipakai menang": begitu tombol gerak ditekan, mode keyboard aktif dan
    // tangan digerakkan manual (di-clamp 0..1 agar tidak keluar papan); begitu mouse bergerak,
    // mode mouse kembali aktif dan CropLessonView.Pointer memetakan posisi layar ke papan.
    // held = tombol masih ditahan (untuk menyeret), pressed = baru ditekan frame ini.
    private LessonInput ReadInput(float deltaSeconds, InputManager input)
    {
        Vector2 keys = input.GetMoveVector();
        if (keys != Vector2.Zero)
        {
            _usingKeyboard = true;
            _keyboardPointer = Vector2.Clamp(_keyboardPointer + keys * KeyboardPointerSpeed * deltaSeconds, Vector2.Zero, Vector2.One);
        }
        if (input.MousePosition != _lastMouse)
        {
            _usingKeyboard = false;
            _lastMouse = input.MousePosition;
        }

        Vector2 pointer = _usingKeyboard ? _keyboardPointer : CropLessonView.Pointer(input.MousePosition, IsQuick);
        bool held = input.IsMouseHeld(MouseButtons.Left) || input.IsHeld(Keys.C);
        bool pressed = input.MouseDownPressed(MouseButtons.Left) || input.WasPressed(Keys.C);
        return new LessonInput(pointer, held, pressed);
    }

    // Ganti fase + reset timer fase (sama seperti GoTo di FishingState): animasi fase baru selalu
    // mulai dari 0, tidak mewarisi sisa waktu fase sebelumnya.
    private void GoTo(LessonPhase phase)
    {
        _phase = phase;
        _phaseSeconds = 0;
    }

    /// <summary>Simpan bintang, jalankan aksi aslinya, lalu kembali bermain.</summary>
    // Inilah "deferred action": aksi panen/hama disimpan sebagai delegate sejak gameplay, dan baru
    // dijalankan di sini — setelah minigame selesai. Urutannya: catat bintang → jalankan aksi dunia →
    // kembali ke PlayingState. Kalau Cancel(), dua langkah pertama tidak terjadi.
    private void Complete(int stars)
    {
        Game.Lessons.Record(Lesson.Id, stars);
        _apply?.Invoke();
        Game.ChangeState(new PlayingState(Game));
    }

    // Batal: suara tutup + pesan, kembali bermain TANPA mencatat bintang dan TANPA menjalankan _apply.
    // Karena itu pemain bisa membatalkan minigame tanpa kehilangan tanaman/hasil panen.
    private void Cancel()
    {
        Game.PlaySound("ui_close");
        Game.Notify("Dibatalkan.", false);
        Game.ChangeState(new PlayingState(Game));
    }

    // Gambar dunia + HUD tanpa toolbar, lalu CropLessonView (papan, tangan, bintang, penjelasan),
    // lalu toast. State hanya menyediakan data; view yang tahu tata letak tiap fase.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        Game.CropLessonView.Draw(g, this);
        Game.Toasts.Draw(g);
    }
}
