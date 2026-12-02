# Dokumentasi: Game Lebih Hidup + Panel Admin

Tujuan: game terasa hidup untuk anak-anak (gerak, suara, reaksi), bisa dimainkan dengan mouse,
dan punya panel admin untuk presentasi. Semua bagian baru sengaja dibangun di atas 4 pilar OOP.

## Cara menjalankan untuk presentasi

| Cara | Panel admin |
|---|---|
| Jalankan dari Visual Studio (F5, debugger terpasang) | Bisa (F9) |
| `dotnet run -- --admin` atau `FarmGame.exe --admin` | Bisa (F9) |
| Dobel-klik `FarmGame.exe` biasa (pemain anak) | Tidak bisa — tidak ada uang gratis |

Tekan **F9** di dalam game, lalu klik tombolnya:

| Tombol | Fungsi |
|---|---|
| +1 Jam | Jam maju 1 jam |
| Hari Berikutnya | Tidur lewat jalur yang sama dengan kasur (jual kiriman, tanaman tumbuh, simpan otomatis) |
| Jam Berhenti | Saklar: jam berhenti (tidak pingsan jam 2 pagi) |
| Musim Berikutnya | Lompat ke tanggal 1 musim berikutnya. Tanaman di luar musim mati besok pagi (pelajaran musim) |
| Siram Semua | Siram semua petak |
| Tumbuh +1 Hari | Siram lalu tumbuh 1 hari |
| Siap Panen Semua | Siram lalu tumbuh sampai matang |
| Tumbuh Cepat | Saklar: tanaman **yang disiram** tumbuh 1 hari tiap 1 jam game |
| Datangkan Hama | Hama datang ke satu tanaman (untuk menunjukkan minigame hama) |
| Ikan Langsung Gigit | Saklar: ikan menggigit tanpa menunggu |
| +500 Uang / +5 Semua Bibit | Barang untuk demo toko & menanam |

Cheat lama F4–F7 dihapus; semuanya pindah ke panel ini.

## Memancing (baru)

1. **Tahan** C / klik kiri dengan pancing → bar tenaga naik-turun. **Lepas** → kail dilempar 1–4 tile.
2. Kail terbang melengkung, jatuh "plung!" ke air (jatuh di tanah = gagal, gratis).
3. Bayangan ikan berenang. Kail bergetar kecil = ikan cuma mencicipi. **Sabar**, jangan tarik!
4. Kail tenggelam, air muncrat, layar bergetar, tanda **!** → tekan C cepat.
5. **Tarik-ulur**: tahan = gulung (ikan mendekat, senar tegang), lepas = ulur. Merah terlalu lama = putus, biru terlalu lama = lepas.
6. Ikan melompat ke tangan, pemain mengangkatnya, kartu ikan muncul: nama, ukuran (cm), gaya melawan, dan fakta untuk anak.

Energi dibayar saat kail masuk air. Daya tahan pancing berkurang hanya saat ikan didapat.

## Bertani (lebih hidup)

- Badan pemain tertekan (squash) setiap alat menghantam.
- Tanaman bergoyang tertiup angin, bergoyang senang saat disiram, muncul "pop" saat ditanam.
- Pagi hari, tanaman yang tumbuh semalam "pop" + berkilau saat kebun dibuka.
- Tanaman matang naik-turun dan berkilau supaya anak tahu "ini siap panen".
- **Mouse**: tunjuk salah satu dari 8 tile di sekitar pemain → kursor pindah ke sana, pemain menoleh, klik = pakai alat di tile itu. Klik kanan = periksa/panen tile itu.

Panen & hama sekarang berupa gerakan nyata (cabut, potong, putar, petik, gosok, ambil bekicot, usir burung),
lengkap dengan HUD baru: lihat `DOKUMENTASI_MINIGAME_TANI.md`.

## Pose badan pemain (baru)

Badan pemain sekarang ikut beraksi, bukan hanya ikon alatnya:

| Pose | Sprite | Dipakai saat |
|---|---|---|
| `Raise` | `player_{arah}_raise` | ancang-ancang alat, mengisi tenaga lempar pancing |
| `Strike` | `player_{arah}_strike` | alat menghantam (kaki kuda-kuda), menanam bibit, melempar kail |
| `Hold` | `player_{arah}_hold` | menyiram, memegang pancing, tarik-ulur, makan |
| `Cheer` | `player_{arah}_cheer` | dapat ikan (dua tangan ke atas) |

