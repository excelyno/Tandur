// =====================================================================
// SUMMARY — ScrubWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "gosok pelan sampai bersih": kentang = sibak gundukan tanah di atas
//   umbi; kutu daun = usap daun dengan spons. Gosokan terlalu cepat (Speed > MaxSpeed) = salah.
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson, LessonCanvas, Tints, Vector2, GDI+;
//   dibuat oleh LessonWidget.Create ("Scrub") untuk panen kentang maupun hama aphid; dipakai
//   CropLessonState/CropLessonView lewat tipe induk.
// Materi PBO: inheritance + override (3, 4), polymorphism (4), enkapsulasi invariant kecepatan (5),
//   komposisi array Spot + nested class (6), input seret (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Gosok pelan sampai bersih:
///   kentang   = sibak tanah di atas umbi (tanah dipotong, umbi terlihat satu-satu)
///   kutu daun = usap daun dengan spons (tanaman pemain apa adanya)
/// Menggosok terlalu kencang = salah (umbi lecet / daun sobek). Pelajarannya: hati-hati.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `ScrubWidget : LessonWidget` — memakai Update/Draw/efek induk.
// [MATERI 4 — Polymorphism] Dibuat oleh LessonWidget.Create("Scrub") untuk kentang maupun aphid; dipanggil lewat tipe LessonWidget.
public class ScrubWidget : LessonWidget
{
    public const float SpotRadius = 0.085f;
    public const float MaxSpeed = 4f;      // papan per detik; lebih cepat = terlalu kasar
    private const float CleanPerUnit = 3.2f; // gosokan ~0,3 papan = satu tempat bersih

    private readonly Spot[] _spots;
    private Vector2? _last;
    private float _speed;
    private float _roughCooldown;
    private int _cleared;

    public ScrubWidget(CropLesson lesson) : base(lesson)
    {
        IsPotato = lesson.CropId == "potato";
        float g = LessonCanvas.GroundY;
        _spots = IsPotato
            ? new[] { new Spot(new(0.29f, g + 0.12f)), new Spot(new(0.50f, g + 0.21f)), new Spot(new(0.70f, g + 0.11f)), new Spot(new(0.38f, g + 0.27f)) }
            : new[] { new Spot(new(0.38f, 0.36f)), new Spot(new(0.62f, 0.33f)), new Spot(new(0.43f, 0.52f)), new Spot(new(0.64f, 0.50f)) };
    }

    public bool IsPotato { get; }
    public IReadOnlyList<Spot> Spots => _spots;

    // [MATERI 4 — Polymorphism] `override Done/Needed`: jumlah titik bersih dari kelas ini, dibaca induk lewat nama yang sama.
    public override int Done => _cleared;
    public override int Needed => _spots.Length;

    public override string Hint => IsPotato
        ? "Tahan klik lalu gosok gundukan tanah pelan-pelan"
        : "Tahan klik lalu usap kutu di daun pelan-pelan";

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() = aturan gerakan ScrubWidget. Mengukur kecepatan pointer; > MaxSpeed = AddMistake, <= = kurangi Dirt tiap spot.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        _roughCooldown = Math.Max(0, _roughCooldown - deltaSeconds);
        if (!input.Held)
        {
            _last = null;
            _speed = 0;
            return;
        }

        if (_last is not { } last || deltaSeconds <= 0)
        {
            _last = input.Pointer;
            return;
        }
        _last = input.Pointer;

        float moved = Vector2.Distance(last, input.Pointer);
        _speed += (moved / deltaSeconds - _speed) * 0.3f;

        foreach (Spot spot in _spots)
        {
            if (spot.Dirt <= 0 || Vector2.Distance(spot.Position, input.Pointer) > SpotRadius)
                continue;

            if (_speed > MaxSpeed)
            {
                if (_roughCooldown <= 0)
                {
                    _roughCooldown = 0.8f;
                    AddMistake(IsPotato ? "Pelan-pelan, umbinya bisa lecet!" : "Pelan-pelan, daunnya bisa sobek!");
                }
                return;
            }

            spot.Dirt -= moved * CleanPerUnit;
            if (spot.Dirt > 0)
                continue;

            spot.Dirt = 0;
            _cleared++;
            if (IsPotato)
                FlyToBasket("produce_potato", spot.Position, 0.13f);
            Burst(spot.Position, IsPotato ? Color.FromArgb(110, 72, 40) : Color.FromArgb(200, 190, 60), 10);
            AddSuccess(_cleared >= Needed ? (IsPotato ? "Semua kentang ketemu!" : "Daunnya bersih!") : IsPotato ? "Ketemu!" : "Bersih!");
            if (_cleared >= Needed)
            {
                Finish();
                return;
            }
        }
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene: FillEllipse untuk gundukan tanah/bekas gigitan, FillPolygon untuk sekop, FillRectangle untuk spons.
    protected override void DrawScene(LessonCanvas canvas)
    {
        if (IsPotato)
            DrawPotatoes(canvas);
        else
            DrawAphids(canvas);

        if (!IsFinished)
            DrawTool(canvas);
    }

