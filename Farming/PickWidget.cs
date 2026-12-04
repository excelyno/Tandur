using System.Drawing.Imaging;

// =====================================================================
// SUMMARY — PickWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "petik yang benar, biarkan yang salah": terong ungu, cabai merah,
//   kale daun tua, atau daun berbintik jamur. Klik target salah = satu kesalahan; target benar
//   terbang ke keranjang. Posisi buah diacak supaya tiap panen berbeda.
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson, LessonCanvas, Tints, ColorMatrix,
//   HazardKind; dibuat oleh LessonWidget.Create ("Pick"); dipakai CropLessonState/CropLessonView
//   melalui tipe induk LessonWidget.
// Materi PBO: inheritance + override (3, 4), polymorphism (4), komposisi List<Target> + nested
//   class (6), pewarnaan matriks & gambar GDI+ (10), input klik (9).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Petik yang benar langsung dari tanamannya, biarkan yang salah:
///   terong  = petik yang ungu mengilap, biarkan yang pucat
///   cabai   = petik yang merah, biarkan yang hijau
///   kale    = petik daun tua di luar, biarkan daun muda di tengah
///   jamur   = potong daun berbintik putih, biarkan daun sehat (pakai tanaman pemain apa adanya)
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `PickWidget : LessonWidget` — turunan konkret; induk mengurus Update/Draw/efek.
// [MATERI 4 — Polymorphism] Widget disimpan sebagai LessonWidget di CropLessonState; Create() memilih PickWidget dari lessons.json.
public class PickWidget : LessonWidget
{
    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: PickWidget memiliki List<Target>; nested class Target (bawah) = data satu buah/daun.
    private readonly List<Target> _targets = new();
    private readonly string _backdrop;
    private readonly string _wrongShout;
    private int _picked;

    public PickWidget(CropLesson lesson) : base(lesson)
    {
        IsMold = lesson.PestKind == HazardKind.Mold;
        switch (lesson.CropId)
        {
            case "kale":
                _backdrop = "";
                _wrongShout = "Daun muda, biarkan tumbuh!";
                AddKaleLeaves();
                break;
            case "chili":
                _backdrop = "crop_chili_3";
                _wrongShout = "Masih hijau, biarkan dulu!";
                AddFruits("produce_chili", 0.13f, Tints.Unripe);
                break;
            case "eggplant":
                _backdrop = "crop_eggplant_3";
                _wrongShout = "Masih pucat, tunggu dulu!";
                AddFruits("produce_eggplant", 0.15f, Tints.Pale);
                break;
            default:   // jamur
                _backdrop = "";
                _wrongShout = "Daun sehat, jangan dipotong!";
                AddMoldyLeaves();
                break;
        }
    }

    public bool IsMold { get; }
    public IReadOnlyList<Target> Targets => _targets;

    public override int Done => _picked;
    public override int Needed => Math.Max(1, _targets.Count(t => t.Good));

    public override string Hint => IsMold
        ? "Klik daun yang berbintik putih untuk memotongnya"
        : "Klik yang sudah siap dipetik. Yang belum, biarkan";

    private static readonly Vector2[] FruitSpots =
    {
        new(0.38f, 0.40f), new(0.61f, 0.36f), new(0.52f, 0.55f), new(0.30f, 0.54f), new(0.70f, 0.52f)
    };

    /// <summary>3 buah matang + 2 muda, posisinya diacak supaya tiap panen berbeda.</summary>
    private void AddFruits(string sprite, float size, ColorMatrix unripe)
    {
        Vector2[] spots = FruitSpots.OrderBy(_ => Random.Shared.Next()).ToArray();
        for (int i = 0; i < spots.Length; i++)
        {
            bool ripe = i < 3;
            _targets.Add(new Target(spots[i], ripe, ripe ? size : size * 0.8f, 0f, sprite, ripe ? null : unripe));
        }
    }

    /// <summary>Kale: 4 daun tua melebar di luar (petik), 2 daun muda tegak di tengah (biarkan).</summary>
    private void AddKaleLeaves()
    {
        _targets.Add(new Target(new Vector2(0.25f, 0.50f), true, 0.19f, -60f, "produce_kale", null));
        _targets.Add(new Target(new Vector2(0.33f, 0.36f), true, 0.18f, -35f, "produce_kale", null));
        _targets.Add(new Target(new Vector2(0.67f, 0.36f), true, 0.18f, 35f, "produce_kale", null));
        _targets.Add(new Target(new Vector2(0.75f, 0.50f), true, 0.19f, 60f, "produce_kale", null));
        _targets.Add(new Target(new Vector2(0.45f, 0.40f), false, 0.13f, -10f, "produce_kale", Tints.Pale));
        _targets.Add(new Target(new Vector2(0.56f, 0.40f), false, 0.13f, 10f, "produce_kale", Tints.Pale));
    }

