// =====================================================================
// SUMMARY — PullWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "cabut": parsnip ditarik ke atas, jagung dipatahkan ke bawah. Tanah
//   harus digoyang kiri-kanan dulu (Looseness); menarik paksa saat masih keras = daun putus.
//   State utama: Lift (seberapa jauh tercabut) dan Allowed (batas tarikan yang diizinkan).
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson (PullDown), LessonCanvas, Vector2,
//   GDI+; dibuat oleh LessonWidget.Create ("Pull"); dipakai CropLessonState/CropLessonView via induk.
// Materi PBO: inheritance + override (3, 4), polymorphism (4), state machine & invariant (5),
//   komposisi field objek (6), input tahan/seret (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Cabut (parsnip ke atas) atau patahkan (jagung ke bawah).
/// Pelajarannya: tanah/tangkai harus DIGOYANG dulu. Tarik paksa saat masih keras = daun putus.
/// Goyang kiri-kanan menaikkan "gembur"; makin gembur, makin jauh tanaman bisa ditarik.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `PullWidget : LessonWidget` — memakai Update/Draw/efek induk.
// [MATERI 4 — Polymorphism] Dibuat oleh LessonWidget.Create("Pull"); dipanggil lewat tipe LessonWidget. Override Play/DrawScene yang jalan milik kelas ini.
public class PullWidget : LessonWidget
{
    public const float GrabRadius = 0.12f;
    private const float TearDistance = 0.17f;   // tarikan sejauh ini melewati batas = putus
    private const float WiggleGain = 2.2f;      // geser 0,45 papan ke samping = gembur penuh
    private const float FollowRate = 7f;

    private readonly Vector2 _rest;     // titik pegang saat tanaman belum bergerak
    private readonly Vector2 _pullDirection;
    private readonly float _travel;     // jarak sampai tercabut (ruang papan)
    private Vector2 _last;
    private bool _done;
    private float _dirtTimer;

    public PullWidget(CropLesson lesson) : base(lesson)
    {
        _pullDirection = lesson.PullDown ? new Vector2(0, 1) : new Vector2(0, -1);
        _travel = lesson.PullDown ? 0.12f : 0.30f;
        _rest = lesson.PullDown ? new Vector2(0.60f, 0.20f) : new Vector2(0.5f, RootTop + 0.05f);
    }

    /// <summary>0 = masih tertanam, 1 = tercabut.</summary>
    public float Lift { get; private set; }

    /// <summary>0 = tanah keras, 1 = gembur.</summary>
    public float Looseness { get; private set; }

    public bool IsGrabbed { get; private set; }

    /// <summary>Batas tarikan sekarang: tanah keras = hanya 20%.</summary>
    public float Allowed => 0.2f + 0.8f * Looseness;

    public Vector2 GrabPoint => _rest + _pullDirection * Lift * _travel;

    // [MATERI 4 — Polymorphism] `override Done/Needed`: induk memakai properti yang sama untuk progress bar, nilainya diambil dari state kelas ini.
    public override int Done => _done ? 1 : 0;
    public override int Needed => 1;

    public override string Hint => Lesson.PullDown
        ? "Tahan klik di tongkol, putar kiri-kanan, lalu tarik ke BAWAH"
        : "Tahan klik di daun, goyang kiri-kanan, lalu tarik ke ATAS";

    // Parsnip: daun di atas, akar di bawah tanah
    private const float RootSize = 0.42f;
    private const float RootTop = LessonCanvas.GroundY - 0.35f * RootSize;

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() mengisi slot abstract induk (dipanggil Update saat belum Finish). Dua tahap: goyang (Looseness) lalu tarik (Lift).
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        if (!IsGrabbed)
        {
            if (!input.Pressed || Vector2.Distance(input.Pointer, GrabPoint) > GrabRadius)
                return;
            IsGrabbed = true;
            _last = input.Pointer;
        }

        if (!input.Held)
        {
            IsGrabbed = false;
            return;
        }

        Vector2 delta = input.Pointer - _last;
        _last = input.Pointer;

        // Goyang ke samping = tanah/tangkai makin gembur
        Looseness = Math.Min(1f, Looseness + Math.Abs(delta.X) * WiggleGain);
        _dirtTimer -= deltaSeconds;
        if (Math.Abs(delta.X) > 0.006f && _dirtTimer <= 0 && Looseness < 1f)
        {
            _dirtTimer = 0.12f;
            Burst(new Vector2(0.5f, LessonCanvas.GroundY), Lesson.PullDown ? Color.FromArgb(120, 170, 70) : Color.FromArgb(120, 80, 45), 3);
        }

