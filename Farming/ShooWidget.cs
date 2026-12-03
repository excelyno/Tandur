// =====================================================================
// SUMMARY — ShooWidget.cs
// Jenis: class turunan LessonWidget (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Minigame "usir burung": burung datang bergantian dari kiri/kanan menuju tanaman.
//   Klik sebelum sampai = berhasil; kalau sempat mematuk = salah. Menimpa ShowsBasket jadi false
//   karena tidak ada hasil yang masuk keranjang.
// Ketergantungan: mewarisi LessonWidget.cs; memakai CropLesson, LessonCanvas, Vector2, Random.Shared,
//   GDI+; dibuat oleh LessonWidget.Create ("Shoo") untuk hama crow; dipakai CropLessonState dan
//   CropLessonView melalui tipe induk LessonWidget.
// Materi PBO: inheritance + override (3, 4), polymorphism (4), state machine per burung dengan enum
//   nested Coming/Pecking/Fleeing (5), komposisi List<Crow> (6), klik mouse (9), gambar GDI+ (10).
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Usir burung: burung terbang dari kiri/kanan menuju tanaman pemain. Klik burungnya sebelum sampai.
/// Burung yang sempat mematuk = salah. Pelajarannya: tanaman perlu dijaga (orang-orangan sawah, jaring).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] `ShooWidget : LessonWidget` — memakai Update/Draw/efek induk.
// [MATERI 4 — Polymorphism] Dibuat oleh LessonWidget.Create("Shoo") untuk hama crow; dipanggil lewat tipe LessonWidget.
public class ShooWidget : LessonWidget
{
    public const float HitRadius = 0.08f;
    public const float SpawnSeconds = 1.5f;
    public const float PeckSeconds = 0.6f;
    private const int MaxFlying = 2;
    public static readonly Vector2 Target = new(0.5f, 0.40f);

    private readonly List<Crow> _crows = new();
    private float _spawnTimer = 0.4f;
    private int _spawned;
    private int _scared;
    private bool _fromLeft = Random.Shared.Next(2) == 0;

    public ShooWidget(CropLesson lesson) : base(lesson)
    {
    }

    // [MATERI 6 — Association, Composition, dan Aggregation] KOMPOSISI: ShooWidget memiliki List<Crow>; nested class Crow+CrowState menyimpan state tiap burung.
    public IReadOnlyList<Crow> Crows => _crows;
    // [MATERI 4 — Polymorphism] `override`: Done, ShowsBasket, Hint disesuaikan — ShooWidget menimpa ShowsBasket jadi false (tidak ada hasil panen).
    public override int Done => _scared;
    public override bool ShowsBasket => false;
    public override string Hint => "Klik burungnya sebelum sampai ke tanaman!";

    // [MATERI 7 — Abstract Class, Interface, dan Class Library] Play() = aturan gerakan ShooWidget: spawn burung, cek klik (TryScare), lalu jalankan state machine tiap burung.
    protected override void Play(float deltaSeconds, LessonInput input)
    {
        _spawnTimer -= deltaSeconds;
        int coming = _crows.Count(c => c.State == CrowState.Coming || c.State == CrowState.Pecking);
        if (_spawnTimer <= 0 && coming < MaxFlying && _scared + coming < Needed)
        {
            _spawnTimer = SpawnSeconds;
            Spawn();
        }

        if (input.Pressed)
            TryScare(input.Pointer);

        foreach (Crow crow in _crows.ToList())
        {
            UpdateCrow(crow, deltaSeconds);
            if (IsFinished)
                return;
        }
        _crows.RemoveAll(c => c.State == CrowState.Fleeing && (c.Position.X < -0.2f || c.Position.X > 1.2f || c.Position.Y < -0.2f));
    }

    private void Spawn()
    {
        _fromLeft = !_fromLeft;   // bergantian kiri-kanan supaya anak menoleh
        float y = 0.12f + Random.Shared.NextSingle() * 0.3f;
        var start = new Vector2(_fromLeft ? -0.08f : 1.08f, y);
        float speed = 0.17f + 0.015f * _spawned;   // makin lama makin cepat sedikit
        _spawned++;
        _crows.Add(new Crow(start, Vector2.Normalize(Target - start) * speed));
    }

    private void TryScare(Vector2 pointer)
    {
        Crow? hit = _crows.Where(c => c.State != CrowState.Fleeing && Vector2.Distance(c.Position, pointer) < HitRadius)
                          .OrderBy(c => Vector2.Distance(c.Position, pointer))
                          .FirstOrDefault();
        if (hit == null)
            return;

        Flee(hit);
        _scared++;
        Burst(hit.Position, Color.FromArgb(60, 60, 75), 8);
        AddSuccess(_scared >= Needed ? "Ladang aman!" : "Hus! Pergi sana!");
        if (_scared >= Needed)
            Finish();
    }

    private void UpdateCrow(Crow crow, float deltaSeconds)
    {
        crow.Timer += deltaSeconds;
        switch (crow.State)
        {
            case CrowState.Coming:
                crow.Position += crow.Velocity * deltaSeconds;
                if (Vector2.Distance(crow.Position, Target) < 0.06f)
                {
                    crow.State = CrowState.Pecking;
                    crow.Timer = 0;
                }
                break;
            case CrowState.Pecking:
                if (crow.Timer >= PeckSeconds)
                {
                    Flee(crow);
                    Burst(Target, Color.FromArgb(240, 200, 60), 6);
                    AddMistake("Jagungnya dipatuk burung!");
                }
                break;
            case CrowState.Fleeing:
                crow.Position += crow.Velocity * deltaSeconds;
                break;
        }
    }

    private static void Flee(Crow crow)
    {
        crow.State = CrowState.Fleeing;
        crow.Timer = 0;
        float away = crow.Position.X < Target.X ? -1f : 1f;
        crow.Velocity = new Vector2(away * 0.9f, -0.7f);
    }

    // [MATERI 10 — Windform Pt 2.] DrawScene: sprite burung + label "!" (GDI+ DrawString lewat canvas.Label) + tangan di pointer.
    protected override void DrawScene(LessonCanvas canvas)
    {
        canvas.Plant(canvas.PlantSprite, 0.66f);

        foreach (Crow crow in _crows)
        {
            bool flap = crow.State == CrowState.Fleeing ? (int)(crow.Timer * 16f) % 2 == 0 : (int)(crow.Timer * 6f) % 2 == 0;
            float bob = flap ? -0.008f : 0.008f;
            float degrees = crow.State == CrowState.Pecking ? MathF.Sin(crow.Timer * 30f) * 20f : 0f;
            bool facingLeft = crow.Velocity.X < 0;
            canvas.Sprite("pest_crow", crow.Position + new Vector2(0, bob), 0.14f, degrees, flap ? 0.85f : 1f, flipX: facingLeft);

            // Tanda bahaya kalau burung sudah dekat
            if (crow.State == CrowState.Coming && Vector2.Distance(crow.Position, Target) < 0.2f)
                canvas.Label("!", crow.Position + new Vector2(0, -0.08f), Color.FromArgb(255, 230, 80));
        }

        if (!IsFinished)
            canvas.Hand(Pointer, PointerHeld);
    }

    public enum CrowState { Coming, Pecking, Fleeing }

    public sealed class Crow(Vector2 position, Vector2 velocity)
    {
        public Vector2 Position { get; set; } = position;
        public Vector2 Velocity { get; set; } = velocity;
        public CrowState State { get; set; }
        public float Timer { get; set; }
    }
}
