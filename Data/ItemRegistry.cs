// =====================================================================
// SUMMARY — ItemRegistry.cs
// Jenis: class "pabrik" item — pola Factory (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: satu-satunya tempat membuat objek Item dari Id teks ("hoe", "parsnip").
//   Bibit & hasil panen dibuat otomatis dari CropDatabase, ikan dari FishDatabase, jadi
//   menambah tanaman/ikan baru di JSON tidak perlu mengubah file ini.
// Ketergantungan: memakai CropDatabase & FishDatabase (Data/), kelas-kelas Items/
//   (BackpackUpgrade, Hoe, WateringCan, Axe, Pickaxe, FishingRod, Resource, Forageable, Seed,
//   Produce, Fish), GameConfig, GameDataException; dipakai oleh Core/Game.cs (properti Items,
//   diekspos juga lewat IGameServices.Items) dan Core/States/ShopState.cs (beli barang).
// Materi PBO: pola factory, polymorphism (mengembalikan Item abstrak dari banyak subclass),
//   komposisi database, exception kustom (lihat Data/GameDataException.cs).
// =====================================================================
namespace FarmGame.Data;

/// <summary>
/// "Pabrik" item: membuat objek Item dari Id teks.
/// Kode lain cukup panggil Create("parsnip_seeds") tanpa perlu tahu kelas konkretnya.
/// </summary>
public class ItemRegistry
{
    // Komposisi (has-a): registry MEMILIKI referensi dua database — id "parsnip" ditanya
    // ke CropDatabase, id "sardine" ditanya ke FishDatabase.
    // Registry bergantung (komposisi/has-a) pada dua database: bibit & hasil panen berasal dari
    // crops.json, ikan dari fish.json. Keduanya diisi sekali lewat constructor (dari Core/Game.cs).
    private readonly CropDatabase _crops;
    private readonly FishDatabase _fish;

    public ItemRegistry(CropDatabase crops, FishDatabase fish)
    {
        _crops = crops;
        _fish = fish;
    }

    // FACTORY METHOD: menerima id teks, mengembalikan objek dari SUBCLASS mana pun yang cocok.
    // Tipe balikan Item (kelas abstrak, lihat Items/Item.cs) — inilah polymorphism: pemanggil
    // tidak perlu tahu kelas konkret, cukup memakai anggota milik Item.
    // Rantai `if (id == ...)` = cara paling sederhana memetakan id → subclass; masih mudah
    // dibaca untuk jumlah item ini.
    /// <summary>Selalu membuat objek BARU (penting untuk alat yang punya isi, misalnya air penyiram).</summary>
    public Item Create(string id)
    {
        // Setiap panggilan membuat instance BARU. Penting: WateringCan punya "isi air" sendiri;
        // kalau satu objek dipakai bersama, air di satu alat bisa muncul di alat lain.
        // MVP 9: upgrade tas (3 level). Bukan barang: dibeli = tas langsung diperbesar Shop.
        if (id == "backpack_l1") return new BackpackUpgrade("backpack_l1", "Tas Besar",
            "Perbesar tas dari 12 jadi 18 slot. Isi tasmu tetap aman.",
            GameConfig.BackpackL1Slots - GameConfig.BackpackBaseSlots, GameConfig.BackpackL1Price, "backpack_small");
        if (id == "backpack_l2") return new BackpackUpgrade("backpack_l2", "Tas Raksasa",
            "Perbesar tas dari 18 jadi 24 slot. Untuk petani sejati.",
            GameConfig.BackpackL2Slots - GameConfig.BackpackL1Slots, GameConfig.BackpackL2Price, "backpack_large");

        // Alat
        if (id == "hoe") return new Hoe();
        if (id == "watering_can") return new WateringCan();
        if (id == "axe") return new Axe();
        if (id == "pickaxe") return new Pickaxe();
        if (id == "fishing_rod") return new FishingRod();

        // Bahan
        if (id == "wood") return new Resource("wood", "Kayu", "Bahan bangunan dari pohon.", 2);
        if (id == "stone") return new Resource("stone", "Batu", "Bahan bangunan dari bebatuan.", 2);

        // MVP 5: barang liar dari padang
        if (id == "mushroom") return new Forageable("mushroom", "Jamur Kuping", "Tumbuh di tanah lembap dekat pohon.", 35, 25);
        if (id == "berries") return new Forageable("berries", "Beri Hutan", "Manis dan sedikit asam. Burung juga suka.", 25, 15);
        if (id == "wildflower") return new Forageable("wildflower", "Bunga Liar", "Bunga kuning cerah dari padang. Cocok jadi hadiah.", 30, 5);

        // Bibit dan hasil panen: dibuat otomatis dari crops.json (data-driven).
        // Satu tanaman menghasilkan DUA id: SeedId (bibit) dan Id (hasil panennya).
        foreach (CropData crop in _crops.All)
        {
            if (id == crop.SeedId) return new Seed(crop);   // "parsnip_seeds"
            if (id == crop.Id) return new Produce(crop);    // "parsnip"
        }

        // Ikan: dari fish.json
        foreach (FishData fish in _fish.All)
        {
            if (id == fish.Id) return new Fish(fish);
        }

        // Id tidak dikenal = error data (bukan return null): kesalahan ketik id langsung
        // ketahuan dengan pesan yang jelas. Lihat Data/GameDataException.cs.
        throw new GameDataException($"Item '{id}' tidak terdaftar.");
    }
}
