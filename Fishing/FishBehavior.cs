// =====================================================================
// SUMMARY — FishBehavior.cs
// Jenis: abstract class + empat class turunan (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: mendefinisikan "cara ikan melawan" lewat kontrak PullAt(seconds), lalu menyediakan
//   empat gaya konkret yang dipilih dari teks fish.json. ReelFight memanggil PullAt() tanpa tahu ikan apa
//   yang sedang dilawan — di situlah polimorfisme minigame terjadi.
// Ketergantungan: memakai GameDataException (Data/GameDataException.cs) dan MathF (BCL); dipakai oleh
//   FishData.CreateBehavior() (Fishing/FishData.cs) -> FishingState -> ReelFight (Fishing/ReelFight.cs),
//   UI/FishingView.cs (StyleName/IsFishJumping), dan Tests/ReelFightTests.cs.
// Materi PBO: abstract class, inheritance, polymorphism (override + dynamic dispatch), static factory,
//   switch expression, virtual method dengan implementasi default.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 3 Inheritance dan Class Diagram;
//   4 Polymorphism; 6 Association, Composition, dan Aggregation; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Fishing;

// [MATERI 7 — Abstract Class, Interface, dan Class Library] `abstract`: kelas ini hanya kontrak, tidak bisa di-new; hanya keempat turunannya yang konkret.
// [MATERI 6 — Association, Composition, dan Aggregation] FishData menyimpan teks Behavior, ReelFight menyimpan objek FishBehavior — keduanya memakai komposisi, bukan pewarisan.
/// <summary>
/// ABSTRAKSI: "cara seekor ikan melawan saat ditarik".
/// ReelFight hanya memanggil PullAt() — ia tidak tahu ikan apa yang sedang dilawan (POLIMORFISME).
/// Ikan baru dengan gaya baru = satu kelas turunan baru, tanpa mengubah ReelFight.
/// Dipilih dari fish.json: "behavior": "calm" | "dart" | "jumper" | "diver".
/// </summary>
public abstract class FishBehavior
{
    // abstract property = anggota yang WAJIB diisi setiap turunan; ReelFight meneruskannya sebagai StyleName.
    /// <summary>Nama gaya untuk ditampilkan ke anak, contoh "Tenang".</summary>
    public abstract string DisplayName { get; }

    // `seconds` = detik sejak tarik-ulur mulai; tiap gaya mengembalikan kurva kekuatan berbeda.
    /// <summary>Seberapa kuat ikan menarik pada detik ke-sekian. 0 = diam, 1 = sekuat tenaga.</summary>
    public abstract float PullAt(float seconds);

    // [MATERI 4 — Polymorphism] `virtual` = boleh tidak di-override; default false dipakai tiga gaya, hanya JumperFish yang menimpanya.
    /// <summary>Ikan sedang melompat keluar air? Hanya ikan pelompat yang menimpanya.</summary>
    public virtual bool IsJumpingAt(float seconds) => false;

    // [MATERI 2 — Class, Object, Atribute, Method, Namespace] `static` = milik kelas, dipanggil sebagai FishBehavior.FromName(...) tanpa membuat objek; switch expression mengubah teks JSON jadi objek konkret.
    // ToLowerInvariant = teks dibuat huruf kecil semua supaya "Calm"/"calm" sama; `_` menangkap teks asing dan gagal cepat (fail-fast).
    /// <summary>Pabrik kecil: teks dari JSON -> objek. Teks salah = error data yang jelas.</summary>
    public static FishBehavior FromName(string name) => name.ToLowerInvariant() switch
    {
        "calm" => new CalmFish(),
        "dart" => new DartFish(),
        "jumper" => new JumperFish(),
        "diver" => new DiverFish(),
        _ => throw new GameDataException($"Gaya ikan '{name}' tidak dikenal (pakai calm, dart, jumper, atau diver).")
    };
}

// [MATERI 3 — Inheritance dan Class Diagram] `CalmFish : FishBehavior` = pewarisan: turunan mewarisi kontrak dan mengisi DisplayName + PullAt dengan caranya sendiri.
/// <summary>Tenang: tarikan lemah dan rata. Cocok untuk ikan pertama anak-anak (Ikan Mas, Mujair).</summary>
public class CalmFish : FishBehavior
{
    public override string DisplayName => "Tenang";

    // [MATERI 4 — Polymorphism] `override` mengganti PullAt; MathF.Sin memberi ayunan kecil 0,2..0,4 sehingga tarikan terasa hidup, bukan angka mati.
    public override float PullAt(float seconds) => 0.3f + 0.1f * MathF.Sin(seconds * 2f);
}

/// <summary>Pelesat: tiba-tiba melesat sebentar, lalu santai lagi (Nila, Gurame).</summary>
public class DartFish : FishBehavior
{
    // const = nilai tetap; `seconds % CycleSeconds` (operator modulo) mengulang pola tiap 1,6 detik.
    private const float CycleSeconds = 1.6f;
    private const float DashSeconds = 0.45f;

    public override string DisplayName => "Pelesat";

    // Operator ternary `? :`: 0,45 detik pertama melesat (0,9), sisanya santai (0,2).
    public override float PullAt(float seconds) => seconds % CycleSeconds < DashSeconds ? 0.9f : 0.2f;
}

/// <summary>Pelompat: sesekali melompat keluar air dengan hentakan keras (Ikan Gabus).</summary>
public class JumperFish : FishBehavior
{
    private const float CycleSeconds = 3f;
    private const float JumpSeconds = 0.5f;

    public override string DisplayName => "Pelompat";

    // override khusus: 0,5 detik terakhir tiap siklus 3 detik ikan di atas air (dibaca FishingView lewat ReelFight.IsFishJumping).
    public override bool IsJumpingAt(float seconds) => seconds % CycleSeconds > CycleSeconds - JumpSeconds;

    // Memanggil IsJumpingAt() sendiri: saat lompat tarikan penuh 1,0,otherwise 0,3.
    public override float PullAt(float seconds) => IsJumpingAt(seconds) ? 1f : 0.3f;
}

/// <summary>Penyelam: tarikan panjang dan berat ke dasar (Lele, Belut).</summary>
public class DiverFish : FishBehavior
{
    public override string DisplayName => "Penyelam";

    // MathF.Max(0f, ...) membuang bagian negatif sinus: tarikan berat sesekali, lalu reda (tidak pernah negatif).
    public override float PullAt(float seconds) => 0.25f + 0.55f * MathF.Max(0f, MathF.Sin(seconds * 0.9f));
}
