// =====================================================================
// SUMMARY — CutWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "potong tangkai": klik tahan lalu sabet melintasi garis putus-putus;
//   sabetan kena buah = salah. Kembang kol dipotong di bawah bunga, labu disisakan sedikit tangkai.
// Ketergantungan: mewarisi Farming/LessonWidget.cs; memakai CropLesson, LessonCanvas, Vector2, GDI+;
//   dibuat oleh LessonWidget.Create saat lessons.json memilih "Cut"; dijalankan CropLessonState
//   dan digambar CropLessonView lewat tipe induk LessonWidget.
// Materi PBO: inheritance + override (3, 4), polymorphism lewat template method induk (4), slot
//   abstract Play/DrawScene (7), input LessonInput (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 7 Abstract Class, Interface, dan Class Library; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Potong tangkai: tahan klik lalu SABET melintasi tangkai di garis putus-putus.
/// Kembang kol dipotong di bawah bunga; labu disisakan sedikit tangkainya (supaya awet).
/// Sabetan yang kena buahnya = salah.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `CutWidget : LessonWidget` — pewarisan: CutWidget "adalah" satu jenis LessonWidget, mewarisi Update/Draw/efek dari induk.
// [MATERI 4 — Polymorphism] Pemanggil (CropLessonState/CropLessonView) memegang tipe LessonWidget, jadi satu panggilan Update/Draw otomatis menjalankan versi CutWidget.
public class CutWidget : LessonWidget
{
    private const float TrailSeconds = 0.18f;

    private readonly List<(Vector2 Point, float Age)> _trail = new();
    private Vector2? _last;
    private bool _strokeCounted;
    private int _cuts;

    public CutWidget(CropLesson lesson) : base(lesson)
    {
        IsPumpkin = lesson.CropId == "pumpkin";
    }

    public bool IsPumpkin { get; }

    // Kembang kol: bunga di atas tangkai pendek. Labu: buah di tanah, tangkai di atasnya.
    public const float StemX = 0.5f;
    public float BandTop => IsPumpkin ? LessonCanvas.GroundY - 0.40f : LessonCanvas.GroundY - 0.08f;
    public float BandBottom => IsPumpkin ? LessonCanvas.GroundY - 0.33f : LessonCanvas.GroundY - 0.01f;
    private float FruitTop => IsPumpkin ? LessonCanvas.GroundY - 0.31f : LessonCanvas.GroundY - 0.42f;
    private float FruitBottom => IsPumpkin ? LessonCanvas.GroundY : LessonCanvas.GroundY - 0.08f;
    private Vector2 FruitCenter => new(StemX, (FruitTop + FruitBottom) / 2f);

    // [MATERI 4 — Polymorphism] `override Done/Hint` mengganti anggota abstract induk: induk memakai nama yang sama, nilainya berbeda per widget (di sini jumlah sabetan).
    public override int Done => _cuts;

    public override string Hint => "Tahan klik lalu sabet melintasi garis putus-putus";

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() = slot template method induk. Induk yang memanggil (Update), hanya saat !IsFinished; turunan mengisi aturan gerakannya.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        if (!input.Held)
        {
            _last = null;
            _strokeCounted = false;
            return;
        }

        _trail.Add((input.Pointer, 0f));
        if (_last is not { } last)
        {
            _last = input.Pointer;
            return;
        }
        _last = input.Pointer;

        // Apakah ruas ini melintasi tangkai (x = StemX)? Di ketinggian berapa?
        // `a * b > 0` = dua ujung ada di sisi yang SAMA, jadi belum menyentuh garis; `a == b` = sejajar.
        // `t` = bagian ruas sampai ke tangkai (0..1), lalu `y` = tinggi potongan; dengan itu sabetan
        // miring tetap dihitung dari titik potong yang tepat, bukan dari posisi pointer saja.
        float a = last.X - StemX, b = input.Pointer.X - StemX;
        if (_strokeCounted || a * b > 0 || a == b)
            return;
        float t = a / (a - b);
        float y = last.Y + (input.Pointer.Y - last.Y) * t;

