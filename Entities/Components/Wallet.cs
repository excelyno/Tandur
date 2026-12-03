// =====================================================================
// SUMMARY — Wallet.cs
// Jenis: class (komponen kecil, C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: dompet pemain (uang emas). Bertambah dari menjual hasil panen, hadiah
//   quest, dan kotak kirim; berkurang saat belanja di toko. Class ini menjamin uang tidak
//   pernah negatif dan tidak pernah bertambah dengan jumlah tak masuk akal.
// Ketergantungan: dipakai oleh Player (komposisi, Entities/Player.cs), Shops/Shop.cs (TrySpend),
//   Quests/QuestLog.cs, World/Objects/Interactives.cs & Admin/AdminCommand.cs (Earn),
//   Saving/SaveSystem.cs (Restore), UI/Hud.cs (tampilan).
// Materi PBO: komposisi (has-a) — pasangan penjelasan Stamina.cs, encapsulation (private set).
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation
// =====================================================================
namespace FarmGame.Entities.Components;

// Komponen komposisi seperti Stamina — PENJELASAN PENUH konsep komposisi (has-a):
// lihat Entities/Components/Stamina.cs di atas. Player punya
//     public Wallet Wallet { get; } = new(GameConfig.StartingGold);
// → "Player HAS-A Wallet". Gold juga `private set`: satu-satunya jalan mengubah uang adalah
// method Earn / TrySpend / Restore di bawah, dan semuanya menjaga aturan "uang tidak negatif"
// (invariant, konsep encapsulation).

/// <summary>Dompet. Uang hanya berubah lewat Earn / TrySpend, dan tidak pernah negatif.</summary>
// [MATERI 6 — Association, Composition, dan Aggregation] Wallet adalah komponen yang DIMILIKI Player (has-a).
public class Wallet
{
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: uang hanya bisa berubah lewat TrySpend/Earn yang memvalidasi.
    public int Gold { get; private set; }

    public Wallet(int startingGold)
    {
        Gold = startingGold;
    }

    // throw jika jumlah <= 0: menambah uang nol/negatif pasti bug pemanggil, cepat ketahuan.
    // `nameof(amount)` menghasilkan teks "amount" untuk pesan error — aman kalau parameter
    // nanti diganti namanya.
    public void Earn(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Jumlah harus positif.");
        Gold += amount;
    }

    /// <summary>Kurangi uang kalau cukup (dipakai toko di MVP 2).</summary>
    /// <summary>MVP 5: dari file simpanan.</summary>
    // Math.Max(0, gold) menjaga file simpanan yang rusak tidak membuat uang minus.
    public void Restore(int gold) => Gold = Math.Max(0, gold);

    // Perhatikan bedanya dengan Stamina.Spend yang melempar exception: di sini dipilih pola
    // "Try..." yang mengembalikan bool, karena uang kurang saat belanja adalah kejadian NORMAL
    // (bukan bug) — pemanggil (Shop) cukup menampilkan pesan "uangmu tidak cukup".
    public bool TrySpend(int amount)
    {
        if (amount <= 0 || amount > Gold)
            return false;
        Gold -= amount;
        return true;
    }
}
