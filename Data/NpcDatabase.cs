// =====================================================================
// SUMMARY — NpcDatabase.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: memuat data warga desa (nama, dialog harian, dsb.) dari JSON sekali di awal,
//   memvalidasinya, lalu menyediakan pencarian NpcData berdasarkan Id.
// Ketergantungan: memakai JsonDataFile (Data/JsonDataFile.cs), NpcData (Social/NpcData.cs),
//   GameDataException (Data/GameDataException.cs); dibuat oleh Game (Core/Game.cs) dari file
//   Content/Data/npcs.json; dipakai UI jurnal (UI/JournalMenu.cs).
// Materi PBO: pola "database" sama dengan CropDatabase — komposisi Dictionary + validasi data.
// =====================================================================
namespace FarmGame.Data;

/// <summary>Kumpulan data warga dari npcs.json.</summary>
public class NpcDatabase
{
    // Dictionary by Id — pola yang sama persis dengan CropDatabase (lihat Data/CropDatabase.cs):
    // data dibaca sekali, dicari cepat berkali-kali.
    private readonly Dictionary<string, NpcData> _npcs = new();

    public IReadOnlyCollection<NpcData> All => _npcs.Values;

    // path dari Core/Game.cs: new NpcDatabase(DataPath("npcs.json")) → file Content/Data/npcs.json.
    public NpcDatabase(string path)
    {
        string fileName = Path.GetFileName(path);
        foreach (NpcData npc in JsonDataFile.ReadList<NpcData>(path))
        {
            if (npc.DailyLines.Count == 0)
                throw new GameDataException($"{fileName}: '{npc.Id}' belum punya dailyLines.");
            if (_npcs.ContainsKey(npc.Id))
                throw new GameDataException($"{fileName}: id warga '{npc.Id}' ganda.");
            _npcs.Add(npc.Id, npc);
        }
    }

    public bool Contains(string id) => _npcs.ContainsKey(id);

    public NpcData Get(string id)
    {
        if (!_npcs.ContainsKey(id))
            throw new GameDataException($"Warga '{id}' tidak ada di npcs.json.");
        return _npcs[id];
    }
}
