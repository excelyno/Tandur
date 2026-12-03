// =====================================================================
// SUMMARY — SavedObjectFactory.cs
// Jenis: static class (factory) (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: kebalikan ISaveable.ToSave() — menerima ObjectSave dari file lalu membuat objek dunia
//   konkret (pohon, batu, tanah dicangkul, barang liar, ...). Jenis baru cukup ditambah satu `case`.
// Ketergantungan: memakai ObjectSave (Saving/ObjectSave.cs), CropDatabase/CropData/Crop (Data/, Farming/),
//   WorldObject beserta turunannya (World/Objects/, World/WorldObject.cs), Forage.ItemIds, HazardKind
//   (Farming/), dan ISaveable (Interfaces/ — arah sebaliknya); dipakai oleh SaveSystem.RestoreObjects.
// Materi PBO: factory method, switch + polymorphism objek, komposisi, validasi di batas kepercayaan
//   (Enum.IsDefined, Contains), static class, nullable return.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 4 Polymorphism;
//   5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation;
//   7 Abstract Class, Interface, dan Class Library
// =====================================================================
namespace FarmGame.Saving;

// [MATERI 7 — Abstract Class, Interface, dan Class Library] `static class` = utilitas tanpa objek; pola yang sama dipakai FishBehavior.FromName() (Fishing/) untuk memilih gaya dari teks.
// Kebalikan dari ISaveable.ToSave() (Interfaces/ISaveable.cs): yang disimpan benda dunia, yang dikembalikan di sini benda dunia lagi.
/// <summary>
/// "Pabrik" kebalikan ISaveable.ToSave(): ObjectSave dari file -> objek dunia (MVP 5).
/// Jenis baru yang bisa disimpan cukup ditambah satu baris di sini.
/// </summary>
public static class SavedObjectFactory
{
    // [MATERI 4 — Polymorphism] Satu tanda tangan `Create`, hasilnya bermacam tipe konkret (Tree/Pine/Rock/HoeDirt/...), ditentukan oleh `Kind` saat runtime — pemanggil hanya memegang tipe umum WorldObject?.
    // Tipe `WorldObject?` (nullable): null berarti baris file dilewati, bukan error.
    public static WorldObject? Create(ObjectSave save, CropDatabase crops)
    {
        Point tile = save.Tile;
        // Kind berasal dari file = batas kepercayaan; hanya string yang dikenal yang boleh menjadi objek.
        switch (save.Kind)
        {
            case "tree": return new Tree(tile);
            case "pine": return new Pine(tile);
            case "rock": return new Rock(tile);
            case "twig": return new Twig(tile);
            case "pebble": return new Pebble(tile);
            // [MATERI 5 — Enkapsulasi (Encapsulation)] Angka dari file diterjemahkan ke argumen konstruktor; `== 1` mengubah 0/1 menjadi bool secara eksplisit.
            case "stump": return new TreeStump(tile, save.Get("pine") == 1, save.Get("age"));
            // [MATERI 5 — Enkapsulasi (Encapsulation)] Whitelist: id barang liar harus ada di Forage.ItemIds, kalau tidak null supaya item asing tidak masuk ke dunia.
            case "forage": return Forage.ItemIds.Contains(save.Text) ? new Forage(tile, save.Text) : null;
            case "hoedirt":
            {
                // [MATERI 6 — Association, Composition, dan Aggregation] Komposisi: HoeDirt memiliki Crop; CropDatabase dipakai hanya untuk mencari CropData dari id di file.
                HoeDirt dirt = new(tile);
                CropData? data = crops.All.FirstOrDefault(c => c.Id == save.Text);
                Crop? crop = data == null ? null : new Crop(data, save.Get("days"), save.Get("dead") == 1);
                // [MATERI 5 — Enkapsulasi (Encapsulation)] Enum.IsDefined menolak angka HazardKind yang tidak sah sebelum di-cast — mencegah enum tak valid masuk ke game.
                HazardKind hazard = Enum.IsDefined(typeof(HazardKind), save.Get("hazard"))
                    ? (HazardKind)save.Get("hazard")
                    : HazardKind.None;
                dirt.Restore(save.Get("watered") == 1, crop, hazard, save.Get("hazardDays"), save.Get("penalty") == 1);
                return dirt;
            }
            default:
                return null;   // jenis tidak dikenal (file dari versi lain): dilewati
        }
    }
}