        // Seberapa jauh pointer menarik, diukur dari titik pegang awal
        float reach = Vector2.Dot(input.Pointer - _rest, _pullDirection) / _travel;
        float target = Math.Clamp(reach, 0f, Allowed);
        Lift += (target - Lift) * Math.Min(1f, FollowRate * deltaSeconds);

        bool stuck = Lift >= Allowed - 0.02f && Looseness < 1f;
        float strain = (reach - Lift) * _travel;
        if (stuck && strain > TearDistance)
        {
            IsGrabbed = false;
            Burst(GrabPoint, Color.FromArgb(90, 170, 70), 8);
            AddMistake(Lesson.PullDown ? "Tongkolnya masih keras! Putar dulu." : "Daunnya putus! Goyang dulu.");
            return;
        }
        if (stuck && strain > TearDistance * 0.45f)
            Say(Lesson.PullDown ? "Putar kiri-kanan dulu!" : "Goyang kiri-kanan dulu!");

        if (Lift >= 0.98f)
        {
            _done = true;
            IsGrabbed = false;
            string sprite = $"produce_{Lesson.CropId}";
            FlyToBasket(sprite, GrabPoint, Lesson.PullDown ? 0.2f : RootSize);
            Burst(new Vector2(0.5f, LessonCanvas.GroundY), Color.FromArgb(120, 80, 45), 14);
            AddSuccess(Lesson.PullDown ? "Krek! Dapat!" : "Plop! Tercabut!");
            Finish();
        }
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene: retakan tanah (DrawLine), akun/umbi (canvas.Sprite), meter kemem (FillRectangle).
    protected override void DrawScene(LessonCanvas canvas)
    {
        float tilt = 0f;
        if (IsGrabbed)
            tilt = Math.Clamp((Pointer.X - GrabPoint.X) * 120f, -14f, 14f);

        if (Lesson.PullDown)
            DrawCorn(canvas, tilt);
        else
            DrawRoot(canvas, tilt);

        DrawLoosenessMeter(canvas);
        if (!_done)
            canvas.Hand(IsGrabbed ? GrabPoint : Pointer, IsGrabbed);
    }

    private void DrawRoot(LessonCanvas canvas, float tilt)
    {
        // Retakan tanah di sekitar batang: makin gembur, makin panjang
        float crack = 0.02f + Looseness * 0.09f;
        using Pen crackPen = new(Color.FromArgb(200, 60, 36, 18), 3f);
        PointF stem = canvas.At(new Vector2(0.5f, LessonCanvas.GroundY));
        foreach (float angle in new[] { 200f, 235f, 305f, 340f, 160f, 20f })
        {
            float rad = angle * MathF.PI / 180f;
            canvas.G.DrawLine(crackPen, stem.X, stem.Y + 2,
                              stem.X + MathF.Cos(rad) * canvas.Px(crack), stem.Y + 2 + MathF.Abs(MathF.Sin(rad)) * canvas.Px(crack) * 0.6f);
        }

        if (_done)
            return;
        float lifted = Lift * _travel;
        float shake = IsGrabbed && Lift >= Allowed - 0.02f ? MathF.Sin(canvas.Seconds * 60f) * 1.5f : 0f;
        canvas.Sprite("produce_parsnip", new Vector2(0.5f, RootTop + RootSize / 2f - lifted), RootSize, tilt + shake);
    }

    private void DrawCorn(LessonCanvas canvas, float tilt)
    {
        canvas.Plant("crop_corn_4", 0.62f);
        if (_done)
            return;
        float twist = tilt + MathF.Sin(canvas.Seconds * 25f) * Looseness * (IsGrabbed ? 4f : 0f);
        canvas.Sprite("produce_corn", GrabPoint, 0.2f, twist);
    }

    /// <summary>Meteran kecil "gembur" di kiri supaya anak paham kenapa harus digoyang.</summary>
    private void DrawLoosenessMeter(LessonCanvas canvas)
    {
        PointF top = canvas.At(new Vector2(0.06f, 0.18f));
        float height = canvas.Px(0.36f);
        var frame = new RectangleF(top.X, top.Y, 14, height);
        using SolidBrush back = new(Color.FromArgb(150, 40, 28, 18));
        using SolidBrush fill = new(Looseness >= 1f ? Color.FromArgb(120, 210, 90) : Color.FromArgb(230, 180, 90));
        canvas.G.FillRectangle(back, frame);
        float filled = (height - 4) * Looseness;
        canvas.G.FillRectangle(fill, frame.X + 2, frame.Bottom - 2 - filled, 10, filled);
        canvas.Label(Lesson.PullDown ? "Putar" : "Gembur", new Vector2(0.085f, 0.13f), Color.White);
    }
}
