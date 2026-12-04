// =====================================================================
// SUMMARY — IWaterSource.cs
// Jenis: interface PENANDA / marker interface (tanpa anggota) — C# .NET 10, WinForms, GDI+
// Peran dalam proyek: label "tempat mengisi penyiram selain air". WateringCan
//   (Items/WateringCan.cs) mengecek `GetObjectAt(tile) is IWaterSource` sebelum mengisi air.
// Ketergantungan: tidak memakai tipe lain; diimplementasikan oleh Well & Fountain
//   (World/Objects/Interactives.cs).
// Materi PBO: marker interface (interface tanpa anggota, hanya "stempel tipe");
//   konsep interface: lihat Interfaces/ActionContext.cs.
// =====================================================================
namespace FarmGame.Interfaces;

// Marker interface: badannya kosong, tidak ada method yang wajib ditulis. Fungsinya hanya satu:
// membuat objek bisa dikenali lewat pengecekan tipe `is IWaterSource`. Alternatifnya enum/flag
// di dalam objek, tapi pengecekan `is` lebih ringkas dan tipe-safe.
/// <summary>Kontrak penanda (MVP 5): tempat mengisi penyiram selain air (sumur, air mancur).</summary>
public interface IWaterSource
{
    // Sengaja KOSONG: ini marker interface — "tanda" kemampuan tanpa method apa pun.
    // Kehadiran tipenya saja sudah bermakna: WateringCan mengecek `is IWaterSource`
    // (Items/WateringCan.cs) untuk tahu benda ini bisa dipakai mengisi air.
    // Alternatifnya adalah boolean flag di setiap benda, tapi dengan interface benda cukup
    // "memasang label", dan kalau nanti butuh method (mis. kecepatan isi air) tinggal diisi
    // tanpa mengubah kode pemanggil.
}
