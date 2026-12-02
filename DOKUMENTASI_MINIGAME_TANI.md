# Dokumentasi Minigame Tanaman & Hama (versi "terasa bertani")

## Tujuan

Dulu minigame berupa bar dan kotak abstrak, dan hanya muncul sekali. Sekarang anak **melakukan gerakan
yang sama dengan petani sungguhan**, langsung pada tanamannya:

- parsnip **dicabut** (tanah digoyang dulu supaya gembur),
- kembang kol **dipotong** di tangkainya,
- tomat **diputar** sampai lepas, dan seterusnya.

Adegannya kebun dilihat dari samping. Tanahnya dipotong, jadi akar dan umbi terlihat. Hasil panen
melompat ke keranjang.

- **Pertama kali** = pelajaran lengkap: cara main, "Tahukah kamu?", bintang.
- **Berikutnya** = versi cepat **setiap panen** (1–3 detik, tanpa penjelasan). Spasi = lewati.

## 13 minigame

| Tanaman / hama | Gerakan (kelas) | Benar | Salah |
|---|---|---|---|
| Parsnip | `PullWidget` (ke atas) | goyang kiri-kanan sampai "gembur", lalu tarik | tarik paksa saat tanah keras = daun putus |
| Jagung | `PullWidget` (ke bawah) | putar tongkol, lalu tarik ke bawah | ditarik tanpa diputar |
| Kentang | `ScrubWidget` | gosok gundukan tanah pelan, umbi muncul satu-satu | gosok terlalu kencang = umbi lecet |
| Kembang kol | `CutWidget` (1 sabetan) | sabet tangkai di garis putus-putus | kena bunganya |
| Labu | `CutWidget` (2 sabetan) | sabet tangkai, sisakan sedikit | kena labunya |
| Tomat | `TwistWidget` | pegang buah, putari pelan 1 putaran | memutar terlalu cepat = pecah |
| Terong | `PickWidget` | petik yang ungu mengilap | petik yang pucat |
| Cabai | `PickWidget` | petik yang merah | petik yang hijau |
| Kale | `PickWidget` | petik daun tua di luar | petik daun muda di tengah |
| Bekicot | `SnailWidget` | sibak daun, seret bekicot ke ember | dibiarkan lama = daun digigit |
| Kutu daun | `ScrubWidget` | usap kutu dengan spons, pelan | usap terlalu kencang = daun sobek |
| Burung | `ShooWidget` | klik burung sebelum sampai | burung sempat mematuk |
| Jamur | `PickWidget` | potong daun berbintik putih | potong daun sehat |

**Minigame hama memakai tanaman pemain apa adanya.** Kale yang baru setengah besar tampil setengah besar
(`Crop.SpriteKey` dikirim ke minigame).

Salah tidak pernah membuat kalah. Nyawa (hati) habis = minigame tetap selesai dengan 1 bintang.

## Kontrol

| Aksi | Mouse | Keyboard |
|---|---|---|
| Gerakkan tangan | gerakkan mouse | panah / WASD |
| Pegang / klik | tahan / klik kiri | tahan / tekan `C` |
| Mulai (pelajaran) | klik | `C` / `Enter` |
| Sudah paham / lewati versi cepat | – | `Spasi` |
| Batal (tanaman tidak berubah) | – | `X` / `Esc` |

## Alur

```text
X di tanaman matang / tanaman berhama
  -> HoeDirt: Game.RunHarvestLesson(crop, apply) / RunPestLesson(crop, hama, apply)
     -> belum pernah: CropLessonState (lengkap)  Intro -> Main -> Bintang
     -> sudah pernah: CropLessonState (cepat)    Main -> "Panen!" 0,7 detik
  -> bintang disimpan (yang terbaik tidak pernah turun), lalu apply()
```

`apply()` baru dijalankan setelah selesai. Batal = tidak ada yang hilang.

## Peta OOP (untuk dosen)

