// =====================================================================
// SUMMARY — SnailWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "ambil bekicot": sibak daun yang menutupi bekicot, tahan klik lalu
//   seret ke ember (BasketSpot). Bekicot yang dibiarkan terlalu lama menggigit daun = salah.
//   Daun penutup digambar paling akhir supaya benar-benar menutupi bekicotnya.
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson, LessonCanvas, Vector2, GDI+; dibuat
//   oleh LessonWidget.Create ("Snail") untuk hama snail; dipakai CropLessonState/CropLessonView via
//   tipe induk (ShowsBasket true karena memakai ember).
// Materi PBO: inheritance + override (3, 4), polymorphism (4), enkapsulasi state Snail (5),
//   komposisi array Snail + nested class (6), input seret (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Ambil bekicot dari tanaman pemain (digambar sesuai keadaannya sekarang).
/// Sebagian bekicot bersembunyi di balik daun: dekatkan tangan supaya daunnya tersibak.
/// Seret bekicot ke ember. Bekicot yang dibiarkan lama menggigit daun = salah.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `SnailWidget : LessonWidget` — memakai Update/Draw/efek induk.
// [MATERI 4 — Polymorphism] Dibuat oleh LessonWidget.Create("Snail") untuk hama snail; dipanggil lewat tipe LessonWidget.
public class SnailWidget : LessonWidget
{
    public const float GrabRadius = 0.075f;
    public const float BucketRadius = 0.12f;
    public const float EatSeconds = 8f;
    private const float CrawlSpeed = 0.08f;
    private static readonly Vector2 PlantCenter = new(0.5f, 0.42f);

    private readonly Snail[] _snails =
    {
        new(new Vector2(0.36f, 0.40f), hidden: true),
        new(new Vector2(0.63f, 0.33f), hidden: false),
        new(new Vector2(0.50f, 0.55f), hidden: true),
    };

    private int _held = -1;
    private int _collected;
    private int _bites;

    public SnailWidget(CropLesson lesson) : base(lesson)
    {
    }

    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: SnailWidget memiliki array Snail; nested class Snail menyimpan posisi, LeafLift, EatTimer.
    public IReadOnlyList<Snail> Snails => _snails;
    public bool IsHolding => _held >= 0;

    // [MATERI 4 — Polymorphism] `override Done/Needed`: induk membaca jumlah bekicot yang masuk ember lewat nama properti yang sama.
    public override int Done => _collected;
    public override int Needed => _snails.Length;
    public override string Hint => "Sibak daun, tahan klik bekicot, seret ke ember";

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() = aturan gerakan SnailWidget: sibak daun, gerakkan bekicot, hitung gigitan, cek pelepasan di ember.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        for (int i = 0; i < _snails.Length; i++)
        {
            Snail snail = _snails[i];
            if (snail.Gone)
                continue;

            // Daun tersibak kalau tangan mendekat
            float lift = Vector2.Distance(input.Pointer, snail.Home) < 0.13f ? 1f : 0f;
            snail.LeafLift += (lift - snail.LeafLift) * Math.Min(1f, 8f * deltaSeconds);

            if (i == _held)
                continue;
            Crawl(snail, deltaSeconds);

            if (!snail.OnPlant)
                continue;
            snail.EatTimer += deltaSeconds;
            if (snail.EatTimer >= EatSeconds)
            {
                snail.EatTimer = 0;
                _bites++;
                Burst(snail.Position, Color.FromArgb(100, 170, 70), 6);
                AddMistake("Daunnya digigit bekicot!");
                if (IsFinished)
                    return;
            }
        }

        if (_held < 0)
        {
            if (input.Pressed)
                _held = Array.FindIndex(_snails, s => !s.Gone && s.IsVisible && Vector2.Distance(s.Position, input.Pointer) < GrabRadius);
            return;
        }

        Snail carried = _snails[_held];
        if (input.Held)
        {
            carried.Position = input.Pointer;
            return;
        }

        // Dilepas
        _held = -1;
        if (Vector2.Distance(input.Pointer, LessonCanvas.BasketSpot) < BucketRadius)
        {
            carried.Gone = true;
            _collected++;
            Burst(LessonCanvas.BasketSpot, Color.FromArgb(200, 170, 120), 6);
            AddSuccess(_collected >= Needed ? "Semua bekicot ditangkap!" : "Masuk ember!");
            if (_collected >= Needed)
                Finish();
        }
        else
            Say("Masukkan ke ember!");   // bekicot akan merayap kembali ke tanaman
    }

    /// <summary>Di tanaman: berputar pelan di tempatnya. Di luar tanaman: merayap pulang.</summary>
    private static void Crawl(Snail snail, float deltaSeconds)
    {
        Vector2 toHome = snail.Home - snail.Position;
        if (toHome.Length() > 0.03f)
        {
            Vector2 step = Vector2.Normalize(toHome) * CrawlSpeed * deltaSeconds;
            snail.FacingRight = step.X > 0;
            snail.Position += step;
            return;
        }
        snail.Phase += deltaSeconds * 0.6f;
        Vector2 wander = snail.Home + new Vector2(MathF.Cos(snail.Phase), MathF.Sin(snail.Phase * 1.4f) * 0.5f) * 0.02f;
        snail.FacingRight = wander.X > snail.Position.X;
        snail.Position = wander;
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene: bekicot digambar dulu, daun penutup belakangan (= urutan layer GDI+ menentukan siapa di depan).
    protected override void DrawScene(LessonCanvas canvas)
    {
        canvas.Plant(canvas.PlantSprite, 0.66f);
        DrawBites(canvas);

        for (int i = 0; i < _snails.Length; i++)
        {
            Snail snail = _snails[i];
            if (snail.Gone)
                continue;
            bool held = i == _held;
            float wriggle = held ? MathF.Sin(canvas.Seconds * 30f) * 8f : 0f;
            canvas.Sprite("pest_snail", snail.Position, held ? 0.12f : 0.1f, wriggle, flipX: !snail.FacingRight);
        }

        // Daun penutup digambar SETELAH bekicot supaya menutupinya
        foreach (Snail snail in _snails.Where(s => s.Hidden && !s.Gone))
        {
            Vector2 leafAt = snail.Home + new Vector2(0.05f, -0.06f) * snail.LeafLift;
            canvas.Sprite("lesson_leaf", leafAt, 0.2f, -15f - snail.LeafLift * 65f);
        }

        if (!IsFinished)
            canvas.Hand(Pointer, IsHolding);
    }

    /// <summary>Bekas gigitan: lingkaran gelap kecil di pinggir tanaman.</summary>
    private void DrawBites(LessonCanvas canvas)
    {
        using SolidBrush bite = new(Color.FromArgb(200, 70, 50, 30));
        for (int i = 0; i < _bites; i++)
        {
            PointF p = canvas.At(PlantCenter + new Vector2(MathF.Cos(i * 2.4f) * 0.2f, MathF.Sin(i * 2.4f) * 0.15f));
            canvas.G.FillEllipse(bite, p.X - 6, p.Y - 6, 12, 12);
        }
    }

    public sealed class Snail(Vector2 home, bool hidden)
    {
        public Vector2 Home { get; } = home;
        public Vector2 Position { get; set; } = home;
        public bool Hidden { get; } = hidden;
        public float LeafLift { get; set; }
        public float EatTimer { get; set; }
        public float Phase { get; set; } = home.X * 10f;
        public bool FacingRight { get; set; }
        public bool Gone { get; set; }

        public bool IsVisible => !Hidden || LeafLift > 0.6f || !OnPlant;
        public bool OnPlant => Vector2.Distance(Position, Home) < 0.05f;
    }
}
