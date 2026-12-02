using System.Numerics;
using FarmGame.Data;
using FarmGame.Farming;

namespace FarmGame.Tests;

/// <summary>Tes logika minigame bercocok tanam: gerakan yang benar selesai, gerakan kasar = salah.</summary>
public class LessonWidgetTests
{
    private const float Frame = 1f / 60f;

    private static CropLesson Lesson(string widget, string cropId = "", string pest = "", int count = 1, bool pullDown = false) =>
        new() { Id = "test", Widget = widget, CropId = cropId, Pest = pest, Count = count, PullDown = pullDown, WrongAllowed = 2 };

    private static void Step(LessonWidget widget, Vector2 pointer, bool held, bool pressed = false) =>
        widget.Update(Frame, new LessonInput(pointer, held, pressed));

    [Fact]
    public void Pull_YankingHardSoil_TearsLeaves()
    {
        var widget = new PullWidget(Lesson("Pull", "parsnip"));
        Vector2 grab = widget.GrabPoint;
        Step(widget, grab, held: true, pressed: true);
        for (int i = 1; i <= 20; i++)
            Step(widget, grab - new Vector2(0, 0.02f * i), held: true);

        Assert.Equal(1, widget.Mistakes);
        Assert.False(widget.IsFinished);
    }

    [Fact]
    public void Pull_WiggleThenPull_Uproots()
    {
        var widget = new PullWidget(Lesson("Pull", "parsnip"));
        Vector2 p = widget.GrabPoint;
        Step(widget, p, held: true, pressed: true);
        for (int i = 0; i < 30; i++)   // goyang kiri-kanan
        {
            p.X += (i / 5 % 2 == 0 ? 0.02f : -0.02f);
            Step(widget, p, held: true);
        }
        Assert.Equal(1f, widget.Looseness);

        for (int i = 0; i < 200 && !widget.IsFinished; i++)
        {
            p.Y = Math.Max(p.Y - 0.01f, widget.GrabPoint.Y - 0.12f);
            Step(widget, p, held: true);
        }
        Assert.True(widget.IsFinished);
        Assert.Equal(3, widget.Stars);
    }

    [Fact]
    public void Cut_SwipeThroughStemBand_Finishes()
    {
        var widget = new CutWidget(Lesson("Cut", "cauliflower"));
        float y = (widget.BandTop + widget.BandBottom) / 2f;
        for (float x = 0.3f; x <= 0.7f; x += 0.05f)
            Step(widget, new Vector2(x, y), held: true);
        Assert.True(widget.IsFinished);
    }

    [Fact]
    public void Cut_SwipeThroughHead_IsMistake()
    {
        var widget = new CutWidget(Lesson("Cut", "cauliflower"));
        for (float x = 0.3f; x <= 0.7f; x += 0.05f)
            Step(widget, new Vector2(x, LessonCanvas.GroundY - 0.25f), held: true);
        Assert.Equal(1, widget.Mistakes);
        Assert.False(widget.IsFinished);
    }

    [Fact]
    public void Twist_SlowCircle_PicksFruit_FastCircle_Bursts()
    {
        var slow = new TwistWidget(Lesson("Twist", "tomato", count: 3));
        Vector2 fruit = slow.Fruits[0].Position;
        Step(slow, fruit, held: true, pressed: true);
        for (int i = 0; i <= 130; i++)
        {
            float a = i * MathF.Tau / 120f;
            Step(slow, fruit + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.05f, held: true);
        }
        Assert.True(slow.Fruits[0].Gone);
        Assert.Equal(0, slow.Mistakes);

        var fast = new TwistWidget(Lesson("Twist", "tomato", count: 3));
        Step(fast, fruit, held: true, pressed: true);
        for (int i = 0; i <= 20; i++)
        {
            float a = i * MathF.Tau / 8f;
            Step(fast, fruit + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.05f, held: true);
        }
        Assert.Equal(1, fast.Mistakes);
        Assert.False(fast.Fruits[0].Gone);
    }

