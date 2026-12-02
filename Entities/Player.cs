namespace FarmGame.Entities;

/// <summary>
/// Karakter yang dikendalikan pemain.
/// Player TIDAK membaca keyboard sendiri. PlayingState memberinya "niat gerak" dan perintah aksi.
/// MVP 1: punya tas, dompet, dan energi (KOMPOSISI: dirakit dari objek lain, bukan diwariskan).
/// </summary>
public class Player : Character
{
    private Vector2 _moveIntent;   // arah gerak yang diinginkan (panjang maksimal 1)
    private bool _wantsToRun;
    private float _actionCooldown; // sisa jeda setelah pakai alat (detik)

    // ---------- Animasi aksi: badan berganti pose, alat menempel di tangan ----------

    private enum SwingKind { Swing, Pour, Plant, Eat }

    private const float SwingSeconds = 0.34f;   // <= ToolCooldownSeconds: selesai sebelum pemain boleh jalan lagi
    private const float WindupEnd = 0.28f;      // 0 .. 0,28 = ancang-ancang (alat diangkat ke belakang)
    private const float StrikeEnd = 0.55f;      // 0,28 .. 0,55 = hantam; sisanya kembali pelan

    private const float RestAngle = 20f;        // sudut "samping" (lihat HeldItem): 0 = tegak, 90 = ke depan
    private const float WindupAngle = -75f;
    private const float StrikeAngle = 120f;

    private float _swingTimer;
    private string? _swingSprite;               // null = tidak memegang apa-apa (menanam, makan)
    private SwingKind _swingKind;
    private bool _impactPlayed;
    private ActionPose _lockedPose;             // dipasang dari luar (memancing)

    private float SwingProgress => 1f - _swingTimer / SwingSeconds;

    public Inventory Inventory { get; } = new(GameConfig.InventorySize);
    public Wallet Wallet { get; } = new(GameConfig.StartingGold);
    public Stamina Stamina { get; } = new(GameConfig.MaxStamina);
    public Relationships Relationships { get; } = new();   // MVP 4: pertemanan dengan warga

    protected override string SpritePrefix => "player";

    /// <summary>Pose sekarang: pose kunci (memancing) > pose ayunan > jalan biasa.</summary>
    public override ActionPose Pose
    {
        get
        {
            if (_lockedPose != ActionPose.None)
                return _lockedPose;
            if (_swingTimer <= 0)
                return ActionPose.None;
            return _swingKind switch
            {
                SwingKind.Pour or SwingKind.Eat => ActionPose.Hold,
                SwingKind.Plant => ActionPose.Strike,
                _ => SwingProgress < WindupEnd ? ActionPose.Raise : ActionPose.Strike
            };
        }
    }

    /// <summary>Kunci pose dari luar (FishingState). None = lepas kunci.</summary>
    public void LockPose(ActionPose pose) => _lockedPose = pose;

    public float CurrentSpeed => _wantsToRun ? GameConfig.PlayerRunSpeed : GameConfig.PlayerWalkSpeed;

    /// <summary>Sedang jeda setelah aksi: tidak bisa jalan atau beraksi.</summary>
    public bool IsBusy => _actionCooldown > 0;

    /// <summary>Tile tepat di depan pemain (sasaran alat dan tombol periksa).</summary>
    public Point FacingTile
    {
        get
        {
            Point tile = TilePosition;
            if (Facing == Direction.Up) return new Point(tile.X, tile.Y - 1);
            if (Facing == Direction.Down) return new Point(tile.X, tile.Y + 1);
            if (Facing == Direction.Left) return new Point(tile.X - 1, tile.Y);
            return new Point(tile.X + 1, tile.Y);
        }
    }

    /// <summary>Tile yang ditunjuk mouse (dalam jangkauan 1 tile). null = pakai tile depan.</summary>
    private Point? _aimTile;

