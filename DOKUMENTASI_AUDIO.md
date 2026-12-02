# Modul Audio Prosedural (SFX Manusiawi)

Blueprint + dokumentasi modul `Tools/procedural_audio.py`.
Tujuan: efek suara yang di-generate otomatis **tidak terdengar seperti beep robot**,
tanpa menambah file audio manual dan tanpa dependency baru.

## 1. Masalah yang diperbaiki

Sistem lama (`make_sfx` di `Tools/generate_assets.py`) memakai satu sinus murni +
`exp(-k*t)` untuk semua bunyi, tanpa ruang, dan setiap file diputar persis sama
setiap kali. Hasilnya: semua SFX punya "sidik jari" mesin yang sama.

Modul baru memperbaiki lima hal:

| Masalah lama | Perbaikan di modul |
|---|---|
| Sinus murni (1 partial) | 3–5 partial dengan detune kecil + fase acak |
| Semua envelope `exp` | ADSR (attack/decay/sustain/release) per kategori bunyi |
| Tanpa ruang | Reverb tap-delay sederhana (3 pantulan) |
| Tanpa transient | Lapisan noise pendek untuk "kontak" benda |
| File identik berulang | 3 varian per SFX (detune, durasi, noise, reverb berbeda) |

## 2. Peta file

```
Tools/procedural_audio.py     # ENGINE: sintesis, envelope, reverb, daftar voice
Tools/generate_assets.py      # memanggil make_sfx() dari engine di akhir main()
Rendering/SoundPlayer.cs      # RUNTIME: memilih varian acak, anti-ulang
Assets/SFX/*.wav              # OUTPUT: suara hasil generate
DOKUMENTASI_AUDIO.md          # dokumen ini (blueprint + cara pakai)
```

Aturan penting: **engine tidak tahu soal game**. Ia hanya menghasilkan daftar
sampel float dan menulis WAV. Pemilihan varian saat bermain ada di `SoundPlayer`.

## 3. Kontrak file output

- Mono, 16-bit, **22050 Hz** (sama seperti sebelumnya, hemat ukuran).
- Nama dasar tetap: `hoe.wav`, `water.wav`, … (kode game tidak berubah).
- Varian tambahan: `hoe_2.wav`, `hoe_3.wav` (suffix `_<angka>`).
- `SoundPlayer` mengelompokkan `nama`, `nama_2`, `nama_3` menjadi satu grup
  dan memilih acak, jadi menambah varian cukup dengan menaruh file —
  **tanpa mengubah kode C#**.
- Peak dinormalisasi ke ~0.92 dan di-soft-clip, jadi tidak ada distorsi saat
  beberapa lapisan ditumpuk.
- Durasi tetap pendek (< 0.6 detik) supaya respons tetap snappy.

## 4. API modul

```python
from procedural_audio import (
    make_sfx,      # tulis semua voice (+varian) ke folder
    write_wav,     # daftar sampel -> WAV mono 16-bit
    VOICES,        # dict nama -> fungsi(seed) -> sampel
)
```

Voice adalah fungsi murni `voice(seed) -> list[float]`. Semua keacakan memakai
`random.Random(seed)`, sehingga **output deterministik**: regenerate tidak
mengubah bunyi yang sudah ada.

Menambah bunyi baru = tambahkan satu fungsi `_voice_xxx(seed)` dan daftarkan di
`VOICES`. Tidak perlu menyentuh bagian lain.

## 5. Cara menjalankan

```bash
# Hanya regenerate SFX (cepat, aman, tidak menyentuh PNG)
python Tools/procedural_audio.py

# Atau lewat pipeline aset lengkap seperti biasa
python Tools/generate_assets.py
```

Folder tujuan default `Assets/SFX`; bisa dioverride:
`python Tools/procedural_audio.py path/ke/folder`.

## 6. Sisi runtime (C#)

`Rendering/SoundPlayer.cs`:

- Memuat semua `*.wav` di `Assets/SFX` sekali saat start (seperti sekarang).
- `_groups`: nama dasar -> daftar kunci varian (`hoe`, `hoe_2`, `hoe_3`).
- `Play(name)`: pilih varian acak, hindari varian yang barusan dipakai.
- Rate-limit 30 ms per nama tetap ada (klik dobel tidak menumpuk).
- Nama yang tidak ada tetap diabaikan (tidak crash).

## 7. Rencana eksekusi

1. **[selesai]** Blueprint ini.
2. **[selesai]** `Tools/procedural_audio.py` — engine + 18 voice + varian.
3. **[selesai]** `generate_assets.py` memakai `make_sfx` dari engine.
4. **[selesai]** `SoundPlayer.cs` — rotasi varian.
5. Regenerasi aset + verifikasi (jumlah file, peak, tidak ada clipping).

## 8. Di luar cakupan (sengaja)

- **Suara tumpang-tindih / pitch runtime**: `System.Media.SoundPlayer` (Win32
  `PlaySound`) hanya bisa satu suara per proses. Butuh `NAudio` + `WaveOutEvent`
  kalau nanti mau mixer penuh. Belum ditambahkan agar tetap tanpa dependency.
- **Musik latar**: file musik besar di `Assets/SFX` belum dipakai game.
- **Reverb realistis**: yang dipakai tap-delay, bukan convolution.

## Perbaikan pemetaan suara (2026-12-02)

Setelah klip Oculus dipasang, beberapa grup varian berisi suara yang tidak cocok dengan aksinya.
Karena `SoundPlayer` memilih varian **acak**, suara yang salah muncul secara acak.

| Grup | Masalah | Perbaikan |
|---|---|---|
| `wood` (menebang) | `wood_2` = pohon berderak lalu tumbang, `wood_3` = desir daun panjang | `wood_2` dipindah jadi `tree_fall.wav`, `wood_3` dihapus. Varian `wood_2`/`wood_3` baru = `wood.wav` dengan nada ±7% |
| `hoe` (mencangkul) | `hoe.wav` dan `hoe_2.wav` adalah file yang **sama persis** dengan `stone.wav` / `stone_3.wav` | Dibuat ulang dari voice prosedural `hoe` (dentum tanah) |
| `harvest`, `plant`, `water` | Bagian awal klip pelan, jadi puncak suara telat 0,1–0,3 detik dari aksi | Bagian awal yang pelan dipotong (mulai saat suara mencapai 25% puncak) |

Suara baru: `tree_fall` diputar `World/Objects/FallingTree.cs` 0,12 detik setelah pohon mulai tumbang
(puncak "brak" jatuh tepat saat pohon menyentuh tanah).

Aturan untuk klip baru: **semua varian dalam satu grup harus bunyi yang sama** (hanya beda sedikit).
Bunyi yang beda (misalnya pohon tumbang vs tebasan) = nama grup baru + satu baris `PlaySound("nama")` di kode.

Catatan: `System.Media.SoundPlayer` hanya memutar **satu suara sekaligus** per game; suara baru memotong suara lama.
