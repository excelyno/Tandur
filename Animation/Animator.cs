// =====================================================================
// SUMMARY — Animator.cs (satu file berisi 2 class: Pose dan Animator)
// Jenis: class Pose (wadah data) + class Animator (pemutar animasi) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: menggabungkan efek semua Tween yang sedang berjalan pada satu benda menjadi satu Pose
//   (skala, geser ke atas, miring), lalu menggambar sprite sesuai pose itu ke layar.
// Ketergantungan: memakai Tween (Animation/Tween.cs) dan IAssetProvider (Interfaces/); dimiliki (komposisi
//   has-a) oleh Player (Body), tanaman (HoeDirt), kartu ikan, dsb. — satu Animator per benda.
// Materi PBO: komposisi (has-a), polymorphism (Tween.ApplyTo — konsep penuh di Animation/Tween.cs),
//   encapsulation, transformasi GDI+ (Translate/Rotate/Scale), koleksi List + lambda (RemoveAll).
// =====================================================================

namespace FarmGame.Animation;

/// <summary>Bentuk gambar di frame ini: skala, geser ke atas, miring. 1/0/0 = normal.</summary>
// Pose = "kertas kerja" hasil animasi satu benda untuk frame ini: berapa besar (ScaleX/Y), digeser naik
// berapa (OffsetY), dimiringkan berapa derajat (AngleDegrees). Kelas data sederhana (property get/set +
// Reset() ke nilai netral). Kenapa dipisah? Animator yang MENGHITUNG, Pose yang MENYIMPAN hasilnya —
// penggambar cukup membaca Pose tanpa tahu tween mana yang menyebabkannya.
public class Pose
{
    public float ScaleX { get; set; } = 1f;
    public float ScaleY { get; set; } = 1f;
    public float OffsetY { get; set; }
    public float AngleDegrees { get; set; }

    public void Reset()
    {
        ScaleX = 1f;
        ScaleY = 1f;
        OffsetY = 0f;
        AngleDegrees = 0f;
    }
}

/// <summary>
/// Pemutar animasi milik satu benda (KOMPOSISI: pemain, tanaman, kartu ikan punya Animator sendiri).
/// Beberapa tween boleh jalan bersamaan; efeknya digabung ke satu Pose.
/// </summary>
public class Animator
{
    private const float MinScale = 0.05f;

    // KOMPOSISI (has-a): Animator memiliki daftar Tween aktif. Beberapa tween boleh jalan BERSAMAAN — mis.
    // tanaman pop karena baru ditanam sambil bergoyang; semua efeknya digabung menjadi satu Pose.
    private readonly List<Tween> _tweens = new();

    /// <summary>Pose hasil gabungan semua tween. Dibaca saat menggambar.</summary>
    public Pose Pose { get; } = new();

    public bool IsPlaying => _tweens.Count > 0;

    public void Play(Tween tween) => _tweens.Add(tween);

    // Tiap frame: kosongkan pose (Reset) -> majukan tiap tween -> minta tween menambahkan efeknya ke Pose.
    // tween.ApplyTo() = POLIMORFISME: Animator tidak tahu (dan tidak peduli) jenis tween-nya; tiap tween
    // bereaksi dengan caranya sendiri. Konsep penuhnya: Animation/Tween.cs.
    public void Update(float deltaSeconds)
    {
        Pose.Reset();
        foreach (Tween tween in _tweens)
        {
            tween.Update(deltaSeconds);
            tween.ApplyTo(Pose);   // polimorfisme: tiap tween tahu efeknya sendiri
        }
        // Skala 0 atau negatif membuat GDI+ melempar error saat menggambar
        Pose.ScaleX = Math.Max(MinScale, Pose.ScaleX);
        Pose.ScaleY = Math.Max(MinScale, Pose.ScaleY);
        // RemoveAll dengan lambda (tween => tween.IsDone): buang sekaligus semua tween yang sudah selesai.
        _tweens.RemoveAll(tween => tween.IsDone);
    }

    /// <summary>
    /// Gambar sprite memakai pose sekarang. Titik putar/skala = tengah bawah (kaki / pangkal batang),
    /// jadi tanaman bergoyang dari tanah dan pemain gepeng ke lantai, bukan melayang.
    /// </summary>
    /// <param name="extraDegrees">miring tambahan di luar tween (mis. tertiup angin)</param>
    /// <param name="extraLift">naik tambahan di luar tween (mis. tanaman matang naik-turun)</param>
    public void Draw(Graphics g, IAssetProvider assets, string spriteKey, RectangleF bounds,
                     float extraDegrees = 0f, float extraLift = 0f)
    {
        float angle = Pose.AngleDegrees + extraDegrees;
        float lift = Pose.OffsetY - extraLift;
        bool isPlain = Pose.ScaleX == 1f && Pose.ScaleY == 1f && angle == 0f && lift == 0f;
        if (isPlain)
        {
            assets.DrawSprite(g, spriteKey, bounds);
            return;
        }

        // Transformasi GDI+ untuk memutar/menskalakan dengan PIVOT di tengah-bawah (kaki pemain / pangkal
        // batang) — itulah kenapa tanaman bergoyang dari tanah, bukan melayang:
        // 1) Translate: pindahkan titik nol koordinat ke pivot (+angkat); 2) Rotate: putar di titik nol baru;
        // 3) Scale: besarkan/kecilkan; 4) gambar sprite dengan koordinat "negatif" (relatif terhadap pivot);
        // 5) Restore: kembalikan kondisi kuas seperti semula supaya transformasi ini tidak menular ke gambar lain.
        GraphicsState saved = g.Save();
        g.TranslateTransform(bounds.X + bounds.Width / 2f, bounds.Bottom + lift);
        g.RotateTransform(angle);
        g.ScaleTransform(Pose.ScaleX, Pose.ScaleY);
        assets.DrawSprite(g, spriteKey, new RectangleF(-bounds.Width / 2f, -bounds.Height, bounds.Width, bounds.Height));
        g.Restore(saved);
    }
}
