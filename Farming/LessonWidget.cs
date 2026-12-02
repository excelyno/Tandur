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
public abstract class LessonWidget
{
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
    public abstract int Done { get; }
    public virtual int Needed => Math.Max(1, Lesson.Count);

    /// <summary>Petunjuk tombol di bawah layar.</summary>
    public abstract string Hint { get; }

    /// <summary>Keranjang hasil digambar di adegan? (Usir burung tidak memakai keranjang.)</summary>
    public virtual bool ShowsBasket => true;

    /// <summary>Dipanggil setiap berhasil/salah supaya state bisa memutar suara & menggetarkan layar.</summary>
    public Action<bool>? OnFeedback;

    // ---------- Template method ----------

    /// <summary>Posisi pointer terakhir (ruang papan), untuk menggambar tangan/alat.</summary>
    public Vector2 Pointer { get; private set; } = new(0.5f, 0.5f);
    public bool PointerHeld { get; private set; }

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
    protected abstract void Play(float deltaSeconds, LessonInput input);

    /// <summary>Gambar tanaman & benda minigame ini.</summary>
    protected abstract void DrawScene(LessonCanvas canvas);

    // ---------- Untuk turunan ----------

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
