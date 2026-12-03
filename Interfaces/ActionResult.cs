// =====================================================================
// SUMMARY — ActionResult.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: "struk" hasil sebuah aksi (pakai alat, tanam, panen, makan, bicara,
//   kirim): berhasil atau tidak + pesan opsional + tanda aksi ditunda (minigame). Item TIDAK
//   menampilkan UI sendiri; ia mengembalikan ActionResult, PlayingState yang menampilkannya.
// Ketergantungan: tidak memakai tipe lain; dikembalikan oleh IUsable.Use, IInteractable.Interact,
//   IBreakable.TakeHit, IEdible.Eat; dikonsumsi PlayingState.ShowResult → ToastQueue
//   (Core/States/PlayingState.cs) dan Tool.cs (cek Deferred sebelum mengambil energi).
// Materi PBO: static factory method, immutable object, nullable reference type (string?),
//   pemisahan tanggung jawab (logika aksi vs tampilan pesan).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>
/// Hasil sebuah aksi (pakai alat, tanam, panen, makan, kirim): berhasil atau tidak + pesan.
/// Item TIDAK menampilkan pesan sendiri. Ia cukup mengembalikan ActionResult,
/// lalu PlayingState yang menampilkannya lewat ToastQueue.
/// </summary>
public class ActionResult
{
    // IMMUTABLE OBJECT: semua property get-only; nilai ditetapkan SEKALI di constructor dan
    // tidak bisa diubah siapa pun setelahnya. Untungnya: hasil aksi tidak bisa "dibajak"
    // di tengah jalan (mis. dikoreksi penerima agar terlihat sukses), dan objek boleh
    // dibagikan bebas. Kalau butuh nilai lain, buat objek BARU — jangan ubah yang lama.
    public bool Success { get; }
    // `string?` = NULLABLE REFERENCE TYPE (fitur C# 8+): tanda ? memberi tahu compiler bahwa
    // nilai boleh null (tidak ada pesan). Dengan itu, compiler memperingatkan kalau ada kode
    // memakai Message tanpa mengecek null dulu. Sebelum C# 8, string apa pun bisa diam-diam
    // null dan meledak saat dipakai (NullReferenceException).
    public string? Message { get; }   // null = tidak perlu menampilkan pesan

    /// <summary>
    /// Aksi belum terjadi sekarang: pemain sedang membuka minigame, dan perubahan dunia
    /// baru dijalankan setelah minigame selesai. Kalau dibatalkan, tidak ada yang berubah.
    /// </summary>
    public bool Deferred { get; }

    // Satu-satunya cara mengisi data. `deferred = false` = OPTIONAL PARAMETER dengan nilai
    // default, jadi pembuat hasil biasa tidak perlu menulisnya.
    public ActionResult(bool success, string? message, bool deferred = false)
    {
        Success = success;
        Message = message;
        Deferred = deferred;
    }

    // POLA: STATIC FACTORY METHOD.
    // (1) Apa: method STATIC yang membuat & mengembalikan objek dengan NAMA bermakna.
    // (2) Cara kerja: dipanggil lewat kelas (bukan objek), mis. ActionResult.Fail("...") —
    //     keyword static membuatnya milik kelas, seperti Program.Main() (lihat Program.cs).
    // (3) Mengapa dipakai: `new ActionResult(false, "Tasmu penuh")` memaksa pembaca
    //     menghafal arti tiap argument; `ActionResult.Fail("Tasmu penuh")` langsung terbaca.
    //     Selain itu aturan (Fail selalu success=false, Ok message-nya boleh null) ditulis
    //     SEKALI di sini, bukan tersebar di ratusan pemanggil.
    // (4) Penerapan: dipakai luas — Npc.cs (`return ActionResult.Fail("Tasmu penuh...")`),
    //     FishingRod.cs (Defer() saat pancing dipakai), BackpackState.cs, PlayingState.cs.
    // (5) `=> new(...)` = expression-bodied method: badan satu ekspresi saja, sama artinya
    //     dengan `return new ActionResult(false, null);`.
    //     Target-typed `new(...)` (C# 9+) = compiler tahu tipenya dari return type method.
    // Ringkasan empat "pabrik": None = diam saja; Ok = sukses (pesan boleh ada/tidak);
    // Fail = gagal + pesan wajib; Defer = sukses tapi DITUNDA sampai minigame selesai
    // (dipakai FishingRod → Tool.cs:127 menghentikan efek dini; PlayingState.cs:176 menunda).

    /// <summary>Tidak terjadi apa-apa, tanpa pesan.</summary>
    public static ActionResult None() => new(false, null);

    public static ActionResult Ok(string? message = null) => new(true, message);

    public static ActionResult Fail(string message) => new(false, message);

    /// <summary>Menunggu minigame. Jangan tampilkan pesan, jangan lakukan efek apa pun dulu.</summary>
    public static ActionResult Defer() => new(true, null, deferred: true);
}
