// =====================================================================
// SUMMARY — WarpState.cs
// Jenis: class, subclass dari GameState (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: state PERALIHAN pindah lokasi (menginjak ujung jalan / pintu rumah): layar memudar
//   gelap 0,25 detik, posisi pemain dipindah ke tujuan, lalu layar terang kembali. Mode tanpa menu —
//   tugasnya menahan input sesaat supaya pemain tidak bergerak/beraksi di tengah perpindahan.
// Ketergantungan: mewarisi GameState (Core/States/GameState.cs). Memakai Game (Time, Player, ChangeLocation,
//   GetLocation, AnnounceLocation, ChangeState, Hud.DrawFade) dan Warp (World/Warp.cs — data tujuan).
//   Dipakai oleh: Game.TryWarp() (Core/Game.cs — dipanggil PlayingState.Update langkah 7 tiap frame) dan
//   Game.WarpTo() (Core/Game.cs — dipanggil FarmhouseDoor.cs lewat IGameServices). Keluar: PlayingState.
// Materi PBO: inheritance + override (rujuk Entities/GameObject.cs & Core/States/GameState.cs), komposisi
//   (state has-a Game + data Warp), state machine mini dua fase, const/readonly, ternary + Math.Clamp.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 6 Association, Composition, dan Aggregation; 11 Model, View, Controller
// =====================================================================
namespace FarmGame.Core.States;

/// <summary>
/// Pindah lokasi dengan layar gelap sebentar:
///   1. FadeOut : layar gelap
///   2. (sekali) : pemain dipindah ke lokasi tujuan
///   3. FadeIn  : layar terang, kembali ke PlayingState
/// Jam game tetap berhenti selama perpindahan.
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] WarpState : GameState — transisi lokasi adalah mode sementara, bukan kode fade yang ditempel di PlayingState.
// [MATERI 11 — Model, View, Controller] WarpState = Controller transisi: memindah lokasi (Model) dan meminta Hud menggambar tirai (View).
public class WarpState : GameState
{
    private const float FadeSeconds = 0.25f;

    // _warp = data tujuan (nama lokasi + tile mendarat), diberikan pemanggil; tidak diubah state.
    // _arrived = penjaga agar ChangeLocation hanya sekali; _timer = detik sejak fase sekarang.
    private readonly Warp _warp;
    private bool _arrived;
    private float _timer;

    // Konstruktor menyimpan tujuan. WarpState tidak tahu isi lokasi tujuan; Game.GetLocation yang
    // mencarinya berdasarkan nama saat perpindahan benar-benar dilakukan.
    public WarpState(Game game, Warp warp) : base(game)
    {
        _warp = warp;
    }

    // Dipanggil sekali oleh Game.ChangeState(new WarpState(...)) dari Game.TryWarp/WarpTo.
    // Jam di-Pause dan pemain dihentikan; selama fade, dunia tidak boleh berubah.
    public override void Enter()
    {
        Game.Time.Pause();
        Game.Player.SetMovementIntent(Vector2.Zero, false);
    }
    // Exit() tidak di-override: tidak ada sumber daya yang perlu ditutup; Enter() state tujuan
    // (PlayingState) yang menyalakan lagi jam dan mengembalikan kendali pemain.

    // Dua fase dengan satu timer:
    //   FadeOut (0..0,25 dtk) → pindah lokasi TEPAT sekali, simpan lokasi asal untuk spanduk,
    //   FadeIn  (0..0,25 dtk) → kembali ke PlayingState + suara pintu.
    // PENTING: Game.ChangeLocation BUKAN ganti state — ia hanya menukar CurrentLocation dan posisi
    // pemain; WarpState tetap aktif sehingga tirai gelap menutupi "lompatan" tersebut.
    // _arrived mencegah ChangeLocation terpanggil lagi di frame berikutnya.
    public override void Update(float deltaSeconds)
    {
        _timer += deltaSeconds;

        if (!_arrived && _timer >= FadeSeconds)
        {
            GameLocation from = Game.CurrentLocation;
            Game.ChangeLocation(Game.GetLocation(_warp.TargetLocation), _warp.TargetTile);
            if (from.IsOutdoors)
                Game.AnnounceLocation();   // MVP 5: spanduk nama tempat (tidak tiap kali keluar rumah)
            _arrived = true;
            _timer = 0;
        }
        else if (_arrived && _timer >= FadeSeconds)
        {
            Game.ChangeState(new PlayingState(Game));
            Game.PlaySound("door");
        }
    }

    // Gambar dunia + HUD, lalu tirai gelap: sebelum tiba makin gelap (timer/fade), sesudah tiba
    // makin terang (1 - timer/fade). Math.Clamp menjaga 0..1.
    public override void Draw(Graphics g)
    {
        Game.DrawWorldAndHud(g);

        float darkness = _arrived ? 1f - _timer / FadeSeconds : _timer / FadeSeconds;
        Game.Hud.DrawFade(g, Math.Clamp(darkness, 0f, 1f));
    }
}