    [Fact]
    public void Pick_WrongTargetIsMistake_AllGoodFinishes()
    {
        var widget = new PickWidget(Lesson("Pick", "eggplant"));
        PickWidget.Target bad = widget.Targets.First(t => !t.Good);
        Step(widget, bad.Position, held: true, pressed: true);
        Assert.Equal(1, widget.Mistakes);

        foreach (PickWidget.Target good in widget.Targets.Where(t => t.Good).ToList())
        {
            Step(widget, good.Position, held: false);
            Step(widget, good.Position, held: true, pressed: true);
        }
        Assert.True(widget.IsFinished);
        Assert.Equal(2, widget.Stars);
    }

    [Fact]
    public void Scrub_GentleRubClears_FranticRubIsMistake()
    {
        var gentle = new ScrubWidget(Lesson("Scrub", "potato"));
        Vector2 spot = gentle.Spots[0].Position;
        for (int i = 0; i < 200 && gentle.Spots[0].Dirt > 0; i++)
            Step(gentle, spot + new Vector2(i % 10 < 5 ? 0.01f * (i % 5) : 0.05f - 0.01f * (i % 5), 0), held: true);
        Assert.Equal(0f, gentle.Spots[0].Dirt);
        Assert.Equal(0, gentle.Mistakes);

        var rough = new ScrubWidget(Lesson("Scrub", "potato"));
        for (int i = 0; i < 20; i++)
            Step(rough, spot + new Vector2(i % 2 == 0 ? -0.05f : 0.05f, 0), held: true);
        Assert.True(rough.Mistakes >= 1);
    }

    [Fact]
    public void Shoo_CrowReachingPlantIsMistake_ClickScaresIt()
    {
        var ignored = new ShooWidget(Lesson("Shoo", pest: "crow", count: 5));
        for (int i = 0; i < 60 * 6; i++)
            Step(ignored, new Vector2(0.5f, 0.95f), held: false);
        Assert.True(ignored.Mistakes >= 1);

        var guarded = new ShooWidget(Lesson("Shoo", pest: "crow", count: 5));
        for (int i = 0; i < 60 && guarded.Crows.Count == 0; i++)
            Step(guarded, new Vector2(0.5f, 0.95f), held: false);
        Step(guarded, guarded.Crows[0].Position, held: true, pressed: true);
        Assert.Equal(1, guarded.Done);
    }

    [Fact]
    public void Snail_DraggedIntoBucket_IsCollected()
    {
        var widget = new SnailWidget(Lesson("Snail", pest: "snail"));
        SnailWidget.Snail visible = widget.Snails.First(s => !s.Hidden);
        Step(widget, visible.Home, held: true, pressed: true);
        Assert.True(widget.IsHolding);

        for (int i = 1; i <= 10; i++)
            Step(widget, Vector2.Lerp(visible.Home, LessonCanvas.BasketSpot, i / 10f), held: true);
        Step(widget, LessonCanvas.BasketSpot, held: false);

        Assert.True(visible.Gone);
        Assert.Equal(1, widget.Done);
    }

    [Fact]
    public void LessonsJson_CoversEveryCropAndPest()
    {
        string data = FindDataFolder();
        var crops = new CropDatabase(Path.Combine(data, "crops.json"));
        var lessons = new LessonDatabase(Path.Combine(data, "lessons.json"), crops);

        foreach (CropData crop in crops.All)
        {
            Assert.NotNull(lessons.ForCrop(crop.Id));
            if (crop.Hazard != HazardKind.None)
                Assert.NotNull(lessons.ForPest(crop.Hazard));
        }
        Assert.All(lessons.All, lesson => LessonWidget.Create(lesson));
    }

    private static string FindDataFolder()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "Content", "Data");
            if (File.Exists(Path.Combine(candidate, "lessons.json")))
                return candidate;
        }
        throw new DirectoryNotFoundException("Content/Data tidak ditemukan");
    }
}
