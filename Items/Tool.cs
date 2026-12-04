// =====================================================================
// SUMMARY — Tool.cs
// Jenis: abstract class, anak dari Item, mengimplementasikan interface IUsable
//   (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: induk semua ALAT (cangkul, penyiram, kapak, beliung, pancing). Menulis
//   sekali urutan pakai alat (cek daya tahan -> cek energi -> efek -> bayar) + sistem daya tahan.
// Ketergantungan: mewarisi Item (Items/Item.cs); mengimplementasikan IUsable (Interfaces/IUsable.cs);
//   memakai ActionContext & ActionResult (Interfaces/), IGameServices, EffectKind, GameConfig.
//   Diwarisi oleh BreakingTool.cs (Axe, Pickaxe), Hoe.cs, WateringCan.cs, FishingRod.cs.
// Materi PBO: inheritance bertingkat, abstract vs virtual, template method pattern, interface,
//   enkapsulasi (private set), nullable override, switch expression/statement.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation);
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
//
// KONSEP — INHERITANCE BERTINGKAT DI FILE INI:
// Tool mewarisi Item (isi id/nama/harga dari induk) SEKALIGUS mengimplementasikan IUsable
// (janji "aku bisa dipakai"). Satu class boleh punya SATU induk class (single inheritance)
// tapi banyak interface: `class Tool : Item, IUsable`. Konsep interface: lihat Interfaces/IUsable.cs.
// Semua alat diwariskan: MaxStack => 1 (tidak ditumpuk), IsSellable => false (tidak dijual) —
// nilai khas alat ditulis sekali di sini, turunan tinggal mewarisi.
//
// KONSEP — TEMPLATE METHOD PATTERN:
// (1) Apa itu: pola di mana method induk memasang KERANGKA urutan langkah yang tetap,
//     sedangkan detail tiap langkah diisi turunan lewat method abstract/virtual.
// (2) Cara kerja di sini: Use() = template-nya (urutan 1-6 tidak bisa diubah turunan karena
//     Use() tidak virtual), ApplyEffect() = "lubang" abstract yang wajib diisi turunan,
//     GetEnergyCost()/GetUseEffect()/ShouldSpendDurability() = "lubang" virtual yang opsional.
// (3) Mengapa dipakai: tanpa ini, tiap alat menulis ulang cek energi & daya tahan sendiri —
//     satu alat lupa cek energi = bug. Dengan template, urutan dijamin sama untuk semua alat.
namespace FarmGame.Items;

/// <summary>
/// Kelas induk semua alat. Memakai pola TEMPLATE METHOD:
/// Use() menetapkan urutan yang selalu sama (cek daya tahan -> cek energi -> efek -> bayar energi -> pakai daya tahan),
/// kelas turunan cukup mengisi ApplyEffect() dan biaya energinya.
///
/// MVP 8: alat punya DAYA TAHAN (durability). Setiap pemakaian yang berhasil memakai 1 poin;
/// habis = alat hancur dan hilang dari tas (realistis; harus beli lagi di toko Bu Sari).
/// </summary>
// [MATERI 3 — Inheritance dan Class Diagram] Tool mewarisi Item; Hoe/WateringCan/Axe/Pickaxe/FishingRod mewarisi Tool.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `: IUsable` = Tool memenuhi kontrak "bisa dipakai"; pemanggil cukup tahu interface-nya.
public abstract class Tool : Item, IUsable
{
    // Constructor meneruskan data ke constructor Item lewat `: base(id, name, description, 0)`.
    // Argumen terakhir 0 = harga jual: semua alat memang tidak dijual (lihat IsSellable di bawah).
    protected Tool(string id, string name, string description, int maxDurability)
        : base(id, name, description, 0)
    {
        MaxDurability = maxDurability;
        Durability = maxDurability;
    }

    // Tiga override dari Item (lihat Items/Item.cs): nilai khas SEMUA alat ditulis sekali di sini.
    public override ItemCategory Category => ItemCategory.Tool;
    public override int MaxStack => 1;            // alat tidak bisa ditumpuk
    public override bool IsSellable => false;     // alat tidak bisa dijual

