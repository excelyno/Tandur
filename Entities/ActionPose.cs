namespace FarmGame.Entities;

/// <summary>
/// Pose aksi pemain. Namanya = akhiran sprite: Raise -> "player_right_raise".
/// None = pose jalan/diam biasa.
/// </summary>
public enum ActionPose
{
    None,
    Raise,    // ancang-ancang: alat diangkat
    Strike,   // menghantam / menanam: lengan ke depan-bawah
    Hold,     // memegang ke depan: memancing, menyiram
    Cheer     // dua tangan ke atas: dapat ikan
}

public static class ActionPoses
{
    /// <summary>
    /// Posisi tangan (piksel di sprite 16x32) tempat gagang alat dipegang.
    /// Angka ini SAMA dengan lengan di Tools/generate_assets.py (FRONT_ARMS, SIDE_ACTION_ARMS).
    /// Menghadap kiri = cermin dari kanan.
    /// </summary>
    public static Vector2 HandPixel(ActionPose pose, Direction facing)
    {
        bool side = facing is Direction.Left or Direction.Right;
        Vector2 hand = (pose, facing) switch
        {
            (ActionPose.Raise, _) when side => new(2, 7),
            (ActionPose.Raise, _) => new(13, 8),
            (ActionPose.Strike, Direction.Down) => new(8, 20),
            (ActionPose.Hold, Direction.Down) => new(8, 18),
            (ActionPose.Strike or ActionPose.Hold, Direction.Up) => new(8, 16),   // tertutup badan
            (ActionPose.Strike, _) => new(12, 20),
            (ActionPose.Hold, _) => new(12, 18),
            (ActionPose.Cheer, _) => new(8, 3),
            (_, _) when side => new(7, 21),                                      // tangan diam di samping badan
            _ => new(13, 21)
        };
        return facing == Direction.Left ? new Vector2(15 - hand.X, hand.Y) : hand;
    }

    public static string SpriteSuffix(ActionPose pose) => pose.ToString().ToLowerInvariant();
}