- Sprite dibuat `Tools/generate_assets.py` (`make_action_poses`). Titik tangan tiap pose dicatat di
  `Entities/ActionPose.cs` dan harus sama dengan lengan di script.
- Ayunan alat 3 babak: ancang-ancang (melambat di puncak) → hantam (sedikit kebablasan lalu kembali)
  → kembali pelan. Badan meregang saat ancang-ancang, gepeng + condong saat menghantam.
- Alat selalu menempel di tangan (`Rendering/HeldItem.cs`): ikon alat yang aslinya miring 45° diputar balik,
  dan titik putarnya = gagang. Dulu alat terlihat terbalik karena miring 45° ini belum dihitung.
- Memancing: badan berganti pose per langkah, condong saat melempar, kaget saat ikan menggigit,
  tertarik ke depan saat ikan menghentak, bergetar saat senar hampir putus, bersorak saat dapat ikan.
  Joran memakai sprite `held_fishing_rod` (tanpa senar menggantung; senar digambar kode).

## Peta OOP (untuk dosen)

| Pilar | Di mana | Penjelasan singkat |
|---|---|---|
| **Abstraksi** | `Animation/Tween.cs` — `abstract class Tween` | "Sesuatu yang berubah selama N detik". Tidak tahu efeknya apa. |
| | `Fishing/FishBehavior.cs` — `abstract class FishBehavior` | "Cara ikan melawan". `PullAt()` wajib diisi turunan. |
| | `Admin/AdminCommand.cs` — `abstract class AdminCommand` | "Satu tombol admin". `Execute()` wajib diisi turunan. |
| **Pewarisan** | `PopTween`, `HopTween`, `WiggleTween`, `SquashTween` : `Tween` | Semua mewarisi jam & `IsDone` dari `Tween`. |
| | `CalmFish`, `DartFish`, `JumperFish`, `DiverFish` : `FishBehavior` | Satu kelas per gaya ikan. |
| | 12 perintah (`SkipHourCommand`, `RipenAllCommand`, ...) : `AdminCommand` | Satu kelas per tombol. |
| **Enkapsulasi** | `ReelFight` | `Distance`, `Tension`, `IsSnapped` hanya `private set`; aturan putus/lepas tersembunyi di dalam. |
| | `Tween.ElapsedSeconds` | Hanya Tween sendiri yang memajukan jamnya. |
| | `AdminSettings` | Saklar hanya bisa diubah lewat `Toggle...()`. |
| | `HoeDirt.GrowNow()` / `TryStartPest()` | Admin tidak mengubah tanaman langsung; aturan air & hama tetap dijaga petak tanah. |
| **Polimorfisme** | `Animator.Update()` → `tween.ApplyTo(pose)` | Satu loop, setiap tween punya efek sendiri. |
| | `ReelFight.Update()` → `_behavior.PullAt(t)` | Tarik-ulur tidak tahu ikan apa; tiap gaya menarik berbeda. `JumperFish` juga menimpa `IsJumpingAt()`. |
| | `AdminPanel.HandleClick()` → `command.Execute(game)` | Panel memanggil tombol apa pun dengan cara yang sama. `IsOn()` virtual: hanya saklar yang menimpanya. |
| **Komposisi** (bonus) | `Character.Body`, `HoeDirt._plant`, `FishingState.CardAnimator` | Benda "punya" Animator, bukan mewarisi animasi. |

Perbaikan kecil: dulu `Tool` memeriksa `this is FishingRod` untuk suara (melanggar polimorfisme).
Sekarang pancing mengembalikan hasil "tertunda" (`ActionResult.Defer()`), dan `Tool.Use()` tidak membayar apa pun
untuk hasil tertunda — tanpa memeriksa jenis alat.

## Data

`Content/Data/fish.json` punya kolom baru: `behavior` (calm/dart/jumper/diver), `minSize`, `maxSize` (cm), `fact`.
Salah ketik `behavior` = pesan error data yang jelas saat game dibuka.

## Tes

```
cd Tests
dotnet test
```

12 tes untuk logika murni: tarik-ulur (putus, lepas, tertangkap, batas angka), gaya ikan, dan tween.

## Belum dikerjakan (ronde berikut)

- Pose sprite baru pemain (melempar, mengangkat ikan) di `generate_assets.py` — sekarang memakai squash/hop pada sprite lama + pancing yang berputar.
- Suara baru (`plop`, `bite`, `snap`) di `procedural_audio.py` — sekarang memakai suara yang sudah ada.
- Buku Ikan di jurnal, hasil panen terbang ke tas, tanaman bergoyang saat dilewati.
