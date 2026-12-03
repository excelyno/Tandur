// =====================================================================
// SUMMARY — TwistWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "putar buah sampai lepas" (tomat): tahan klik di buah lalu putar satu
//   putaran penuh (MathF.Tau). Putaran terlalu cepat (> MaxSpin rad/detik) = buah pecah. Indikator
//   cincin kemajuan memerah kalau pemain hampir terlalu cepat.
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson, LessonCanvas, AngleDelta dari induk,
//   Vector2, GDI+; dibuat oleh LessonWidget.Create ("Twist"); dipakai CropLessonState/CropLessonView
//   melalui tipe induk LessonWidget.
// Materi PBO: inheritance + override (3, 4), polymorphism (4), enkapsulasi Fruit & batas kecepatan (5),
//   komposisi array Fruit + nested class (6), input gerak memutar (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Putar buah sampai lepas (tomat): tahan klik di buah, lalu putari buahnya satu putaran penuh.
/// Memutar terlalu cepat = buahnya pecah. Pelajarannya: tomat dipetik dengan diputar pelan, bukan ditarik.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `TwistWidget : LessonWidget` — memakai Update/Draw/efek induk.
// [MATERI 4 — Polymorphism] Dibuat oleh LessonWidget.Create("Twist"); dipanggil lewat tipe LessonWidget.
public class TwistWidget : LessonWidget
{
    public const float GrabRadius = 0.08f;
    public const float MaxSpin = 16f;   // radian/detik (~2,5 putaran per detik)

    private readonly Fruit[] _fruits =
    {
        new(new Vector2(0.40f, 0.34f)),
        new(new Vector2(0.62f, 0.40f)),
        new(new Vector2(0.47f, 0.52f)),
    };

    private int _grabbed = -1;
    private float? _lastAngle;
    private float _spin;
    private int _picked;

    public TwistWidget(CropLesson lesson) : base(lesson)
    {
    }

    public IReadOnlyList<Fruit> Fruits => _fruits;
    public bool IsGrabbing => _grabbed >= 0;

    public override int Done => _picked;
    public override int Needed => Math.Min(_fruits.Length, Math.Max(1, Lesson.Count));
    public override string Hint => "Tahan klik di tomat, lalu putari pelan-pelan satu putaran";

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() = aturan gerakan TwistWidget: sudut pointer (Atan2) dikumpulkan jadi Turned; batas MaxSpin menjaga agar diputar pelan.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        if (_grabbed < 0)
        {
            if (input.Pressed)
                _grabbed = Array.FindIndex(_fruits, f => !f.Gone && Vector2.Distance(f.Position, input.Pointer) < GrabRadius);
            _lastAngle = null;
            _spin = 0;
            return;
        }

        if (!input.Held)
        {
            _grabbed = -1;
            return;
        }

        Fruit fruit = _fruits[_grabbed];
        Vector2 offset = input.Pointer - fruit.Position;
        if (offset.Length() < 0.025f)
            return;   // terlalu dekat ke tengah: sudutnya tidak jelas

        float angle = MathF.Atan2(offset.Y, offset.X);
        if (_lastAngle is { } last && deltaSeconds > 0)
        {
            float turn = Math.Abs(AngleDelta(last, angle));
            fruit.Turned += turn;
            _spin += (turn / deltaSeconds - _spin) * 0.25f;   // dihaluskan supaya satu sentakan tidak langsung salah
        }
        _lastAngle = angle;

        if (_spin > MaxSpin)
        {
            fruit.Turned = 0;
            _grabbed = -1;
            Burst(fruit.Position, Color.FromArgb(230, 60, 40), 12);
            AddMistake("Pecah! Putar pelan-pelan.");
            return;
        }

        if (fruit.Turned >= MathF.Tau)
        {
            fruit.Gone = true;
            _grabbed = -1;
            _picked++;
            FlyToBasket($"produce_{Lesson.CropId}", fruit.Position, 0.12f);
            AddSuccess(_picked >= Needed ? "Semua terpetik!" : "Lepas! Satu lagi.");
            if (_picked >= Needed)
                Finish();
        }
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene: DrawLine tangkai, sprite buah berputar, DrawArc cincin kemajuan (draw order = layer).
    protected override void DrawScene(LessonCanvas canvas)
    {
        canvas.Plant("crop_tomato_3", 0.66f);

        using Pen stem = new(Color.FromArgb(80, 130, 50), 3f);
        for (int i = 0; i < _fruits.Length; i++)
        {
            Fruit fruit = _fruits[i];
            if (fruit.Gone)
                continue;

            PointF top = canvas.At(fruit.Position + new Vector2(0, -0.075f));
            PointF hang = canvas.At(fruit.Position + new Vector2(0, -0.04f));
            canvas.G.DrawLine(stem, top, hang);

            bool held = i == _grabbed;
            float degrees = fruit.Turned * 25f;
            canvas.Sprite($"produce_{Lesson.CropId}", fruit.Position, held ? 0.13f : 0.12f, degrees);
            if (held)
                DrawProgressRing(canvas, fruit);
        }

        if (!IsFinished)
            canvas.Hand(Pointer, PointerHeld && IsGrabbing);
    }

    /// <summary>Lingkaran kemajuan putaran + warna memerah kalau terlalu cepat.</summary>
    private void DrawProgressRing(LessonCanvas canvas, Fruit fruit)
    {
        PointF c = canvas.At(fruit.Position);
        float r = canvas.Px(0.09f);
        bool tooFast = _spin > MaxSpin * 0.7f;
        using Pen back = new(Color.FromArgb(110, 255, 255, 255), 5f);
        using Pen done = new(tooFast ? Color.FromArgb(240, 240, 90, 60) : Color.FromArgb(240, 120, 220, 90), 5f);
        canvas.G.DrawEllipse(back, c.X - r, c.Y - r, r * 2, r * 2);
        float sweep = 360f * Math.Clamp(fruit.Turned / MathF.Tau, 0f, 1f);
        if (sweep > 1f)
            canvas.G.DrawArc(done, c.X - r, c.Y - r, r * 2, r * 2, -90f, sweep);
        if (tooFast)
            canvas.Label("pelan!", fruit.Position + new Vector2(0, -0.13f), Color.FromArgb(255, 200, 180));
    }

    public sealed class Fruit(Vector2 position)
    {
        public Vector2 Position { get; } = position;
        public float Turned { get; set; }
        public bool Gone { get; set; }
    }
}