    /// <summary>Biaya energi sekali pakai. WAJIB diisi turunan.</summary>
    // Abstract lagi: cangkul 2, kapak 3, pancing 4 — angkanya milik masing-masing alat.
    public abstract int EnergyCost { get; }

    // ---------- MVP 8: daya tahan ----------

    /// <summary>Banyak pemakaian sejak baru. WAJIB diisi turunan (dari toko).</summary>
    public int MaxDurability { get; }

    /// <summary>Sisa pemakaian. 0 = hancur.</summary>
    // private set: hanya Tool sendiri (SpendDurability/RestoreDurability) yang boleh mengubah sisa.
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Durability hanya bisa berkurang lewat WearOut(); luar tidak bisa menyetel angkanya.
    public int Durability { get; private set; }

    public bool IsBroken => Durability <= 0;

    /// <summary>Untuk bar daya tahan di toolbar (0..1).</summary>
    // `(float)` = cast eksplisit: pembagian dua int di C# menghasilkan int (2/5 = 0),
    // jadi sisi kiri dipaksa float dulu supaya hasilnya pecahan benar.
    public float DurabilityRatio => MaxDurability <= 0 ? 0f : (float)Durability / MaxDurability;

    /// <summary>Kurangi daya tahan 1 pemakaian.</summary>
    // private: hanya logika pakai alat di class ini yang memanggil — penjagaan enkapsulasi.
    // Math.Max(0, ...) = jangan sampai negatif.
    private void SpendDurability() => Durability = Math.Max(0, Durability - 1);

    /// <summary>Dari file simpanan.</summary>
    // Math.Clamp(a, min, max) = jepit nilai agar selalu di dalam rentang (data JSON bisa kacau).
    public void RestoreDurability(int amount) => Durability = Math.Clamp(amount, 0, MaxDurability);

    /// <summary>Turunan boleh menolak memakai daya tahan (mis. penyiram saat mengisi air).</summary>
    protected virtual bool ShouldSpendDurability(ActionContext context) => true;

    // Bagian kontrak IUsable (lihat Interfaces/IUsable.cs): alat TIDAK berkurang jumlahnya saat
    // dipakai — yang berkurang daya tahannya. Berbeda dengan Seed yang ConsumesOnUse = true.
    public bool ConsumesOnUse => false;           // alat tidak habis dipakai (daya tahannya yang berkurang)

    /// <summary>Bar daya tahan di toolbar (penyiram menimpanya dengan bar air).</summary>
    // Polymorphism dua arah: turunan Tool (WateringCan) menimpa override milik induknya lagi.
    public override float? MeterRatio => DurabilityRatio;

    /// <summary>Bar daya tahan di toolbar: hijau -> kuning -> merah sesuai sisa pemakaian.</summary>
    public override Color MeterColor
    {
        get
        {
            float r = DurabilityRatio;
            if (r > 0.5f) return Color.ForestGreen;
            if (r > 0.2f) return Color.Goldenrod;
            return Color.OrangeRed;
        }
    }

