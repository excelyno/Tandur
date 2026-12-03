// =====================================================================
// SUMMARY — IDrawable.cs
// Jenis: interface (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kontrak "bisa digambar ke layar". Renderer mengumpulkan semua objek
//   bertipe IDrawable, mengurutkannya dengan DrawOrder, lalu menggambar satu per satu
//   (teori interface lengkap: lihat Interfaces/ActionContext.cs).
// Ketergantungan: memakai Graphics (GDI+) dan IAssetProvider (Rendering/IAssetProvider.cs —
//   interface lain, pemberi sprite); DIIMPLEMENTASIKAN oleh GameObject (abstract, base semua
//   objek dunia, Entities/GameObject.cs: `class GameObject : IUpdatable, IDrawable`) sehingga
//   SEMUA objek dunia otomatis punya kemampuan ini; DIPANGGIL oleh Renderer (Rendering/Renderer.cs)
//   untuk depth-sort per frame.
// Materi PBO: interface & kontrak, polymorphism via interface, interface segregation,
//   komposisi kemampuan (satu class, banyak interface).
// =====================================================================
namespace FarmGame.Interfaces;

/// <summary>Kontrak: sesuatu yang bisa digambar di dunia game.</summary>
public interface IDrawable
{
    /// <summary>Urutan gambar. Nilai kecil digambar duluan (berada di belakang).</summary>
    // Didefinisikan di GameObject sebagai `virtual int DrawOrder => (int)Bounds.Bottom`
    // (y-sort: makin ke bawah layar, makin "di depan" — ala top-down game). Turunan boleh
    // override: Butterfly.cs => int.MaxValue (selalu paling atas), Bird saat terbang.
    int DrawOrder { get; }

    // Graphics g = kanvas GDI+ tempat menggambar (lihat Rendering/Renderer.cs: double
    // buffering). IAssetProvider = interface LAIN (pemberi sprite) — contoh interface
    // segregation: "bisa digambar" dan "punya aset" adalah dua kontrak berbeda.
    void Draw(Graphics g, IAssetProvider assets);
}