    /// <summary>Jamur: 3 daun berbintik (potong), 2 daun sehat (biarkan), di atas tanaman pemain.</summary>
    private void AddMoldyLeaves()
    {
        Vector2[] spots = { new(0.34f, 0.36f), new(0.63f, 0.32f), new(0.40f, 0.53f), new(0.66f, 0.50f), new(0.52f, 0.22f) };
        spots = spots.OrderBy(_ => Random.Shared.Next()).ToArray();
        for (int i = 0; i < spots.Length; i++)
            _targets.Add(new Target(spots[i], i < 3, 0.15f, (i - 2) * 20f, "lesson_leaf", null));
    }

    public Target? TargetAt(Vector2 pointer) =>
        _targets.Where(t => !t.Gone && Vector2.Distance(t.Position, pointer) < t.Size * 0.55f)
                .OrderBy(t => Vector2.Distance(t.Position, pointer))
                .FirstOrDefault();

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() mengisi slot abstrak induk: klik (input.Pressed) dicek terhadap TargetAt(); benar → FlyToBasket+AddSuccess, salah → AddMistake.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        foreach (Target t in _targets)
            t.Wobble = Math.Max(0, t.Wobble - deltaSeconds);

        if (!input.Pressed || TargetAt(input.Pointer) is not { } target)
            return;

        if (!target.Good)
        {
            target.Wobble = 0.4f;
            AddMistake(_wrongShout);
            return;
        }

        target.Gone = true;
        _picked++;
        FlyToBasket(target.Sprite, target.Position, target.Size);
        Burst(target.Position, IsMold ? Color.FromArgb(240, 240, 235) : Color.FromArgb(120, 190, 80), 6);
        AddSuccess(_picked >= Needed ? (IsMold ? "Bersih dari jamur!" : "Panen beres!") : null);
        if (_picked >= Needed)
            Finish();
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene memakai GDI+ (DrawEllipse/DrawLine/SolidBrush/Pen) lewat LessonCanvas; hover diberi cincin putus-putus.
    protected override void DrawScene(LessonCanvas canvas)
    {
        if (IsMold)
            canvas.Plant(canvas.PlantSprite, 0.66f);
        else if (_backdrop.Length > 0)
            canvas.Plant(_backdrop, 0.66f);
        else
            DrawKaleStem(canvas);

        Target? hover = IsFinished ? null : TargetAt(Pointer);
        foreach (Target t in _targets)
        {
            if (t.Gone)
                continue;
            float wobble = t.Wobble > 0 ? MathF.Sin(t.Wobble * 50f) * 12f : 0f;
            float sway = MathF.Sin(canvas.Seconds * 1.7f + t.Position.X * 6f) * 2f;
            float size = t == hover ? t.Size * 1.1f : t.Size;
            if (t.Tint != null)
                canvas.TintedSprite(t.Sprite, t.Position, size, t.Tint, t.Degrees + wobble + sway);
            else
                canvas.Sprite(t.Sprite, t.Position, size, t.Degrees + wobble + sway);
            if (IsMold && t.Good)
                DrawMoldSpots(canvas, t);
        }

        if (hover != null)
        {
            PointF c = canvas.At(hover.Position);
            float r = canvas.Px(hover.Size * 0.62f);
            using Pen ring = new(Color.FromArgb(200, 255, 250, 220), 2f) { DashStyle = DashStyle.Dot };
            canvas.G.DrawEllipse(ring, c.X - r, c.Y - r, r * 2, r * 2);
        }

        if (!IsFinished)
            canvas.Hand(Pointer, false);
    }

    private static void DrawKaleStem(LessonCanvas canvas)
    {
        PointF bottom = canvas.At(new Vector2(0.5f, LessonCanvas.GroundY + 0.01f));
        PointF top = canvas.At(new Vector2(0.5f, 0.42f));
        using Pen stem = new(Color.FromArgb(110, 160, 120), canvas.Px(0.05f));
        canvas.G.DrawLine(stem, bottom, top);
    }

    /// <summary>Bintik jamur putih di daun (dipatok ke posisi daun supaya ikut bergoyang kira-kira).</summary>
    private static void DrawMoldSpots(LessonCanvas canvas, Target t)
    {
        using SolidBrush spot = new(Color.FromArgb(235, 245, 245, 240));
        foreach (Vector2 o in new[] { new Vector2(-0.025f, -0.02f), new Vector2(0.02f, -0.005f), new Vector2(-0.005f, 0.025f), new Vector2(0.03f, 0.03f) })
        {
            PointF p = canvas.At(t.Position + o);
            canvas.G.FillEllipse(spot, p.X - 4, p.Y - 4, 8, 8);
        }
    }

    public sealed class Target(Vector2 position, bool good, float size, float degrees, string sprite, ColorMatrix? tint)
    {
        public Vector2 Position { get; } = position;
        public bool Good { get; } = good;
        public float Size { get; } = size;
        public float Degrees { get; } = degrees;
        public string Sprite { get; } = sprite;
        public ColorMatrix? Tint { get; } = tint;
        public bool Gone { get; set; }
        public float Wobble { get; set; }
    }
}
