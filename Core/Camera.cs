// =====================================================================
// SUMMARY — Camera.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "jendela" ke dunia. Menentukan bagian peta mana yang terlihat di layar: mengikuti
//   pemain dengan halus, dijaga tetap di dalam peta, bisa bergetar (efek guncangan), dan menyediakan
//   konversi koordinat world <-> layar.
// Ketergantungan: memakai GameConfig (ukuran view & skala) dan GameObject (target Follow/SnapTo);
//   dipakai oleh Game (Game.Camera), Renderer, Lighting, dan UI yang butuh mengubah posisi mouse ke dunia.
// Materi PBO: komposisi (dipakai-memakai antar kelas), encapsulation (property get-only),
//   KOORDINAT WORLD vs SCREEN & TRANSFORMASI KAMERA — konsep utama file ini, dijelaskan penuh di bawah;
//   ditambah interpolasi lerp (lanjutannya di Animation/Tween.cs), Vector2/RectangleF.
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   11 Model, View, Controller
// =====================================================================

namespace FarmGame.Core;

/// <summary>
/// Menentukan bagian dunia yang terlihat di layar.
/// Position = pojok kiri-atas pandangan (piksel logis).
/// </summary>
// KONSEP UTAMA — KOORDINAT WORLD vs KOORDINAT LAYAR & TRANSFORMASI KAMERA (dijelaskan penuh di sini):
// (1) DUA RUANG KOORDINAT. Dunia punya koordinat sendiri ("world"): origin di pojok kiri-atas peta, satuan
//     piksel LOGIS (1 tile = GameConfig.TileSize = 16 piksel logis; 1 piksel logis = Scale piksel layar).
//     Layar/back buffer juga punya koordinatnya ("screen"): origin di pojok kiri-atas layar, satuan piksel
//     perangkat. Dua sistem angka yang sama-sama (x, y) tapi tidak boleh dicampur begitu saja.
// (2) KAMERA = JENDELA. Peta jauh lebih besar dari layar. Camera.Position menyimpan LETAK pojok kiri-atas
//     "jendela" ini DI DALAM koordinat world; ukuran jendela = ViewWidth x ViewHeight (kotak ViewArea).
//     Menggeser Position = menggeser jendela ke sepanjang peta. Dunia tidak berpindah — yang berpindah hanya
//     bagian mana yang terlihat (persis menggulung gambar besar di layar kecil).
// (3) TRANSFORMASI (rumus konversinya):
//     world -> screen :  screen = (world - posisiKamera) * Scale
//       mengurangi posisi kamera membuat pojok kiri-atas jendela menjadi (0,0); dikali Scale membesarkan
//       piksel logis jadi piksel layar.
//     screen -> world :  world = screen / Scale + posisiKamera   (kebalikannya)
//     Rumus ini persis yang dipakai WorldToScreen() dan ScreenToWorld() di bawah.
// (4) KENAPA PERLU: semua objek disimpan dalam koordinat world dan TIDAK PERLU tahu kamera; saat menggambar,
//     renderer mengurangi DrawPosition (posisi kamera + getaran) sehingga hanya bagian yang terlihat yang
//     muncul di layar. Sebaliknya, posisi mouse (screen) bisa ditanya: "titik dunia apa di bawah kursor?"
//     Tanpa kamera, peta harus seukuran layar dan tidak ada dunia besar untuk dijelajahi.
// [MATERI 11 — Model, View, Controller] Camera adalah bagian View: menentukan bagian Model (dunia) yang terlihat di layar.
public class Camera
{
    // Position: pojok kiri-atas jendela, dalam koordinat WORLD. private set = hanya kamera sendiri yang boleh
    // mengubahnya; kode luar hanya "memesan" lewat Follow/SnapTo/ClampTo (encapsulation).
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: posisi kamera hanya bergerak lewat Follow/SnapTo yang sudah di-clamp.
    public Vector2 Position { get; private set; }
    // Ukuran jendela — ditetapkan sekali di constructor lalu tidak pernah berubah (get-only).
    public int ViewWidth { get; }
    public int ViewHeight { get; }

    // Kotak area yang sedang terlihat, dalam koordinat world. RectangleF = kotak bertipe float (versi float
    // dari Rectangle bawaan yang int) — cocok untuk posisi kamera yang bergerak halus.
    public RectangleF ViewArea => new(Position.X, Position.Y, ViewWidth, ViewHeight);

    // MVP 5: getaran layar (pohon tumbang). Hanya mengubah posisi GAMBAR, bukan posisi kamera sebenarnya.
    private static readonly Random ShakeRng = new();
    private float _shakeStrength;
    private float _shakeTimer;
    private float _shakeDuration;
    private Vector2 _shakeOffset;

    /// <summary>Pojok kiri-atas yang dipakai untuk menggambar (posisi + getaran), dibulatkan ke piksel.</summary>
    // MathF.Round: hasilnya dibulatkan ke bilangan bulat supaya pixel-art tidak tergambar di ANTARA dua piksel
    // (yang membuat gambar buram/bergaris halus).
    public Vector2 DrawPosition => new(MathF.Round(Position.X + _shakeOffset.X), MathF.Round(Position.Y + _shakeOffset.Y));

