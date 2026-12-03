// =====================================================================
// SUMMARY — DebugOverlay.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: Overlay debug untuk developer (toggle F3): garis grid tile, kotak hitbox merah
//   tiap GameObject, kotak kuning tile sasaran alat, dan panel teks info di pojok layar (FPS, lokasi,
//   posisi, tile, arah, waktu, energi). Digambar dengan GDI+ di atas frame utama.
// Ketergantungan: memakai Game (Player, CurrentLocation, Camera, Fps, Time), GameLocation, TileMap,
//   GameObject, GameConfig, Stamina; dipakai Core/Game.cs (field Debug: Toggle() saat F3,
//   Draw() tiap frame di DrawWorldAndHud, setelah renderer dan lighting).
// Materi PBO: enkapsulasi (IsVisible private set + Toggle), komposisi (DebugOverlay jadi anggota Game),
//   MVC (View khusus debug yang hanya MEMBACA state), GDI+ transform, Pen/Brush, dan teks.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event; 10 Windform Pt 2.; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Rendering;

/// <summary>
/// Info untuk developer (tekan F3): FPS, posisi, tile, jam, energi, garis grid, hitbox merah,
/// dan kotak KUNING = tile sasaran alat.
/// </summary>
// [MATERI 11 — Model, View, Controller] Overlay debug adalah View "kedua": hanya membaca state Game/Player
// lalu menggambar; tidak pernah mengubah data gameplay (Model) maupun input (Controller, ada di Core/Game.cs).
public class DebugOverlay
{
    // Field objek GDI+ Font dibuat sekali lalu dipakai ulang tiap frame (objek lain sebagai anggota class → komposisi; pola sama seperti Rendering/Renderer.cs).
    private readonly Font _font = new("Consolas", 10f);

    // [MATERI 5 — Enkapsulasi (Encapsulation)] private set: dari luar tidak bisa mengubah visible langsung;
    // satu-satunya jalan lewat Toggle(), jadi state selalu konsisten dan tidak ada yang "lupa mengganti".
    public bool IsVisible { get; private set; }

    // Method publik: dipanggil Core/Game.cs saat tombol F3 ditekan (input handling ada di Game, bukan di sini).
    public void Toggle() => IsVisible = !IsVisible;

    // Method publik: dipanggil Core/Game.cs tiap frame SETELAH dunia & lighting digambar, jadi overlay selalu di lapisan paling atas.
    public void Draw(Graphics g, Game game)
    {
        DrawGridAndHitbox(g, game);
        DrawInfoPanel(g, game);
    }