        if (y >= BandTop && y <= BandBottom)
        {
            _strokeCounted = true;
            _cuts++;
            Burst(new Vector2(StemX, y), Color.FromArgb(140, 200, 90), 8);
            if (_cuts >= Needed)
            {
                FlyToBasket($"produce_{Lesson.CropId}", FruitCenter, 0.3f);
                AddSuccess("Sret! Terpotong rapi!");
                Finish();
            }
            else
                AddSuccess("Sekali lagi, tangkainya keras!");
        }
        else if (y >= FruitTop && y <= FruitBottom)
        {
            _strokeCounted = true;
            Burst(new Vector2(StemX, y), IsPumpkin ? Color.FromArgb(240, 150, 50) : Color.FromArgb(245, 240, 220), 8);
            AddMistake(IsPumpkin ? "Kena labunya! Sisakan tangkai." : "Kena bunganya! Potong di bawah.");
        }
    }

    protected override void Animate(float deltaSeconds)
    {
        for (int i = 0; i < _trail.Count; i++)
            _trail[i] = (_trail[i].Point, _trail[i].Age + deltaSeconds);
        _trail.RemoveAll(p => p.Age > TrailSeconds);
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene menggambar via GDI+ (Graphics, SolidBrush, Pen, DrawBezier) memakai canvas.At()/Px().
    protected override void DrawScene(LessonCanvas canvas)
    {
        Graphics g = canvas.G;
        // Tangkai
        using (SolidBrush stem = new(Color.FromArgb(96, 150, 60)))
        {
            PointF top = canvas.At(new Vector2(StemX, IsPumpkin ? LessonCanvas.GroundY - 0.44f : FruitBottom - 0.02f));
            PointF bottom = canvas.At(new Vector2(StemX, IsPumpkin ? FruitTop + 0.02f : LessonCanvas.GroundY));
            float w = canvas.Px(0.045f);
            g.FillRectangle(stem, top.X - w / 2, top.Y, w, bottom.Y - top.Y);
            if (IsPumpkin)   // sulur labu menjalar ke samping
            {
                using Pen vine = new(Color.FromArgb(96, 150, 60), w * 0.8f);
                g.DrawBezier(vine, top, canvas.At(new Vector2(0.62f, 0.14f)), canvas.At(new Vector2(0.78f, 0.24f)), canvas.At(new Vector2(0.95f, 0.18f)));
                canvas.Sprite("lesson_leaf", new Vector2(0.82f, 0.17f), 0.14f, 30f);
            }
        }

        // Bekas potongan
        using (Pen notch = new(Color.FromArgb(230, 250, 245, 210), 3f))
        {
            for (int i = 0; i < _cuts; i++)
            {
                PointF n = canvas.At(new Vector2(StemX, (BandTop + BandBottom) / 2f + (i - 0.5f) * 0.02f));
                g.DrawLine(notch, n.X - canvas.Px(0.03f), n.Y, n.X + canvas.Px(0.03f), n.Y - 3);
            }
        }

        if (!IsFinished)   // setelah selesai, buahnya sedang terbang ke keranjang
        {
            float wobble = Flash > 0 ? MathF.Sin(canvas.Seconds * 50f) * 4f : 0f;
            canvas.Sprite($"produce_{Lesson.CropId}", FruitCenter, IsPumpkin ? 0.36f : 0.38f, wobble);
        }

        if (!IsFinished)
            DrawCutGuide(canvas);
        DrawTrail(canvas);
    }

    /// <summary>Garis putus-putus berkedip: "potong di sini".</summary>
    private void DrawCutGuide(LessonCanvas canvas)
    {
        float y = (BandTop + BandBottom) / 2f;
        PointF left = canvas.At(new Vector2(StemX - 0.14f, y));
        PointF right = canvas.At(new Vector2(StemX + 0.14f, y));
        int alpha = 150 + (int)(MathF.Sin(canvas.Seconds * 6f) * 80f);
        using Pen dash = new(Color.FromArgb(alpha, 255, 250, 200), 3f) { DashStyle = DashStyle.Dash };
        canvas.G.DrawLine(dash, left, right);
        canvas.Label("potong di sini", new Vector2(StemX - 0.28f, y), Color.FromArgb(255, 250, 210));
    }

    /// <summary>Jejak pisau: garis putih menipis.</summary>
    private void DrawTrail(LessonCanvas canvas)
    {
        for (int i = 1; i < _trail.Count; i++)
        {
            float life = 1f - _trail[i].Age / TrailSeconds;
            using Pen blade = new(Color.FromArgb((int)(220 * life), 255, 255, 255), 2f + 6f * life);
            blade.StartCap = blade.EndCap = LineCap.Round;
            canvas.G.DrawLine(blade, canvas.At(_trail[i - 1].Point), canvas.At(_trail[i].Point));
        }
    }
}
