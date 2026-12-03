// =====================================================================
// SUMMARY — ActionContext.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: bungkusan data (parameter object) yang membawa SEMUA informasi sebuah
//   aksi pemain: siapa pelakunya, di lokasi mana, tile tujuan, dan layanan game yang boleh
//   dipakai. Satu parameter ini cukup untuk IUsable.Use, IInteractable.Interact, TakeHit.
// Ketergantungan: memakai Player (Entities/Player.cs), GameLocation (World/GameLocation.cs),
//   IGameServices (Interfaces/IGameServices.cs); dibuat oleh Player (Entities/Player.cs:
//   `new ActionContext(this, Location, TargetTile, services)`); dikonsumsi oleh alat, NPC,
//   pintu, tanaman, dan benda lain lewat context.User / context.Location / context.TargetTile.
// Materi PBO: TEORI INTERFACE LENGKAP (rumah utamanya di file ini — dirujuk semua file
//   Interfaces/ lain), parameter object, immutability.
// Materi kuliah (referensi): 4 Polymorphism; 6 Association, Composition, dan Aggregation;
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Interfaces;

// ============================================================================
// MATERI: INTERFACE — TEORI LENGKAP (rumah utama; file lain cukup merujuk ke sini)
// [MATERI 7 — Abstract Class, Interface, dan Class Library] Kontrak, implementasi, multiple interface, dan interface segregation dijelaskan di sini.
// ============================================================================
// 1) APA ITU INTERFACE?
//    Interface adalah KONTRAK kemampuan: daftar tanda tangan method/property TANPA isi.
//    Ia menjawab "APA YANG BISA DILAKUKAN", bukan "BAGAIMANA melakukannya". Bedanya dengan
//    class: class menyimpan state + implementasi; interface hanya daftar janji.
//    Nama interface di C# lazim diawali huruf "I" (IUsable, IEdible, IDrawable, ...).
//
// 2) CARA MEMAKAINYA (implementasi):
//    Kelas menulis `NamaKelas : IInterface` lalu WAJIB menyediakan isi SEMUA anggotanya —
//    ada yang kurang, program tidak bisa di-compile (janji tidak ditepati).
//    Satu class C# hanya boleh punya SATU base class, tapi boleh mengimplementasikan BANYAK
//    interface sekaligus. Contoh nyata: ShippingBin : WorldObject, IInteractable,
//    IShippingContainer (World/Objects/ShippingBin.cs). Inilah cara sebuah kelas "mewarisi
//    banyak kemampuan sekaligus" tanpa masalah multiple inheritance.
//
// 3) POLYMORPHISM VIA INTERFACE:
//    Variabel/parameter bertipe interface bisa menampung objek kelas APA PUN yang meng-
//    implementasikannya. Saat method dipanggil, yang berjalan adalah versi milik objek ASLI
//    (dynamic dispatch) — pemanggil tidak perlu tahu kelas konkretnya. Contoh di kode:
//    World/GameLocation.cs menyaring objek dengan `if (obj is IDayUpdatable dayUpdatable)`
//    lalu memanggil dayUpdatable.OnNewDay(...): tunggul, tanah dicangkul, dan benda lain
//    merespons dengan caranya masing-masing, dan GameLocation tidak mengenal semuanya.
//    Pola `x is IInterface v` (pattern matching) = cek kemampuan + cast + buat variabel
//    sekaligus; kalau x bukan tipe itu, hasilnya false dan tidak terjadi apa-apa.
//
// 4) INTERFACE SEGREGATION PRINCIPLE (ISP):
//    "Klien tidak boleh dipaksa bergantung pada method yang tidak ia pakai."
//    Penerapan di folder ini: daripada SATU interface raksasa (bisa dipukul + bisa dimakan +
//    bisa digambar + ...), kontrak dipecah jadi banyak interface KECIL yang spesifik
//    (IBreakable, IEdible, IDrawable, IBumpable, ...). Objek hanya memasang label kemampuan
//    yang benar-benar dimilikinya: Bush bisa IBumpable tapi tidak IBreakable; pohon
//    IBreakable tapi tidak IEdible. Pemanggil pun bergantung pada kemampuan sesempit mungkin
//    (BreakingTool.cs hanya tahu IBreakable, tidak tahu seluruh kelas Tree).
//    Untungnya: kode mudah dibaca, mudah diganti, dan menambah kemampuan baru tidak
//    mengubah interface lama.
//
// 5) VARIAN KHUSUS di folder ini:
//    - Marker interface: interface KOSONG, hanya "stempel tipe" — contoh IWaterSource.cs.
//    - Default interface member: anggota interface yang sudah punya isi default, boleh
//      di-override pengimplementasi — contoh IInteractable.InteractLabel (C# 8+).
//    Daftar semua kontrak + siapa pengimplementasinya ada di header masing-masing file.
// ============================================================================