    /// <summary>Mulai bergetar. Getaran yang lebih kuat menimpa yang lebih lemah.</summary>
    public void Shake(float strength, float seconds)
    {
        if (strength < _shakeStrength && _shakeTimer > 0)
            return;
        _shakeStrength = strength;
        _shakeTimer = _shakeDuration = seconds;
    }

    /// <summary>Getaran mereda pelan-pelan sampai berhenti.</summary>
    public void UpdateShake(float deltaSeconds)
    {
        if (_shakeTimer <= 0)
        {
            _shakeOffset = Vector2.Zero;
            _shakeStrength = 0;
            return;
        }
        _shakeTimer -= deltaSeconds;
        float power = _shakeStrength * Math.Max(0, _shakeTimer / _shakeDuration);
        _shakeOffset = new Vector2((float)(ShakeRng.NextDouble() * 2 - 1) * power, (float)(ShakeRng.NextDouble() * 2 - 1) * power);
    }

    public Camera(int viewWidth, int viewHeight)
    {
        ViewWidth = viewWidth;
        ViewHeight = viewHeight;
    }

    /// <summary>Mengikuti target pelan-pelan (lerp) supaya gerakan kamera halus.</summary>
    // INI MEKANISME "KAMERA MENGIKUTI PLAYER" (dipanggil Game.UpdateCamera tiap frame):
    // - tujuan = posisi yang membuat pemain tepat di TENGAH jendela (Center - setengah ukuran view).
    // - t = "seberapa jauh melangkah kali ini" = kecepatan kamera * deltaSeconds, dibatasi maksimal 1 (100%).
    // - Vector2.Lerp(a, b, t) = INTERPOLASI linear: hasil = a + (b - a) * t — posisi lama ditarik SEBAGIAN ke
    //   arah tujuan. Karena t kecil (mis. 8 * 0,016 detik ≈ 0,13), kamera menyusul PELAN: gerak terasa halus,
    //   bukan menempel kaku di pemain. Lanjutan konsep interpolasi/easing: Animation/Tween.cs.
    //   Kalau langsung Position = tujuan (tanpa lerp), kamera "menetel" mengikuti pemain tiap frame.
    public void Follow(GameObject target, float deltaSeconds)
    {
        Vector2 tujuan = target.Center - new Vector2(ViewWidth / 2f, ViewHeight / 2f);
        float t = Math.Min(1f, GameConfig.CameraFollowSpeed * deltaSeconds);
        Position = Vector2.Lerp(Position, tujuan, t);
    }

    /// <summary>MVP 5: atur posisi langsung (kamera layar judul).</summary>
    public void SetPosition(Vector2 position) => Position = position;

    /// <summary>Langsung pindah ke target tanpa lerp (dipakai saat spawn / ganti lokasi).</summary>
    public void SnapTo(GameObject target)
    {
        Position = target.Center - new Vector2(ViewWidth / 2f, ViewHeight / 2f);
    }

    /// <summary>Menjaga kamera supaya tidak menampilkan area di luar map.</summary>
    // Dipanggil setelah Follow / ganti lokasi. Math.Clamp(x, min, max) menahan nilai tetap di dalam rentang,
    // jadi jendela tidak bisa menampilkan "luar peta" (area kosong). Peta yang lebih kecil dari jendela
    // ditaruh di tengah.
    public void ClampTo(int mapWidth, int mapHeight)
    {
        float x, y;

        if (mapWidth <= ViewWidth)
            x = (mapWidth - ViewWidth) / 2f;   // map lebih kecil dari layar: taruh di tengah
        else
            x = Math.Clamp(Position.X, 0, mapWidth - ViewWidth);

        if (mapHeight <= ViewHeight)
            y = (mapHeight - ViewHeight) / 2f;
        else
            y = Math.Clamp(Position.Y, 0, mapHeight - ViewHeight);

        Position = new Vector2(x, y);
    }

    /// <summary>MVP 3: posisi dunia (piksel logis) -> posisi layar. Dipakai untuk menggambar kail pancing di atas dunia.</summary>
    // Penerapan langsung rumus world -> screen di blok konsep atas: kurangi DrawPosition (bukan Position,
    // supaya gambar ikut bergetar saat shake), lalu kalikan Scale (piksel logis -> piksel layar).
    public PointF WorldToScreen(Vector2 world)
    {
        return new PointF((world.X - DrawPosition.X) * GameConfig.Scale,
                          (world.Y - DrawPosition.Y) * GameConfig.Scale);
    }

    /// <summary>Mengubah posisi mouse (layar) menjadi posisi dunia. Disiapkan untuk MVP 1.</summary>
    // Kebalikan WorldToScreen (rumus screen -> world di blok konsep atas): mengubah posisi mouse (screen)
    // menjadi titik di dunia — menjawab "di titik dunia mana kursor ini berada?".
    public Vector2 ScreenToWorld(Point screen)
    {
        return new Vector2(screen.X / (float)GameConfig.Scale + Position.X,
                           screen.Y / (float)GameConfig.Scale + Position.Y);
    }
}
