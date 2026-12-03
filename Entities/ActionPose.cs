// =====================================================================
// SUMMARY — ActionPose.cs
// Jenis: enum ActionPose + static class ActionPoses (helper) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: daftar pose tangan pemain saat beraksi (mengangkat alat, menghantam,
//   memegang, sorak) beserta perhitungan titik tangan tempat alat digambar dan pengubah nama
//   pose menjadi akhiran sprite ("player_right_raise").
// Ketergantungan: dipakai oleh Character (Pose, HandPositionFor), Player (animasi ayunan),
//   FishingState (LockPose), HeldItem (Rendering/). Angka piksel tangan disamakan dengan gambar
//   yang dibuat Tools/generate_assets.py.
// Materi PBO: enum, static class & static method, switch expression, tuple pattern matching.
// =====================================================================
namespace FarmGame.Entities;

/// <summary>
/// Pose aksi pemain. Namanya = akhiran sprite: Raise -> "player_right_raise".
/// None = pose jalan/diam biasa.
/// </summary>
// Enum (konsep: lihat Entities/Direction.cs) yang tiap nilainya bermakna gambar: Raise = ancang-
// ancang, Strike = hantam/menanam, Hold = memegang ke depan (memancing/menyiram), Cheer = sorak.
// Player memilih pose lewat properti Pose (Entities/Player.cs); Character mengubahnya menjadi
// nama sprite lewat ActionPoses.SpriteSuffix.
public enum ActionPose
{
    None,
    Raise,    // ancang-ancang: alat diangkat
    Strike,   // menghantam / menanam: lengan ke depan-bawah
    Hold,     // memegang ke depan: memancing, menyiram
    Cheer     // dua tangan ke atas: dapat ikan
}

// --- KONSEP: STATIC CLASS ---
// static class = tidak bisa di-new (`new ActionPoses()` = error) dan semua anggotanya wajib
// static (milik class, bukan milik objek — konsep static: lihat Program.cs). Cocok untuk
// kumpulan fungsi bantu murni seperti kalkulator titik tangan di bawah, yang tidak menyimpan
// data pribadi apa pun.
public static class ActionPoses
{
    /// <summary>
    /// Posisi tangan (piksel di sprite 16x32) tempat gagang alat dipegang.
    /// Angka ini SAMA dengan lengan di Tools/generate_assets.py (FRONT_ARMS, SIDE_ACTION_ARMS).
    /// Menghadap kiri = cermin dari kanan.
    /// </summary>
    // Switch expression dengan PATTERN PASANGAN `(pose, facing)`: mencocokkan dua nilai sekaligus;
    // `_` = wildcard "apa saja" (mis. Raise cocok untuk arah mana pun), dan `or` menggabungkan
    // pilihan. Urutan kasus penting: kasus yang lebih khusus ditulis di atas.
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
        // Menghadap kiri = cermin dari kanan: sumbu X dibalik dengan rumus (lebar 16 - 1) - X.
        return facing == Direction.Left ? new Vector2(15 - hand.X, hand.Y) : hand;
    }

    // Dipakai Character.Draw: nama pose → akhiran sprite, jadi Raise menjadi "..._raise".
    public static string SpriteSuffix(ActionPose pose) => pose.ToString().ToLowerInvariant();
}
