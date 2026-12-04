// =====================================================================
// SUMMARY — Stamina.cs
// Jenis: class (komponen kecil, C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: energi pemain — berkurang saat memakai alat/memancing, bertambah saat
//   makan, minum, istirahat, atau tidur. Class ini sendiri yang menjamin nilainya selalu
//   di antara 0 dan Max (tidak boleh minus / lebih).
// Ketergantungan: dipakai oleh Player (komposisi, Entities/Player.cs), Items/Tool.cs &
//   Core/States/FishingState.cs (Spend), Items/Food.cs & World/Objects/Interactives.cs (Restore),
//   Core/Game.cs (RestoreTo saat bangun tidur), Saving/SaveSystem.cs (RestoreExact),
//   UI/Hud.cs & Rendering/DebugOverlay.cs (tampilan).
// Materi PBO: komposisi (has-a), encapsulation (private set + method penjaga aturan), invariant.
// Materi kuliah (referensi): 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation
// =====================================================================
namespace FarmGame.Entities.Components;

// --- KONSEP: KOMPOSISI (HAS-A) — PENJELASAN PENUH (file rujukan tim, bersama Wallet.cs) ---
// Komposisi = menyusun objek besar dari objek-objek kecil yang "dimilikinya" (has-a), bukan
// diwariskan (is-a). Di Player.cs ada baris:
//     public Stamina Stamina { get; } = new(GameConfig.MaxStamina);
// → dibaca "Player HAS-A Stamina", bukan "Player IS-A Stamina".
// Kenapa tidak diwariskan (inheritance)?
//   (1) Secara logika salah: player bukan sejenis "energi".
//   (2) Satu class hanya boleh punya SATU base class, dan Player sudah mewarisi Character —
//       dengan komposisi, Player boleh memakai BANYAK komponen sekaligus (Stamina, Wallet,
//       Inventory, Relationships).
//   (3) Komponen kecil seperti ini mudah dites sendirian dan bisa dipakai ulang (HUD, SaveSystem,
//       Tool, Food semua menyentuh Stamina tanpa menyentuh Player).
// Perbandingan singkat:
//   inheritance = "Player adalah Character"      → satu induk, hubungan kokoh
//   komposisi   = "Player punya Stamina/Wallet"  → banyak komponen, longgar, mudah diganti
// Pola komposisi yang sama dipakai Wallet.cs (folder ini), Animator di Character.cs, dan
// object-graph Game di Core/Game.cs.
// --- KONSEP: ENCAPSULATION (PENGKAPSULAN) ---
// Semua data di class ini dilindungi: dari luar tidak ada yang bisa menulis `Stamina = 999`
// langsung; satu-satunya jalan mengubah energi adalah method-method di bawah, dan SEMUA method
// menjaga ATURAN (invariant): energi tidak pernah < 0 dan tidak pernah > Max. Kalau aturan ini
// ditebar di banyak file, bug "energi 150 dari maksimal 100" bisa muncul dari mana saja dan
// susah dilacak — di sini mustahil terjadi.

/// <summary>Energi pemain. Nilainya selalu di antara 0 dan Max.</summary>
// [MATERI 6 — Association, Composition, dan Aggregation] Stamina adalah komponen yang DIMILIKI Player (has-a), bukan turunan Player.
public class Stamina
{
    // Get-only: Max ditentukan sekali lewat konstruktor, setelah itu tidak ada yang bisa mengubah.
    public int Max { get; }
    // --- KONSEP: PRIVATE SET (inti encapsulation) ---
    // `private set` = dari luar Current hanya bisa DIBACA; satu-satunya penulis adalah class ini
    // sendiri lewat method di bawah (Spend/Restore/...), dan semua penulis itu menjaga 0..Max.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set` + method Spend/Restore = data dilindungi; aturan 0..Max tidak bisa dilanggar dari luar.
    public int Current { get; private set; }   // hanya berubah lewat method di bawah

    // Computed property: rasio energi 0..1, dipakai HUD untuk menggambar bar energi.
    // Cast (float) dulu supaya pembagiannya menghasilkan pecahan (pembagian int/int memotong desimal).
    public float Ratio => (float)Current / Max;

    public Stamina(int max)
    {
        Max = max;
        Current = max;
        // mulai penuh
    }

    // Cek dulu, pakai kemudian: pemanggil (Tool, FishingState) memanggil CanSpend sebelum Spend.
    public bool CanSpend(int amount) => amount <= Current;

    /// <summary>MVP 5: dari file simpanan.</summary>
    // Math.Clamp(value, 0, Max) = dipaksa masuk rentang 0..Max, jadi file simpanan yang rusak
    // (energi -5 atau 5000) tidak bisa merusak keadaan game.
    public void RestoreExact(int value) => Current = Math.Clamp(value, 0, Max);

    // Memanggil Spend tanpa cukup energi = BUG pemanggil (harusnya cek CanSpend dulu), jadi
    // dilempar exception supaya cepat ketahuan saat development — bukan diam-diam jadi 0.
    public void Spend(int amount)
    {
        if (!CanSpend(amount))
            throw new InvalidOperationException("Energi tidak cukup.");   // penjaga bug
        Current -= amount;
    }

    /// <summary>Tambah energi, tidak boleh lebih dari Max.</summary>
    public void Restore(int amount)
    {
        Current = Math.Min(Max, Current + amount);
    }

    /// <summary>Atur energi ke persentase Max (dipakai saat bangun tidur). 1 = 100%.</summary>
    // Dipanggil Core/Game.cs saat pemain bangun tidur (energi dihitung dari jam tidur).
    public void RestoreTo(float ratio)
    {
        Current = (int)(Max * ratio);
    }
}