    /// <summary>Sasaran alat dan tombol periksa: tile yang ditunjuk mouse, atau tile depan (keyboard).</summary>
    public Point TargetTile => _aimTile ?? FacingTile;

    /// <summary>Arahkan ke tile (mouse). Pemain ikut menoleh ke arahnya. null = kembali ke tile depan.</summary>
    public void AimAt(Point? tile)
    {
        _aimTile = tile;
        if (tile is not Point target)
            return;

        int dx = target.X - TilePosition.X;
        int dy = target.Y - TilePosition.Y;
        if (dx != 0)
            Facing = dx > 0 ? Direction.Right : Direction.Left;
        else if (dy != 0)
            Facing = dy > 0 ? Direction.Down : Direction.Up;
    }

    public Player(string name) : base(name)
    {
    }

    /// <summary>MVP 5: hadap ke arah tertentu (dipakai saat memuat simpanan).</summary>
    public void FaceTo(Direction direction) => Facing = direction;

    public void SetMovementIntent(Vector2 direction, bool run)
    {
        // Jaga panjang vektor maksimal 1, supaya jalan diagonal tidak lebih cepat
        if (direction.Length() > 1f)
            direction = Vector2.Normalize(direction);

        _moveIntent = direction;
        _wantsToRun = run;
    }

    public override void Update(float deltaSeconds)
    {
        UpdateSwing(deltaSeconds);
        Body.Update(deltaSeconds);
        if (IsBusy)
        {
            _actionCooldown -= deltaSeconds;
            Move(Vector2.Zero, 0, deltaSeconds);   // diam selama jeda
            return;
        }

        Move(_moveIntent, CurrentSpeed, deltaSeconds);
    }

    /// <summary>Tombol C / klik kiri: pakai item terpilih ke tile depan.</summary>
    public ActionResult UseSelectedItem(IGameServices services)
    {
        if (IsBusy || Location == null)
            return ActionResult.None();

        // Polimorfisme: tidak peduli Hoe, WateringCan, atau Seed. Cukup tahu "bisa dipakai".
        if (Inventory.SelectedItem is not IUsable usable)
            return ActionResult.None();

        ActionResult result = usable.Use(new ActionContext(this, Location, TargetTile, services));

        if (result.Success)
        {
            if (usable.ConsumesOnUse)
                Inventory.RemoveFromSlot(Inventory.SelectedIndex, 1);   // bibit berkurang
            _actionCooldown = GameConfig.ToolCooldownSeconds;
            if (usable is WateringCan can)
                StartSwing(SwingKind.Pour, can.SpriteKey);
            else if (usable is Tool tool and not FishingRod)   // pancing punya animasi sendiri di FishingState
                StartSwing(SwingKind.Swing, tool.SpriteKey);
            else if (usable is Seed)
                StartSwing(SwingKind.Plant, null);
        }
        return result;
    }

    private void StartSwing(SwingKind kind, string? sprite)
    {
        _swingKind = kind;
        _swingSprite = sprite;
        _swingTimer = SwingSeconds;
        _impactPlayed = false;

        float lean = Facing switch { Direction.Right => 1f, Direction.Left => -1f, _ => 0f };
        switch (kind)
        {
            case SwingKind.Swing:
                Body.Play(new SquashTween(-0.1f, 0.12f));             // ancang-ancang: badan meregang ke atas
                break;
            case SwingKind.Pour:
                Body.Play(new LeanTween(5f * lean, SwingSeconds));   // condong ke arah air
                break;
            case SwingKind.Plant:
                Body.Play(new SquashTween(0.15f, 0.3f));              // membungkuk menanam
                break;
            case SwingKind.Eat:
                Body.Play(new HopTween(2f, 0.25f));
                break;
        }
    }