    private void DrawPotatoes(LessonCanvas canvas)
    {
        canvas.Plant("crop_potato_3", 0.5f);

        // Akar dari pangkal batang ke tiap umbi
        PointF stem = canvas.At(new Vector2(0.5f, LessonCanvas.GroundY + 0.01f));
        using Pen root = new(Color.FromArgb(170, 225, 200, 150), 2f);
        foreach (Spot spot in _spots)
            canvas.G.DrawLine(root, stem, canvas.At(spot.Position));

        using SolidBrush clump = new(Color.FromArgb(255, 92, 58, 32));
        using SolidBrush crumb = new(Color.FromArgb(255, 128, 86, 50));
        foreach (Spot spot in _spots)
        {
            if (spot.Dirt <= 0)
                continue;   // umbi yang bersih sudah terbang ke keranjang
            canvas.Sprite("produce_potato", spot.Position, 0.13f);

            // Gundukan tanah: makin digosok, makin kecil & tembus pandang
            float r = canvas.Px(SpotRadius) * (0.55f + 0.45f * spot.Dirt);
            PointF c = canvas.At(spot.Position);
            int alpha = (int)(255 * Math.Clamp(spot.Dirt * 1.4f, 0f, 1f));
            using SolidBrush a = new(Color.FromArgb(alpha, clump.Color));
            using SolidBrush b = new(Color.FromArgb(alpha, crumb.Color));
            canvas.G.FillEllipse(a, c.X - r, c.Y - r * 0.8f, r * 2, r * 1.6f);
            canvas.G.FillEllipse(b, c.X - r * 0.5f, c.Y - r * 0.6f, r * 0.5f, r * 0.4f);
            canvas.G.FillEllipse(b, c.X + r * 0.2f, c.Y, r * 0.4f, r * 0.35f);
        }
    }

    private void DrawAphids(LessonCanvas canvas)
    {
        canvas.Plant(canvas.PlantSprite, 0.66f);
        foreach (Spot spot in _spots)
        {
            if (spot.Dirt <= 0)
                continue;
            canvas.Assets.Opacity = Math.Clamp(spot.Dirt * 1.3f, 0.15f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float t = canvas.Seconds * 0.8f + i * 2.1f + spot.Position.X * 9f;
                var crawl = new Vector2(MathF.Cos(t) * 0.025f, MathF.Sin(t * 1.3f) * 0.018f);
                canvas.Sprite("pest_aphid", spot.Position + crawl, 0.065f, MathF.Cos(t) * 20f);
            }
            canvas.Assets.Opacity = 1f;
        }
    }

    /// <summary>Sekop kecil (kentang) atau spons (kutu daun) di posisi pointer, bergetar saat menggosok.</summary>
    private void DrawTool(LessonCanvas canvas)
    {
        PointF p = canvas.At(Pointer);
        float jiggle = PointerHeld ? MathF.Sin(canvas.Seconds * 40f) * 2f : 0f;
        Graphics g = canvas.G;
        using Pen outline = new(Color.FromArgb(220, 60, 40, 25), 2f);
        if (IsPotato)
        {
            using SolidBrush blade = new(Color.FromArgb(235, 190, 195, 200));
            using SolidBrush handle = new(Color.FromArgb(235, 150, 95, 50));
            PointF[] spade = { new(p.X - 8 + jiggle, p.Y - 2), new(p.X + 8 + jiggle, p.Y - 2), new(p.X + jiggle, p.Y + 12) };
            g.FillRectangle(handle, p.X - 3 + jiggle, p.Y - 20, 6, 18);
            g.FillPolygon(blade, spade);
            g.DrawPolygon(outline, spade);
        }
        else
        {
            using SolidBrush sponge = new(Color.FromArgb(235, 245, 215, 90));
            var box = new RectangleF(p.X - 12 + jiggle, p.Y - 8, 24, 16);
            g.FillRectangle(sponge, box);
            g.DrawRectangle(outline, box.X, box.Y, box.Width, box.Height);
        }
    }

    public sealed class Spot(Vector2 position)
    {
        public Vector2 Position { get; } = position;

        /// <summary>1 = tertutup penuh, 0 = bersih.</summary>
        public float Dirt { get; set; } = 1f;
    }
}