| Pilar | Di mana | Penjelasan |
|---|---|---|
| **Abstraksi** | `Farming/LessonWidget.cs` — `abstract class LessonWidget` | "Satu minigame bertani". Tidak tahu gerakannya apa; turunan wajib mengisi `Play()`, `DrawScene()`, `Done`, `Hint`. |
| **Pewarisan** | `PullWidget`, `CutWidget`, `TwistWidget`, `PickWidget`, `ScrubWidget`, `SnailWidget`, `ShooWidget` : `LessonWidget` | Semua mewarisi bintang, nyawa, kedipan, pesan, buah-terbang-ke-keranjang, serpihan. |
| **Enkapsulasi** | `Mistakes`, `Stars`, `IsFinished` (`private set`) | Hanya bisa berubah lewat `AddMistake()` / `AddSuccess()` / `Finish()`, jadi aturan bintang tidak bisa diakali. |
| | `PullWidget.Looseness`, `ScrubWidget.Spot.Dirt` | Dibaca dari luar (tes, gambar), diubah hanya oleh aturan di dalam. |
| **Polimorfisme** | `CropLessonState` memanggil `Widget.Update()` dan `Widget.Draw()` | State tidak tahu minigame apa yang jalan. `LessonWidget.Create()` memilih kelas dari `widget` di JSON. |
| **Template method** | `LessonWidget.Update()` → `Play()`; `Draw()` → `DrawScene()` | Induk menjalankan urutan tetap (efek, kedipan, lalu aturan turunan). Sama polanya dengan `Tool.Use()` → `ApplyEffect()`. |
| **Komposisi** | `LessonCanvas` | Widget "punya" kanvas untuk menggambar (`Plant`, `Sprite`, `Hand`), bukan mewarisi kode gambar. |

## Data (`Content/Data/lessons.json`)

| Kolom | Arti |
|---|---|
| `id` | kunci bintang di simpanan |
| `cropId` | tanaman; `""` = pelajaran hama |
| `pest` | `aphid` / `snail` / `crow` / `mold` (hanya hama) |
| `widget` | `Pull` / `Cut` / `Twist` / `Pick` / `Scrub` / `Snail` / `Shoo` |
| `count` | berapa kali harus berhasil (sabetan, buah, burung) |
| `pullDown` | `Pull` ke bawah (jagung) |
| `wrongAllowed` | jumlah hati |

Dicek saat game dibuka: id ganda, `widget` salah ketik, tanaman/hama tidak ada, atau dua pelajaran
untuk satu tanaman/hama = pesan error data yang jelas.

Tingkat Buku Tani (13 pelajaran × 3 = 39 bintang): Bibit 11, Muda 19 (panen +1 buah), Ahli 24.
Buku Tani (J, Tab) sekarang dua kolom. Klik baris = latihan tanpa mengubah kebun.

## HUD baru

| Bagian | Isi |
|---|---|
| Jam (kanan atas) | jendela langit bundar: warna langit ikut jam (fajar/siang/senja/malam), matahari/bulan berjalan di atas bukit; hari, titik warna musim, jam besar; papan uang kecil di bawahnya |
| Mancing | tabung tenaga berbingkai kayu, gelembung "!", panel tarik-ulur kayu dengan air bawah laut (sinar, pasir, rumput laut, gelembung), bar tegangan berlabel, tombol [C]; kartu tangkapan dengan pita judul, medali air, dan kotak "Tahukah kamu?" |
| Energi (kanan bawah) | tabung dengan lencana petir, garis tiap 25%, berdenyut merah saat < 20% |
| Toolbar | slot membulat, slot terpilih naik & memantul, nomor tombol di lencana kecil, nama alat melayang di atas slotnya |
| Ringkasan hari | kartu kertas: daftar kiriman, pendapatan dengan koin, bar energi, "Selamat pagi!" |

Semua teks HUD bergaris tepi gelap supaya terbaca di atas rumput, air, maupun malam.

## Tes

`Tests/LessonWidgetTests.cs` (10 tes) memeriksa logika tanpa gambar:

- cabut paksa = daun putus; goyang dulu lalu tarik = tercabut, 3 bintang;
- sabet di garis = terpotong; sabet di bunga = salah;
- putar pelan = tomat lepas; putar cepat = pecah;
- petik yang salah = salah; petik semua yang benar = selesai, 2 bintang;
- gosok pelan = bersih; gosok kencang = salah;
- burung dibiarkan = salah; burung diklik = terusir;
- bekicot diseret ke ember = tertangkap;
- `lessons.json` punya minigame untuk setiap tanaman dan setiap hama.

```
cd Tests
dotnet test
```
