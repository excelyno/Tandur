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
public class CropLessonState : GameState
{
    public enum LessonPhase { Intro, Playing, Result }

    private const float QuickOutroSeconds = 0.7f;
    private const float KeyboardPointerSpeed = 0.75f;   // papan per detik

    private readonly Action? _apply;
    private LessonPhase _phase;
    private float _phaseSeconds;
    private Vector2 _keyboardPointer = new(0.5f, 0.45f);
    private bool _usingKeyboard;
    private Point _lastMouse;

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

    public CropLesson Lesson { get; }
    public LessonWidget Widget { get; }
    public LessonPhase Phase => _phase;
    public string PlantSprite { get; }

    /// <summary>Versi cepat: tanpa penjelasan & layar bintang.</summary>
    public bool IsQuick { get; }

    /// <summary>Detik sejak fase sekarang dimulai (animasi masuk, bintang muncul satu-satu).</summary>
    public float PhaseSeconds => _phaseSeconds;

    /// <summary>Tingkat Muda ke atas: panen dapat +1 buah (diberitahu di layar).</summary>
    public bool GradeBonus => Game.Lessons.Grade >= 2;

    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
        _lastMouse = Game.Input.MousePosition;
    }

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

    private void GoTo(LessonPhase phase)
    {
        _phase = phase;
        _phaseSeconds = 0;
    }

    /// <summary>Simpan bintang, jalankan aksi aslinya, lalu kembali bermain.</summary>
    private void Complete(int stars)
    {
        Game.Lessons.Record(Lesson.Id, stars);
        _apply?.Invoke();
        Game.ChangeState(new PlayingState(Game));
    }

    private void Cancel()
    {
        Game.PlaySound("ui_close");
        Game.Notify("Dibatalkan.", false);
        Game.ChangeState(new PlayingState(Game));
    }

    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g, showToolbar: false);
        Game.CropLessonView.Draw(g, this);
        Game.Toasts.Draw(g);
    }
}