// POLA: PARAMETER OBJECT.
// (1) Apa: menggabungkan beberapa parameter yang selalu muncul BERSAMA menjadi satu objek.
// (2) Cara kerja: Player membuat SATU ActionContext lalu meneruskannya ke semua aksi.
// (3) Mengapa di sini: Use/Interact/TakeHit semuanya butuh hal yang sama (siapa pelakunya,
//     di lokasi mana, tile apa, layanan apa). Tanpa parameter object, tiap method butuh 4
//     parameter, dan tiap layanan baru berarti menambah parameter BARU di semua tanda tangan.
//     Dengan bungkusan, menambah data cukup di kelas ini — signature method lain tetap.
// (4) Penerapan: hanya Player yang membuatnya (Entities/Player.cs, method UseSelectedItem &
//     Interact); penerima membacanya lewat context.TargetTile dst. tanpa tahu dari mana
//     datanya berasal — alat tidak tahu tombol apa yang memicu, NPC tidak tahu arah hadap.
// (5) Kalau tidak dipakai: signature jadi panjang (Use(Player p, GameLocation l, Point t,
//     IGameServices s)) dan berubah-ubah setiap ada data baru di semua pengimplementasi.
//
// IMMUTABLE: semua property get-only dan hanya diisi lewat constructor. Setelah dibuat,
// isinya tidak bisa diubah siapa pun, sehingga aman dibagikan ke banyak objek selama aksi
// (pola yang sama dipakai ActionResult.cs).

/// <summary>
/// Paket data untuk sebuah aksi: siapa pelakunya, di lokasi mana, tile mana yang dituju,
/// dan layanan game apa yang boleh dipakai. Satu parameter ini cukup untuk semua aksi.
/// </summary>
// [MATERI 6 — Association, Composition, dan Aggregation] ActionContext membawa referensi Player, GameLocation, dan IGameServices — contoh association antarobjek.
// [MATERI 7 — Abstract Class, Interface, dan Class Library] `IGameServices` di sini adalah tipe interface, bukan class konkret.
public class ActionContext
{
    // Siapa yang melakukan aksi (selalu pemain). Penerima bisa membaca tas, arah hadap,
    // atau posisi pelakunya tanpa membaca input keyboard sendiri.
    public Player User { get; }
    // Lokasi tempat aksi terjadi; lewat inilah aksi membaca/mengubah peta (GetObjectAt dll.).
    public GameLocation Location { get; }
    // Tile yang dituju = tile di depan pemain (diarahkan Player.TargetTile). Alat bekerja ke sini.
    public Point TargetTile { get; }
    // Pintu layanan game — dependency inversion/service locator: lihat Interfaces/IGameServices.cs.
    public IGameServices Services { get; }

    // Satu-satunya pintu masuk data: constructor mengisi semua property sekali lalu diam.
    public ActionContext(Player user, GameLocation location, Point targetTile, IGameServices services)
    {
        User = user;
        Location = location;
        TargetTile = targetTile;
        Services = services;
    }
}
