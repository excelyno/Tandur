// =====================================================================
// SUMMARY — ISaveable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak benda dunia yang berubah selama bermain sehingga wajib ikut
//   disimpan ke file save. SaveSystem hanya tahu interface ini — tidak tahu pohon, tanah,
//   atau barang liar satu per satu (teori interface lengkap: lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai ObjectSave (Saving/ObjectSave.cs); DIIMPLEMENTASIKAN oleh
//   BreakableScenery, TreeStump, Forage, HoeDirt (World/Objects/); DIPANGGIL oleh
//   SaveSystem.cs (simpan: `OfType<ISaveable>().Select(o => o.ToSave())`; muat: buang semua
//   ISaveable lalu buat ulang lewat SavedObjectFactory).
// Materi PBO: interface & kontrak, polymorphism via interface, serialisasi (foto kondisi).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>
/// Kontrak (MVP 5): benda dunia yang bisa berubah selama bermain (pohon ditebang, tanah dicangkul, barang liar)
/// dan karena itu harus ikut disimpan. Saat dimuat, semua ISaveable dari map dibuang lalu dibuat ulang dari file.
/// </summary>
public interface ISaveable
{
    // Mengubah keadaan benda sekarang menjadi objek data sederhana (ObjectSave, Saving/ObjectSave.cs)
    // yang mudah ditulis ke file save — "foto" kondisi, bukan referensi objek hidup.
    ObjectSave ToSave();
}
