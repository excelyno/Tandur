// =====================================================================
// SUMMARY — LessonWidget.cs
// Jenis: abstract class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Induk abstrak + TEMPLATE METHOD untuk semua minigame. Update()/Draw() milik
//   induk (kedipan, pesan pendek, efek buah terbang & serpihan); turunan hanya mengisi Play() dan
//   DrawScene(). Tidak ada kalah total: salah berkali-kali tetap selesai dengan 1 bintang.
//   Create() memetakan enum ke kelas widget konkret.
// Ketergantungan: memakai CropLesson, LessonCanvas, Ease (Animation/), Vector2, GDI+; dipakai oleh
//   Core/States/CropLessonState.cs, UI/CropLessonView.cs, dan ketujuh kelas *Widget.cs.
// Materi PBO: abstract class/member (7), inheritance & override (3, 4), template method (4),
//   polymorphism via factory switch (4), enkapsulasi state (5), komposisi List<Flyer/Bit> (6),
//   nested class, callback Action<bool>.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library; 10 Windform Pt 2.
// =====================================================================
namespace FarmGame.Farming;

/// <summary>
/// Kelas induk semua minigame bercocok tanam (ABSTRAKSI + TEMPLATE METHOD).
///
/// Update() dan Draw() milik induk: mengurus kedipan, pesan pendek, dan efek (buah terbang ke keranjang,
/// serpihan tanah). Turunan hanya mengisi dua bagian yang berbeda-beda:
///   Play()      = aturan gerakannya (cabut, potong, gosok, ...)
///   DrawScene() = gambar tanamannya.
///
/// Aturan untuk anak-anak: TIDAK ADA kalah total. Salah beberapa kali = tetap selesai dengan 1 bintang.
/// </summary>
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract class`: tidak bisa di-new; hanya turunan konkret yang dibuat (LessonWidget.Create). Anggota abstract wajib di-override.
// [MATERI 4 — Polymorphism] CropLessonState menyimpan LessonWidget (bukan PullWidget/CutWidget), jadi Update/Draw dipilih sesuai objek aslinya saat runtime.
public abstract class LessonWidget
{
    // Semua state efek (Flyer/Bit/timer/suara) private; enkapsulasi: turunan hanya lewat method protected di bawah (lihat MATERI 5 di bawah).
    private const float ShoutSeconds = 1.6f;
    private const float FlySeconds = 0.55f;

    private readonly List<Flyer> _flyers = new();
    private readonly List<Bit> _bits = new();
    private float _shoutTimer;

    protected LessonWidget(CropLesson lesson)
    {
        Lesson = lesson;
    }

    public CropLesson Lesson { get; }

    public bool IsFinished { get; private set; }

    /// <summary>1..3 bintang, mengikuti jumlah kesalahan.</summary>
    public int Stars { get; private set; } = 1;

    public int Mistakes { get; private set; }

    public int MaxMistakes => Math.Max(1, Lesson.WrongAllowed);

    /// <summary>Kedipan hijau/merah setelah berhasil/salah (detik).</summary>
    public float Flash { get; private set; }

    public bool LastSuccess { get; private set; }

    /// <summary>Pesan pendek di atas adegan ("Goyang dulu!"). Null = tidak ada.</summary>
    public string? Shout => _shoutTimer > 0 ? _shout : null;
    private string? _shout;

    /// <summary>Sudah berapa yang berhasil, dari berapa (titik kemajuan di bawah adegan).</summary>
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract Done` tidak punya implementasi: WAJIB di-override tiap turunan (mis. CutWidget → _cuts).
    public abstract int Done { get; }
    // [MATERI 4 — Polymorphism] `virtual` menyediakan nilai default; turunan boleh meng-override (PullWidget Needed = 1, dll.).
    public virtual int Needed => Math.Max(1, Lesson.Count);

    /// <summary>Petunjuk tombol di bawah layar.</summary>
    public abstract string Hint { get; }

    /// <summary>Keranjang hasil digambar di adegan? (Usir burung tidak memakai keranjang.)</summary>
    public virtual bool ShowsBasket => true;

    /// <summary>Dipanggil setiap berhasil/salah supaya state bisa memutar suara & menggetarkan layar.</summary>
    public Action<bool>? OnFeedback;

    // ---------- Template method ----------

    /// <summary>Posisi pointer terakhir (ruang papan), untuk menggambar tangan/alat.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: induk yang menulis dari LessonInput; turunan hanya membaca lewat properti.
    public Vector2 Pointer { get; private set; } = new(0.5f, 0.5f);
    public bool PointerHeld { get; private set; }

    // TEMPLATE METHOD: urutan di induk tetap — simpan input → kurangi timer → efek → animasi → Play().
    // [MATERI 4 — Polymorphism] `Play()` dipanggil lewat referensi induk; implementasi turunan yang jalan. Setelah Finish(), Play tidak dipanggil lagi tapi animasi tetap berjalan.
    public void Update(float deltaSeconds, LessonInput input)
    {
        Pointer = input.Pointer;
        PointerHeld = input.Held;
        Flash = Math.Max(0, Flash - deltaSeconds);
        _shoutTimer = Math.Max(0, _shoutTimer - deltaSeconds);
        UpdateEffects(deltaSeconds);
        Animate(deltaSeconds);

        if (!IsFinished)
            Play(deltaSeconds, input);
    }

    /// <summary>Animasi yang tetap jalan walau minigame sudah selesai (buah terguling, jejak pisau).</summary>
    protected virtual void Animate(float deltaSeconds)
    {
    }

    public void Draw(LessonCanvas canvas)
    {
        DrawScene(canvas);
        DrawEffects(canvas);
    }

    /// <summary>Aturan gerakan minigame ini. Hanya dipanggil selama belum selesai.</summary>
    // Dua SLOT ini: Play() diisi aturan gerak (cabut/potong/...), DrawScene() diisi gambar tanaman.
    protected abstract void Play(float deltaSeconds, LessonInput input);

    /// <summary>Gambar tanaman & benda minigame ini.</summary>
    // Draw() memanggil DrawScene() lebih dulu, baru DrawEffects() — efek selalu di atas adegan.
    protected abstract void DrawScene(LessonCanvas canvas);

    // ---------- Untuk turunan ----------

    // Aturan bintang: 0 salah = 3, 1 salah = 2, 2+ = 1. Tidak ada 0 bintang / kalah total.
    protected void Finish()
    {
        IsFinished = true;
        Stars = Mistakes <= 0 ? 3 : Mistakes == 1 ? 2 : 1;
    }

    protected void AddSuccess(string? shout = null)
    {
        LastSuccess = true;
        Flash = 0.3f;
        if (shout != null)
            Say(shout);
        OnFeedback?.Invoke(true);
    }

    // Salah tetapi TIDAK kalah: hanya mengurangi bintang. Batas MaxMistakes+1 memaksa Finish dengan 1 bintang.
    protected void AddMistake(string shout)
    {
        Mistakes++;
        LastSuccess = false;
        Flash = 0.3f;
        Say(shout);
        OnFeedback?.Invoke(false);
        if (Mistakes >= MaxMistakes + 1)
            Finish();   // sudah terlalu banyak salah: tetap selesai, tapi 1 bintang
    }

    /// <summary>Tampilkan pesan pendek tanpa menghitung salah (petunjuk).</summary>
    protected void Say(string shout)
    {
        _shout = shout;
        _shoutTimer = ShoutSeconds;
    }

    /// <summary>Hasil panen melompat melengkung ke keranjang.</summary>
    protected void FlyToBasket(string sprite, Vector2 from, float size) =>
        _flyers.Add(new Flyer(sprite, from, LessonCanvas.BasketSpot, size));

    /// <summary>Semburan serpihan kecil (tanah, daun, jus tomat).</summary>
    protected void Burst(Vector2 at, Color color, int count = 10)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Shared.NextSingle() * MathF.Tau;
            float speed = 0.25f + Random.Shared.NextSingle() * 0.45f;
            _bits.Add(new Bit(at, new Vector2(MathF.Cos(angle), MathF.Sin(angle) - 0.8f) * speed, color));
        }
    }

    /// <summary>Selisih sudut terpendek (-π..π): dipakai gerakan memutar.</summary>
    protected static float AngleDelta(float from, float to)
    {
        float d = to - from;
        while (d > MathF.PI) d -= MathF.Tau;
        while (d < -MathF.PI) d += MathF.Tau;
        return d;
    }

    // ---------- Efek bersama ----------

    private void UpdateEffects(float deltaSeconds)
    {
        foreach (Flyer flyer in _flyers)
            flyer.Age += deltaSeconds / FlySeconds;
        _flyers.RemoveAll(flyer => flyer.Age >= 1f);

        foreach (Bit bit in _bits)
        {
            bit.Velocity += new Vector2(0, 2.2f) * deltaSeconds;   // gravitasi
            bit.Position += bit.Velocity * deltaSeconds;
            bit.Life -= deltaSeconds;
        }
        _bits.RemoveAll(bit => bit.Life <= 0);
    }

    private void DrawEffects(LessonCanvas canvas)
    {
        foreach (Bit bit in _bits)
        {
            PointF p = canvas.At(bit.Position);
            int alpha = (int)(255 * Math.Clamp(bit.Life / 0.3f, 0f, 1f));
            using SolidBrush brush = new(Color.FromArgb(alpha, bit.Color));
            canvas.G.FillRectangle(brush, p.X - 3, p.Y - 3, 6, 6);   // kotak = gaya piksel
        }

        foreach (Flyer flyer in _flyers)
        {
            float t = Ease.OutCubic(flyer.Age);
            Vector2 p = Vector2.Lerp(flyer.From, flyer.To, t);
            p.Y -= MathF.Sin(t * MathF.PI) * 0.22f;                     // lengkung ke atas
            float size = flyer.Size * (1f - 0.45f * t);
            canvas.Sprite(flyer.Sprite, p, size, t * 260f);
        }
    }

    private sealed class Flyer(string sprite, Vector2 from, Vector2 to, float size)
    {
        public string Sprite { get; } = sprite;
        public Vector2 From { get; } = from;
        public Vector2 To { get; } = to;
        public float Size { get; } = size;
        public float Age { get; set; }
    }

    private sealed class Bit(Vector2 position, Vector2 velocity, Color color)
    {
        public Vector2 Position { get; set; } = position;
        public Vector2 Velocity { get; set; } = velocity;
        public Color Color { get; } = color;
        public float Life { get; set; } = 0.6f;
    }

    // Static factory: switch-expression memilih kelas konkret dari enum di lessons.json; pemanggil tetap memegang LessonWidget.
    /// <summary>POLIMORFISME: satu nilai di lessons.json -> satu kelas turunan.</summary>
    public static LessonWidget Create(CropLesson lesson) => lesson.Kind switch
    {
        LessonWidgetKind.Pull => new PullWidget(lesson),
        LessonWidgetKind.Cut => new CutWidget(lesson),
        LessonWidgetKind.Twist => new TwistWidget(lesson),
        LessonWidgetKind.Scrub => new ScrubWidget(lesson),
        LessonWidgetKind.Snail => new SnailWidget(lesson),
        LessonWidgetKind.Shoo => new ShooWidget(lesson),
        _ => new PickWidget(lesson)
    };
}