    /// <summary>Urutan tetap untuk SEMUA alat. Turunan tidak bisa mengubah urutannya.</summary>
    // Inilah TEMPLATE METHOD (lihat header atas): Use() dari kontrak IUsable.
    // Tidak virtual -> kerangka ini terkunci; turunan hanya mengisi lubang-lubangnya.
    // [MATERI 4 — Polymorphism] Template method: Use() menulis urutan tetap, lalu memanggil ApplyEffect() yang versi tiap alat berbeda.
    public ActionResult Use(ActionContext context)
    {
        // 1. Alat hancur tidak bisa dipakai lagi (harus beli baru di toko)
        if (IsBroken)
            return ActionResult.Fail($"{Name} sudah hancur. Beli yang baru di toko Bu Sari.");

        int cost = GetEnergyCost(context);

        // 2. Cek energi cukup
        if (!context.User.Stamina.CanSpend(cost))
            return ActionResult.Fail("Kamu terlalu lelah. Istirahatlah.");

        // 3. Jalankan efek khas alat
        ActionResult result = ApplyEffect(context);

        // Tertunda (pancing: kail belum dilempar) = belum ada yang terjadi, jadi belum bayar apa-apa.
        // Yang menunda (FishingState) nanti membayar sendiri: energi saat kail masuk air, WearOut() saat ikan didapat.
        if (!result.Success || result.Deferred)
            return result;

        // 4. Energi hanya berkurang kalau berhasil
        if (cost > 0)
            context.User.Stamina.Spend(cost);

        // 5. MVP 8: daya tahan berkurang 1 kalau aksi benar-benar terjadi.
        if (ShouldSpendDurability(context))
            WearOut(context.Services);

        // 6. MVP 4: efek partikel + suara di tile sasaran
        EffectKind effect = GetUseEffect(context);
        context.Services.SpawnEffect(effect, TileCenter(context.TargetTile));
        PlaySoundFor(context, effect);

        return result;
    }

    /// <summary>
    /// Daya tahan berkurang 1. Habis = alat HANCUR dan langsung hilang dari tas (harus beli lagi di toko).
    /// Public supaya pancing bisa membayarnya saat ikan benar-benar tertangkap.
    /// </summary>
    // BreakTool(this) = memanggil layanan game lewat interface IGameServices (dependency inversion,
    // konsepnya dijelaskan penuh di Core/Game.cs). `this` = objek alat ini sendiri.
    public void WearOut(IGameServices services)
    {
        SpendDurability();
        if (IsBroken)
            services.BreakTool(this);
        else if (Durability <= Math.Max(1, MaxDurability / 5))
            services.Notify($"{Name} hampir hancur ({Durability} pemakaian lagi).", false);
    }

    /// <summary>Suara khas alat. Diputar hanya kalau aksi benar-benar terjadi (bukan saat minigame tertunda).</summary>
    // switch statement klasik: cocokkan nilai `effect` satu per satu; `default` = sisanya.
    private void PlaySoundFor(ActionContext context, EffectKind effect)
    {
        switch (effect)
        {
            case EffectKind.Dirt: context.Services.PlaySound("hoe"); break;
            case EffectKind.Water: context.Services.PlaySound("water"); break;
            case EffectKind.Splash: context.Services.PlaySound("water"); break;
            case EffectKind.WoodChips: context.Services.PlaySound("wood"); break;
            case EffectKind.StoneChips: context.Services.PlaySound("stone"); break;
            default: break;
        }
    }

    /// <summary>MVP 4: partikel saat berhasil dipakai. Default: tidak ada.</summary>
    protected virtual EffectKind GetUseEffect(ActionContext context) => EffectKind.None;

    // static: milik CLASS, bukan objek — bisa dipanggil Tool.TileCenter(...) tanpa alat apa pun.
    // Dipakai juga Seed.cs (efek menanam) karena posisi tengah tile berlaku untuk semua aksi.
    // Vector2 = System.Numerics (float x,y) untuk koordinat render; Point = int untuk grid tile.
    public static Vector2 TileCenter(Point tile) =>
        new(tile.X * GameConfig.TileSize + GameConfig.TileSize / 2f, tile.Y * GameConfig.TileSize + GameConfig.TileSize / 2f);

    /// <summary>Default = EnergyCost. Boleh ditimpa kalau biayanya tergantung situasi.</summary>
    protected virtual int GetEnergyCost(ActionContext context) => EnergyCost;

    /// <summary>Efek khas alat. WAJIB ditulis turunan.</summary>
    // "Lubang" abstract dari template method Use(): isi alat dipukul, tanam, siram, atau mulai
    // memancing — masing-masing di class turunannya (Axe.cs, Seed.cs, WateringCan.cs, dst.).
    // [MATERI 7 — Abstract Class, Interface, dan Class Library] `protected abstract`: hanya turunan yang mengisi efek khas alat.
    protected abstract ActionResult ApplyEffect(ActionContext context);
}
