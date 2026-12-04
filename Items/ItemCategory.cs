// =====================================================================
// SUMMARY — ItemCategory.cs
// Jenis: enum (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: daftar tetap KATEGORI barang. Setiap class item wajib menyebut
//   kategorinya (property abstract `Category` di Items/Item.cs); dipakai juga quest
//   (pola "category:fish" di Item.Matches) dan sebagai awalan nama sprite ("tool_hoe").
// Ketergantungan: dipakai oleh Items/Item.cs dan semua class item turunannya.
// Materi PBO: enum (jenis data khusus: daftar konstanta bernama).
// =====================================================================
//
// KONSEP — ENUM (enumerasi):
// (1) Apa itu: tipe data yang isinya HANYA salah satu dari daftar nilai tetap yang sudah
//     ditentukan. Di balik layar tiap nama = angka (Tool = 0, Seed = 1, dst.).
// (2) Cara kerja: `ItemCategory c = ItemCategory.Tool;` — tidak bisa diisi teks atau angka
//     sembarangan; compiler menolak nilai di luar daftar.
// (3) Mengapa dipakai di sini, bukan string "tool"/"seed": bebas typo ("toool" tidak mungkin),
//     autocomplete di IDE, dan switch/exhaustive check lebih aman.
// (4) Penerapan di kode ini: Item.Category (abstract) mengembalikan satu anggota enum di tiap
//     turunan; ToString() mengubahnya jadi teks untuk nama sprite ("Seed" -> "seed").
// (5) Kalau tidak dipakai: kategori = string bebas → salah ketik "seed " (ada spasi) tidak
//     terdeteksi compiler, baru ketahuan saat gambar sprite tidak muncul.
namespace FarmGame.Items;

/// <summary>Kategori barang. Dipakai juga sebagai awalan nama sprite ("tool_hoe").</summary>
public enum ItemCategory
{
    Tool,       // alat: cangkul, penyiram, kapak, beliung, pancing
    Seed,       // bibit
    Produce,    // hasil panen
    Resource,   // MVP 3: bahan (kayu, batu)
    Fish,       // MVP 3: ikan
    Forage      // MVP 5: barang liar (jamur, beri, bunga liar)
}