    private void UpdateSwing(float deltaSeconds)
    {
        if (_swingTimer <= 0)
            return;
        _swingTimer = Math.Max(0, _swingTimer - deltaSeconds);

        // Detik hantaman: badan gepeng + condong ke depan (terasa "nendang")
        if (_swingKind == SwingKind.Swing && !_impactPlayed && SwingProgress >= WindupEnd)
        {
            _impactPlayed = true;
            Body.Play(new SquashTween(0.2f, 0.2f));
            float lean = Facing switch { Direction.Right => 5f, Direction.Left => -5f, _ => 0f };
            Body.Play(new LeanTween(lean, 0.25f));
        }
    }

    /// <summary>MVP 5: menghadap ke atas = alat di belakang badan, arah lain = di depan.</summary>
    public override void Draw(Graphics g, IAssetProvider assets)
    {
        bool behind = Facing == Direction.Up;
        if (behind)
            DrawSwing(g, assets);
        base.Draw(g, assets);
        if (!behind)
            DrawSwing(g, assets);
    }

    /// <summary>
    /// Gambar alat di tangan. Tiga babak ayunan:
    ///   1. ancang-ancang: alat diangkat ke belakang (pose Raise), melambat di puncak
    ///   2. hantam: alat dihantam ke depan, sedikit kebablasan lalu kembali (OutBack), tangan pindah ke pose Strike
    ///   3. kembali pelan ke posisi istirahat
    /// Penyiram: dimiringkan pelan, ditahan, lalu ditegakkan lagi.
    /// </summary>
    private void DrawSwing(Graphics g, IAssetProvider assets)
    {
        if (_swingTimer <= 0 || _swingSprite == null)
            return;

        float p = SwingProgress;
        float angle;
        Vector2 hand;

        if (_swingKind == SwingKind.Pour)
        {
            float tilt = p < 0.3f ? Ease.InOutSine(p / 0.3f) : p > 0.8f ? 1f - Ease.InOutSine((p - 0.8f) / 0.2f) : 1f;
            angle = 40f + 75f * tilt;
            hand = HandPositionFor(ActionPose.Hold);
        }
        else if (p < WindupEnd)
        {
            angle = RestAngle + (WindupAngle - RestAngle) * Ease.OutCubic(p / WindupEnd);
            hand = HandPositionFor(ActionPose.Raise);
        }
        else if (p < StrikeEnd)
        {
            float k = Ease.OutBack((p - WindupEnd) / (StrikeEnd - WindupEnd));
            angle = WindupAngle + (StrikeAngle - WindupAngle) * k;
            hand = Vector2.Lerp(HandPositionFor(ActionPose.Raise), HandPositionFor(ActionPose.Strike), Math.Min(1f, k));
        }
        else
        {
            angle = StrikeAngle - 15f * Ease.InOutSine((p - StrikeEnd) / (1f - StrikeEnd));
            hand = HandPositionFor(ActionPose.Strike);
        }

        HeldItem.Draw(g, assets, _swingSprite, hand, angle, Facing);
    }

    /// <summary>Tombol X / klik kanan: periksa benda di depan. Kalau tidak ada, coba makan item terpilih.</summary>
    public ActionResult Interact(IGameServices services)
    {
        if (IsBusy || Location == null)
            return ActionResult.None();

        // 1. Ada sesuatu yang bisa diperiksa di depan? (panen, kotak kirim, pintu, meja toko, papan, warga)
        IInteractable? target = Location.GetInteractableAt(TargetTile);
        if (target != null && target.CanInteract(this))
            return target.Interact(new ActionContext(this, Location, TargetTile, services));

        // 2. Kalau tidak, dan pegang makanan -> makan
        if (Inventory.SelectedItem is IEdible food)
        {
            ActionResult result = food.Eat(this);
            if (result.Success)
            {
                Inventory.RemoveFromSlot(Inventory.SelectedIndex, 1);
                StartSwing(SwingKind.Eat, null);
                if (Location is IGameServices game)
                    game.PlaySound("eat");
            }
            return result;
        }

        return ActionResult.None();
    }
}