    /// <summary>Grid + hitbox + tile target, digambar dalam koordinat dunia (ikut skala dan kamera).</summary>
    // Grid & hitbox digambar dalam KOORDINAT DUNIA: memakai posisi kamera, jadi garis ikut bergeser dan ikut menskala saat kamera bergerak.
    private void DrawGridAndHitbox(Graphics g, Game game)
    {
        GameLocation location = game.CurrentLocation;
        RectangleF view = game.Camera.ViewArea;
        int size = GameConfig.TileSize;

        // [MATERI 10 — Windform Pt 2.] Transformasi GDI+ pada objek Graphics: Save() menyimpan state dulu,
        // lalu ScaleTransform (piksel logis -> piksel layar, skala x3) dan TranslateTransform (geser sesuai
        // posisi kamera); Restore() di bawah mengembalikan semuanya. Tanpa Save/Restore, transform "bocor"
        // ke gambar lain di frame yang sama (panel teks ikut miring/bergescroll).
        GraphicsState state = g.Save();
        g.ScaleTransform(GameConfig.Scale, GameConfig.Scale);
        g.TranslateTransform(-MathF.Round(view.X), -MathF.Round(view.Y));

        // `using` deklarasi: Pen adalah resource GDI+ (IDisposable) dan dibuang otomatis di akhir method;
        // tebal 1/Scale supaya garis tetap 1 piksel layar setelah discale. Lapisan gambar: grid putih tipis,
        // hitbox merah, target kuning.
        using Pen gridPen = new(Color.FromArgb(60, 255, 255, 255), 1f / GameConfig.Scale);
        using Pen hitboxPen = new(Color.Red, 1f / GameConfig.Scale);
        using Pen targetPen = new(Color.Yellow, 1f / GameConfig.Scale);

        // Hanya tile yang terlihat di layar (dalam view kamera) yang digambar; Math.Max/Min menjepit agar tidak keluar batas peta.
        int x0 = Math.Max(0, TileMap.WorldToTile(view.Left));
        int y0 = Math.Max(0, TileMap.WorldToTile(view.Top));
        int x1 = Math.Min(location.Map.Width, TileMap.WorldToTile(view.Right) + 1);
        int y1 = Math.Min(location.Map.Height, TileMap.WorldToTile(view.Bottom) + 1);

        for (int x = x0; x <= x1; x++)
            g.DrawLine(gridPen, x * size, y0 * size, x * size, y1 * size);
        for (int y = y0; y <= y1; y++)
            g.DrawLine(gridPen, x0 * size, y * size, x1 * size, y * size);

        // Koleksi bertipe dasar GameObject (konsep polimorfisme: lihat Rendering/Renderer.cs) — di sini hanya CollisionBox-nya yang digambar merah.
        foreach (GameObject obj in location.Objects)
        {
            RectangleF b = obj.CollisionBox;   // MVP 5: kotak tabrakan yang sebenarnya
            g.DrawRectangle(hitboxPen, b.X, b.Y, b.Width, b.Height);
        }

        // Tile yang akan kena alat
        Point target = game.Player.FacingTile;
        g.DrawRectangle(targetPen, target.X * size, target.Y * size, size, size);

        g.Restore(state);
    }

    /// <summary>Panel teks di pojok kiri-atas, dalam koordinat layar.</summary>
    // Panel teks digambar dalam koordinat LAYAR (tanpa transform kamera) supaya tidak ikut bergeser saat kamera bergerak.
    private void DrawInfoPanel(Graphics g, Game game)
    {
        Player player = game.Player;
        Point tile = player.TilePosition;
        Point target = player.FacingTile;
        // [MATERI 1 — Pengenalan Dasar C#] Array string + interpolasi $"...": nilai properti objek disisipkan
        // langsung ke teks; format ":0.0" membatasi 1 angka desimal.
        string[] lines =
        {
            $"FPS      : {game.Fps}",
            $"Lokasi   : {game.CurrentLocation.Name}",
            $"Posisi   : {player.Position.X:0.0}, {player.Position.Y:0.0}",
            $"Tile     : {tile.X}, {tile.Y}  -> target {target.X}, {target.Y}",
            $"Arah     : {player.Facing}",
            $"Waktu    : {game.Time.Date}  {game.Time.ClockText}",
            $"Energi   : {player.Stamina.Current}/{player.Stamina.Max}",
            $"Objek    : {game.CurrentLocation.Objects.Count}",
            "F9 = panel admin (jalankan dengan --admin)",
        };

        const int pad = 8, lineHeight = 16;
        // SolidBrush semi-transparan (alpha 160) sebagai latar panel, juga dibuang lewat `using` deklarasi.
        using SolidBrush panel = new(Color.FromArgb(160, 0, 0, 0));
        g.FillRectangle(panel, pad, pad, 330, lines.Length * lineHeight + pad * 2);

        // DrawString = menggambar teks ke Graphics (GDI+): satu baris per iterasi; Brushes.White adalah kuas bawaan yang tidak perlu di-dispose.
        for (int i = 0; i < lines.Length; i++)
            g.DrawString(lines[i], _font, Brushes.White, pad * 2, pad * 2 + i * lineHeight);
    }
}
