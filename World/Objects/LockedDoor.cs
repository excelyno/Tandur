// =====================================================================
// SUMMARY — LockedDoor.cs
// Jenis: class LockedDoor : Door (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: pintu rumah warga yang TIDAK bisa dimasuki. Ia memakai kerangka Door
//   (sprite, deteksi kedekatan) tetapi mematikan pembukaan otomatis dan mengubah aksi X menjadi
//   pesan dari warga/rumah.
// Ketergantungan: mewarisi Door (World/Objects/FarmhouseDoor.cs); mengimplementasikan
//   IInteractable lewat induk; memakai ActionContext/ActionResult; dipakai
//   World/Locations/Town.cs; saudara se-induk FarmhouseDoor.
// Materi PBO: inheritance, override, polymorphism, encapsulation readonly field, interface
//   (lewat Door). Teori interface: Interfaces/ActionContext.cs.
// Materi kuliah (referensi): 3 Inheritance dan Class Diagram; 4 Polymorphism; 5 Enkapsulasi (Encapsulation); 7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.World.Objects;

/// <summary>Pintu rumah warga. Belum bisa masuk, jadi diperiksa (X) hanya memberi pesan.</summary>
// [MATERI 3 — Inheritance dan Class Diagram] LockedDoor : Door — memakai ulang sprite & deteksi pemain dari induk, hanya mengganti dua abstract/virtual member.
public class LockedDoor : Door
{
    // Pesan disimpan sekali saat pembuatan dan tidak bisa diubah (readonly + private).
    private readonly string _message;

    public LockedDoor(Point tile, string message) : base(tile)
    {
        _message = message;
    }

    // [MATERI 4 — Polymorphism] Override virtual OpensWhenNear: walaupun pemain dekat, sprite pintu tetap tertutup (bedanya dengan FarmhouseDoor).
    protected override bool OpensWhenNear => false;

    public override string InteractLabel(Player player) => "Ketuk";

    // [MATERI 4 — Polymorphism] Override Interact: variabel Door yang sama kini menjawab X dengan pesan, bukan warp.
    public override ActionResult Interact(ActionContext context) => ActionResult.Fail(_message);
}
