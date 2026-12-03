================================================================================
  PETA KODE — TANDUR (GAME PERTANIAN PBO)
  171 file .cs  |  dikaitkan dengan mata kuliah Pemrograman Berbasis Objek
  https://adyahandika.my.id/course/pemrograman-berbasis-objek
================================================================================

  Dokumen ini merangkum tiap file: apa isinya, fungsinya, dan pilar OOP yang
  dipakai. Penjelasan baris-per-baris ada di komentar tiap file — buka bagian
  atas file, cari blok "SUMMARY".


================================================================================
  DAFTAR ISI
================================================================================

  1.  CARA MEMBACA (URUTAN UNTUK PEMULA)
  2.  PILAR OOP YANG DIPAKAI
  3.  MVC — PERAN TIAP LAPISAN
  4.  ALUR SATU FRAME
  5.  PEMETAAN SUBBAB KULIAH KE KODE
  6.  DAFTAR SEMUA FILE PER FOLDER
  7.  WORKFLOW — DARI PROGRAM.CS SAMPAI GAME BERJALAN


================================================================================
  1. CARA MEMBACA (URUTAN UNTUK PEMULA)
================================================================================

  Baca 10 file ini berurutan — setelah itu sisa file tinggal "kamus":

   1. Program.cs                   titik masuk: Main() -> Application.Run(new GameForm())
   2. UI/GameForm.cs               jendela game: menerima event Windows + timer 10ms (game loop)
   3. Core/Game.cs                 maestro: memegang semua sistem & mengganti state
   4. Core/InputManager.cs         papan catatan tombol: GameForm menulis, state membaca
   5. Core/States/GameState.cs     pola state: satu class = satu layar
   6. Core/States/PlayingState.cs  otak gameplay: baca input, perintahkan Player
   7. Entities/GameObject.cs       induk semua benda dunia (inheritance dasar)
   8. Entities/Character.cs        mesin gerak + tabrakan + animasi jalan
   9. Entities/Player.cs           pemain: intent vs input, aksi cangkul/siram
  10. World/Objects/HoeDirt.cs     jantung bertani: cangkul -> siram -> tanam -> panen


================================================================================
  2. PILAR OOP YANG DIPAKAI
================================================================================

  Inheritance                    75 file
                                pewarisan class — class B : A (Subbab 3)
  Polymorphism                   97 file
                                virtual/override/abstract — satu panggilan, banyak perilaku (Subbab 4)
  Enkapsulasi                    90 file
                                field privat, private set, validasi/invariant (Subbab 5)
  Komposisi & Asosiasi          105 file
                                objek MEMILIKI objek lain (has-a) (Subbab 6)
  Abstract Class & Interface     88 file
                                kontrak kemampuan + class library .NET (Subbab 7)
  Event                          25 file
                                event/delegate/callback — reaksi terhadap aksi (Subbab 9)
  MVC                            56 file
                                peran Model / View / Controller (Subbab 11)
  Class Library (JSON/IO/GDI+)   70 file
                                pemakaian pustaka bawaan .NET (Subbab 7)
  State Machine                   8 file
                                mode/fase yang berganti-ganti sesuai keadaan
  Exception                      10 file
                                melempar & menangkap error yang tidak wajar


================================================================================
  3. MVC — PERAN TIAP LAPISAN
================================================================================

  Model — data & aturan main, tahu-nol tentang tampilan
      Entities/, Items/, Farming/, Fishing/, Social/, Shops/, Saving/, Systems/
  View — menggambar & menampilkan, tidak memutuskan
      UI/, Rendering/, Core/Camera.cs
  Controller — menerima input & memutuskan
      Core/Game.cs, Core/InputManager.cs, semua Core/States/

  Contoh satu fitur lengkap, memancing: FishingState (Controller) membaca
  tombol, ReelFight + FishData (Model) menghitung tension/jarak, FishingView
  (View) menggambar bar.


================================================================================
  4. ALUR SATU FRAME
================================================================================

  Timer 10ms (GameForm)
    -> Game.Update
        -> PlayingState.Update      [baca InputManager: aksi C/X/B/Esc, SetMovementIntent]
            -> CurrentLocation.Update
                -> tiap objek .Update   [polimorfisme; Player.Update -> Character.Move -> TryMove]
    -> Invalidate -> OnPaint -> Game.Draw -> Player.Draw


================================================================================
  5. PEMETAAN SUBBAB KULIAH KE KODE
================================================================================

  Subbab  1 — Pengenalan Dasar C#
        Program.cs — Main, static, [STAThread]
  Subbab  2 — Class, Object, Atribute, Method, Namespace
        semua file — class, field, method, namespace FarmGame
  Subbab  3 — Inheritance dan Class Diagram
        GameObject -> Character -> Player; Item -> Tool -> alat; GameState ->
        state
  Subbab  4 — Polymorphism
        virtual/override di Update/Draw/SpriteKey; template method Tool.Use
  Subbab  5 — Enkapsulasi (Encapsulation)
        private set, validasi, invariant — Stamina, Wallet, Inventory
  Subbab  6 — Association, Composition, dan Aggregation
        Game HAS-A Player; HoeDirt HAS-A Crop; Player HAS-A Inventory
  Subbab  7 — Abstract Class, Interface, dan Class Library
        class abstract (Item, Shop, GameState); 15 interface; JSON, GDI+
  Subbab  8 — Koneksi Database ... PostgreSQL
        TIDAK dipakai — proyek menyimpan data di JSON, bukan database
  Subbab  9 — Winform GUI, OOP, dan Event
        GameForm: Application.Run, event KeyDown/Mouse, Timer
  Subbab 10 — Windform Pt 2.
        gambar custom: OnPaint, Graphics, double buffer, ukuran jendela
  Subbab 11 — Model, View, Controller
        lihat bagian 3 di atas
  Subbab 12 — SOAL UTS PBO
        bukan materi kode — gunakan dokumen ini + komentar file untuk latihan


================================================================================
  6. DAFTAR SEMUA FILE PER FOLDER
================================================================================


--------------------------------------------------------------------------------
  TITIK MASUK   [2 file]
--------------------------------------------------------------------------------

  Dua file terkecil: tempat program dimulai dan using global.

  GlobalUsings.cs
      mendaftarkan namespace yang otomatis terbuka di SEMUA file .cs proyek,
      sehingga file lain tidak perlu menulis `using` berulang di atas.
      Pilar: —

  Program.cs
      file PERTAMA yang dijalankan Windows saat game dimulai. Tugasnya satu:
      menyalakan mesin WinForms, membuka jendela utama game (GameForm), dan
      menangkap error fatal saat startup (file map / data JSON rusak) supay…
      Pilar: Komposisi & Asosiasi, Event, Class Library (JSON/IO/GDI+),
      Exception


--------------------------------------------------------------------------------
  INTI GAME (Core)   [4 file]
--------------------------------------------------------------------------------

  Maestro game: loop utama, input, kamera, layanan lintas dunia.

  Camera.cs
      "jendela" ke dunia. Menentukan bagian peta mana yang terlihat di layar:
      mengikuti pemain dengan halus, dijaga tetap di dalam peta, bisa bergetar
      (efek guncangan), dan menyediakan konversi koordinat world <-> la…
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  Game.cs
      JANTUNG game — membuat & memiliki hampir semua objek utama (pemain,
      lokasi, waktu, database, semua menu), lalu menyalurkan Update/Draw tiap
      frame ke state yang sedang aktif (State pattern).
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+)

  GameConfig.cs
      gudang SEMUA angka pengaturan game (ukuran layar/tile, kecepatan jalan,
      harga & daya tahan alat, aturan hutan prosedural, ...).
      Pilar: Enkapsulasi

  InputManager.cs
      pusat data input keyboard & mouse. GameForm MENCATAT kejadian input ke
      sini, lalu Game/state MEMBACAnya lewat pertanyaan siap pakai: jalan (8
      arah), pakai alat, interaksi, navigasi menu, pilih slot toolbar, pos…
      Pilar: Inheritance, Enkapsulasi, Event


--------------------------------------------------------------------------------
  STATE / LAYAR & MODE (Core/States)   [13 file]
--------------------------------------------------------------------------------

  Satu class = satu layar atau mode (judul, main, jeda, toko, ...).

  BackpackState.cs
      menu tas (tombol B): pilih slot (klik / arah / roda / angka 1..9&0), X =
      makan atau periksa barang, dan drag & drop menyusun barang antar slot tas
      dan toolbar. Jam berhenti; dunia tetap tergambar di belakang.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event, MVC

  CropLessonState.cs
      minigame bercocok tanam (menanam/panen/hama): pemain menggerakkan tangan
      (mouse atau WASD) di atas widget pelajaran, mencetak bintang, lalu AKSI
      ASLINYA dijalankan (callback _apply).
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, Event, MVC, Class Library (JSON/IO/GDI+), State Machine

  DayEndState.cs
      layar tidur & ringkasan hari. Pemain tidur → layar memudar gelap,
      Game.EndDay() diproses TEPAT SEKALI (jual isi kotak kirim, ganti tanggal,
      tanaman tumbuh, pulihkan energi, simpan otomatis — urutannya di Core/G…
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, MVC, State
      Machine

  DialogueState.cs
      mode dialog (bicara warga, surat kakek): teks muncul huruf demi huruf
      (efek mesin tik), tombol lanjut mempercepat / pindah halaman / menutup.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event, MVC

  FishingState.cs
      state minigame memancing, 7 fase: Charging (isi tenaga) → Casting (kail
      terbang) → Waiting (menunggu + getaran palsu) → Bite (tanda "!") →
      Reeling (tarik-ulur) → Leaping (ikan melompat) → ShowingCatch (kartu ta…
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi, MVC,
      State Machine

  GameState.cs
      fondasi STATE PATTERN. Game hanya menyimpan SATU state aktif dan tiap
      frame memanggil Update/Draw milik state itu, tanpa if-else bertumpuk
      "kalau sedang menu lakukan X, kalau sedang bermain lakukan Y".
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+)

  JournalState.cs
      jurnal (tombol J): halaman daftar quest + halaman Buku Tani (Tab) berisi
      bintang minigame bercocok tanam dan tombol latihan ulang (angka 1..9 atau
      klik baris). Jam berhenti selama jurnal terbuka.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event, MVC

  PauseState.cs
      menu jeda (Esc saat bermain): Lanjut Main, Simpan, Simpan & ke Judul.
      Dunia tetap tergambar di belakang lapisan gelap, tetapi jam berhenti dan
      input permainan tidak diproses.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, Event, MVC

  PlayingState.cs
      state "mode bermain" — mode utama tempat semua gameplay terjadi. Setiap
      frame ia menjalankan alur tetap: input → aksi (pakai alat / interaksi) →
      menu (jurnal/tas/jeda) → gerak pemain → jam berjalan → update dun…
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event, MVC

  ShippingBinState.cs
      menu kotak kirim: pindahkan barang antara tas (kiri) dan kotak (kanan)
      dengan drag & drop mouse atau keyboard (WASD pilih, Q/E ganti panel, C
      pindah, Shift = semua).
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi, MVC

  ShopState.cs
      menu toko (meja toko Bu Sari): pilih barang (W/S/mouse), beli 1
      (C/Enter/klik kiri) atau 5 sekaligus (tahan Shift), keluar (X/Esc/klik
      kanan). Stok disaring sesuai musim hari ini.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+)

  TitleState.cs
      layar judul "TANDUR" — pilihan Lanjutkan (kalau ada simpanan), Main Baru,
      Keluar. Latar belakangnya dunia sungguhan: kamera bergeser bolak-balik di
      atas kebun pagi hari, kupu-kupu dan burung tetap hidup (lokasi…
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event, MVC

  WarpState.cs
      state PERALIHAN pindah lokasi (menginjak ujung jalan / pintu rumah):
      layar memudar gelap 0,25 detik, posisi pemain dipindah ke tujuan, lalu
      layar terang kembali.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, MVC, State
      Machine


--------------------------------------------------------------------------------
  ENTITAS DUNIA (Entities)   [8 file]
--------------------------------------------------------------------------------

  Benda yang bergerak & punya logika: pemain, NPC, burung.

  ActionPose.cs
      daftar pose tangan pemain saat beraksi (mengangkat alat, menghantam,
      memegang, sorak) beserta perhitungan titik tangan tempat alat digambar
      dan pengubah nama pose menjadi akhiran sprite ("player_right_raise").
      Pilar: —

  Bird.cs
      hiasan hidup — burung mematuk tanah, melompat kecil, dan terbang menjauh
      kalau makhluk (mis. pemain) mendekat, lalu hinggap lagi di titik acak.
      Tidak solid dan tidak disimpan ke file.
      Pilar: Inheritance, Polymorphism

  Butterfly.cs
      kupu-kupu hiasan yang terbang acak di dalam satu area. Contoh paling
      sederhana turunan GameObject — sering dipakai untuk melihat polymorphism
      Update(): GameLocation memanggil Update() yang sama untuk pemain dan…
      Pilar: Inheritance, Polymorphism

  Character.cs
      kelas induk semua MAKHLUK yang bisa bergerak dan menghadap ke suatu arah.
      Menyimpan "mesin gerak" + tabrakan + animasi jalan yang sama untuk semua
      makhluk, sehingga Player dan Npc tinggal menambah perilaku khas…
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface

  Direction.cs
      daftar arah hadap karakter. Dipakai Character/Player/Npc untuk memilih
      nama sprite ("player_down_2"), menghitung tile depan (Player.FacingTile),
      dan arah gerak.
      Pilar: —

  GameObject.cs
      kelas induk (base class) SEMUA benda di dunia game — pemain, NPC, burung,
      kupu-kupu, batu, pohon, rumah. Menyimpan yang dipakai bersama: posisi,
      hitbox (kotak tabrakan), urutan gambar, dan kontrak Update/Draw.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Npc.cs
      warga desa yang bisa diajak bicara, diberi hadiah, dan memberi/penyelesai
      quest. Berjalan sendiri (wander acak dalam area) TANPA menulis logika
      gerak — gratis dari pewarisan Character.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Player.cs
      karakter yang dikendalikan pemain. Menerima "niat gerak" (bukan input
      mentah) dari PlayingState, mengeksekusinya di Update(), mengurus
      gerak/lari, aksi alat (cangkul, siram, tanam, pancing), makan, animasi
      ayun…
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, MVC, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  KOMPONEN ENTITAS (Entities/Components)   [2 file]
--------------------------------------------------------------------------------

  Bagian yang dipasangkan ke entitas (komposisi has-a).

  Stamina.cs
      energi pemain — berkurang saat memakai alat/memancing, bertambah saat
      makan, minum, istirahat, atau tidur. Class ini sendiri yang menjamin
      nilainya selalu di antara 0 dan Max (tidak boleh minus / lebih).
      Pilar: Enkapsulasi, Komposisi & Asosiasi

  Wallet.cs
      dompet pemain (uang emas). Bertambah dari menjual hasil panen, hadiah
      quest, dan kotak kirim; berkurang saat belanja di toko.
      Pilar: Enkapsulasi, Komposisi & Asosiasi


--------------------------------------------------------------------------------
  ANIMASI (Animation)   [2 file]
--------------------------------------------------------------------------------

  Mesin animasi kecil: pemutar frame & interpolasi nilai.

  Animator.cs
      menggabungkan efek semua Tween yang sedang berjalan pada satu benda
      menjadi satu Pose (skala, geser ke atas, miring), lalu menggambar sprite
      sesuai pose itu ke layar.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi

  Tween.cs
      fondasi animasi pendek: "sesuatu yang berubah selama beberapa detik".
      Kelas dasar menyimpan durasi & waktu berjalan (progres 0..1);
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  DATABASE DATA / JSON (Data)   [6 file]
--------------------------------------------------------------------------------

  Memuat data game dari file JSON + validasinya.

  CropDatabase.cs
      memuat semua data tanaman dari JSON SEKALI saat game mulai, memvalidasi
      isinya, lalu menyajikannya sebagai Dictionary ber-key Id tanaman.
      Pilar: Komposisi & Asosiasi, Class Library (JSON/IO/GDI+), Exception

  FishDatabase.cs
      memuat semua data ikan dari JSON saat game mulai, memvalidasinya, dan
      memilih ikan yang menggigit kail secara acak (ikan mudah lebih sering
      muncul).
      Pilar: Komposisi & Asosiasi, Class Library (JSON/IO/GDI+)

  GameDataException.cs
      penanda error DATA (file JSON hilang/rusak/isinya salah), dipisahkan dari
      error bug program supaya mudah ditangkap dan pesannya enak dibaca.
      Pilar: Inheritance, Abstract Class & Interface, Class Library
      (JSON/IO/GDI+), Exception

  ItemRegistry.cs
      satu-satunya tempat membuat objek Item dari Id teks ("hoe", "parsnip").
      Bibit & hasil panen dibuat otomatis dari CropDatabase, ikan dari
      FishDatabase, jadi menambah tanaman/ikan baru di JSON tidak perlu
      menguba…
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Class Library
      (JSON/IO/GDI+), Exception

  JsonDataFile.cs
      membaca semua file data JSON (crops, fish, npcs, quests, mail, lessons)
      dengan aturan baca yang sama dan aturan error yang sama (semua masalah
      dilempar sebagai GameDataException yang pesannya mudah dibaca).
      Pilar: Abstract Class & Interface, Class Library (JSON/IO/GDI+),
      Exception

  NpcDatabase.cs
      memuat data warga desa (nama, dialog harian, dsb.) dari JSON sekali di
      awal, memvalidasinya, lalu menyediakan pencarian NpcData berdasarkan Id.
      Pilar: Komposisi & Asosiasi, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  ITEM & ALAT (Items)   [20 file]
--------------------------------------------------------------------------------

  Semua barang: alat, makanan, bibit, ikan, hasil panen.

  Axe.cs
      kapak — satu-satunya alat yang bisa menebang pohon & ranting (hasil:
      kayu).
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  BackpackUpgrade.cs
      jasa upgrade tas Bu Sari (MVP 9) yang "menyamar" sebagai barang supaya
      bisa tampil di etalase toko. Saat dibeli, Shop memanggil
      Inventory.Expand() — objek ini TIDAK pernah benar-benar masuk tas.
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  BreakingTool.cs
      induk alat PEMUKUL (kapak, beliung). Menulis sekali logika "cari benda
      IBreakable di tile depan yang cocok dengan alat ini, lalu pukul".
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  Fish.cs
      ikan hasil memancing (MVP 3). Karena anak Food, otomatis bisa dimakan
      (Eat() diwarisi); karena Item di ujung hierarki, otomatis bisa dijual
      (BasePrice > 0).
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  FishingRod.cs
      pancing — alat paling "tipis": Use() hanya memulai minigame memancing.
      Semua urutan sesungguhnya (bayar energi, daya tahan, ikan) diurus
      FishingState (Core/States).
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  Food.cs
      induk semua barang yang bisa DIMAKAN (hasil panen, ikan, barang liar).
      Cara makan (cek energi penuh -> pulihkan energi) ditulis sekali di sini.
      Pilar: Abstract Class & Interface

  Forageable.cs
      barang liar yang dipungut dari padang (MVP 5): jamur, beri hutan, bunga
      liar. Anak Food → bisa dimakan; harga > 0 → bisa dijual; juga jadi hadiah
      warga.
      Pilar: Inheritance, Polymorphism

  Hoe.cs
      cangkul — mengubah tanah biasa jadi bedeng (HoeDirt), pintu masuk ke
      sistem bertani: tanpa dicangkul, bibit tidak bisa ditanam.
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface

  Inventory.cs
      TAS pemain: kumpulan slot barang + slot mana yang sedang dipegang
      (toolbar).
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi

  Item.cs
      mendefinisikan "jenis barang" beserta identitasnya (id, nama, deskripsi,
      harga, kategori). Barang dipakai tas, toko, kotak kirim, quest, dan
      penyimpanan.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  ItemCategory.cs
      daftar tetap KATEGORI barang. Setiap class item wajib menyebut
      kategorinya (property abstract `Category` di Items/Item.cs);
      Pilar: Abstract Class & Interface

  ItemContainer.cs
      wadah barang berbasis slot: induk dari Inventory (tas pemain) dan dipakai
      langsung oleh kotak kirim (Core/States/ShippingBinState.cs).
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi

  ItemStack.cs
      SATU tumpukan barang di dalam satu slot wadah (tas, kotak kirim):
      pasangan "jenis item + jumlah". Jumlah dijaga selalu 1..MaxStack.
      Pilar: Enkapsulasi, Komposisi & Asosiasi

  Pickaxe.cs
      beliung — memecah batu/kerikil (via BreakingTool) DAN punya efek
      tambahan: meratakan tanah dicangkul yang kosong (membatalkan cangkulan).
      Pilar: Inheritance, Polymorphism

  Produce.cs
      hasil panen (parsnip, kentang, ...). Anak Food → bisa dimakan; sebagai
      Item harganya > 0 → bisa dijual di kotak kirim. Data-driven seperti Seed.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface

  Resource.cs
      bahan mentah (MVP 3): kayu dari pohon, batu dari bebatuan. Contoh class
      turunan PALING SEDERHANA: hanya wajib mengisi Category, sisanya semua
      diwarisi dari Item.
      Pilar: Inheritance

  Seed.cs
      bibit. SATU class untuk SEMUA jenis bibit — bedanya hanya data CropData
      yang dibawa (data-driven design): id, nama, harga, musim, lama tumbuh,
      semuanya dari JSON.
      Pilar: Inheritance, Komposisi & Asosiasi, Abstract Class & Interface,
      Class Library (JSON/IO/GDI+)

  Tool.cs
      induk semua ALAT (cangkul, penyiram, kapak, beliung, pancing). Menulis
      sekali urutan pakai alat (cek daya tahan -> cek energi -> efek -> bayar)
      + sistem daya tahan.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  ToolKind.cs
      menyebut JENIS alat pemukul yang dibutuhkan untuk menghancurkan sebuah
      benda dunia.
      Pilar: Abstract Class & Interface

  WateringCan.cs
      penyiram — dua mode dalam satu alat: menghadap air = isi ulang (gratis),
      menghadap bedeng = siram (habiskan air + energi + daya tahan).
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi


--------------------------------------------------------------------------------
  KONTRAK / INTERFACE (Interfaces)   [16 file]
--------------------------------------------------------------------------------

  Daftar kemampuan yang dipasangkan ke class (IInteractable, dll.).

  ActionContext.cs
      bungkusan data (parameter object) yang membawa SEMUA informasi sebuah
      aksi pemain: siapa pelakunya, di lokasi mana, tile tujuan, dan layanan
      game yang boleh dipakai.
      Pilar: Polymorphism, Komposisi & Asosiasi, Abstract Class & Interface,
      Class Library (JSON/IO/GDI+)

  ActionResult.cs
      "struk" hasil sebuah aksi (pakai alat, tanam, panen, makan, bicara,
      kirim): berhasil atau tidak + pesan opsional + tanda aksi ditunda
      (minigame). Item TIDAK menampilkan UI sendiri;
      Pilar: —

  IBreakable.cs
      kontrak benda dunia yang bisa dipukul hancur dengan alat tertentu —
      memisahkan logika "memukul" dari jenis alat maupun jenis benda (teori
      interface lengkap: lihat Interfaces/ActionContext.cs).
      Pilar: Polymorphism, Abstract Class & Interface

  IBumpable.cs
      kontrak benda yang bereaksi saat DITABRAK karakter (semak bergoyang).
      Interface 1 method saja — kemampuan sesempit mungkin, sesuai interface
      segregation (teori interface lengkap: lihat Interfaces/ActionContext.…
      Pilar: Polymorphism, Abstract Class & Interface

  IDayUpdatable.cs
      kontrak benda yang berubah saat ganti hari (tanaman tumbuh 1 hari, tanah
      mengering, tunggul tumbuh jadi pohon lagi). Teori interface lengkap:
      lihat Interfaces/ActionContext.cs.
      Pilar: Polymorphism, Abstract Class & Interface

  IDrawable.cs
      kontrak "bisa digambar ke layar". Renderer mengumpulkan semua objek
      bertipe IDrawable, mengurutkannya dengan DrawOrder, lalu menggambar satu
      per satu (teori interface lengkap: lihat Interfaces/ActionContext.cs)…
      Pilar: Polymorphism, Komposisi & Asosiasi, Abstract Class & Interface

  IEdible.cs
      kontrak item yang bisa dimakan untuk memulihkan energi. Player tidak
      perlu tahu jenis makanannya — cukup `SelectedItem is IEdible food` lalu
      food.Eat(...) (teori interface lengkap: lihat Interfaces/ActionContex…
      Pilar: Polymorphism, Abstract Class & Interface

  IGameServices.cs
      "menu layanan" yang boleh diminta item & objek dunia dari game: membuat
      item, membaca tanggal/jam, minta tidur, buka toko/kotak kirim, warp
      antarlokasi, dialog, toast, partikel, suara, surat, minigame.
      Pilar: Polymorphism, Abstract Class & Interface

  IInteractable.cs
      kontrak benda yang bisa "diperiksa" tombol X. Satu pintu interaksi untuk
      SEMUA benda: Game mencari target di tile depan (`GetInteractableAt`),
      gelembung petunjuk menampilkan labelnya, Player memanggil Interact…
      Pilar: Polymorphism, Abstract Class & Interface

  ILightSource.cs
      kontrak benda yang memancarkan cahaya saat malam. Sistem pencahayaan
      tidak mengenal lampu jalan atau perapian satu per satu — ia mengumpulkan
      SEMUA objek bertipe ILightSource (teori interface lengkap: lihat Int…
      Pilar: Polymorphism, Abstract Class & Interface

  ISaveable.cs
      kontrak benda dunia yang berubah selama bermain sehingga wajib ikut
      disimpan ke file save.
      Pilar: Polymorphism, Abstract Class & Interface, Class Library
      (JSON/IO/GDI+)

  IShippingContainer.cs
      kontrak "kotak kiriman" — benda yang menerima barang untuk dijual saat
      pemain tidur.
      Pilar: Polymorphism, Abstract Class & Interface

  ITouchable.cs
      kontrak benda yang bereaksi saat dilewati/diinjak (rumput liar & bunga
      bergoyang, daun beterbangan).
      Pilar: Abstract Class & Interface

  IUpdatable.cs
      kontrak "punya logika per-frame". Dipanggil sekali tiap frame oleh game
      loop, sehingga semua yang bergerak/menghitung waktu memakai pola yang
      sama.
      Pilar: Abstract Class & Interface

  IUsable.cs
      kontrak item yang bisa dipakai ke tile di depan pemain (tombol C / klik).
      Dari semua jenis item, yang mengambil kontrak ini hanya alat (Tool) dan
      bibit (Seed).
      Pilar: Abstract Class & Interface

  IWaterSource.cs
      label "tempat mengisi penyiram selain air". WateringCan
      (Items/WateringCan.cs) mengecek `GetObjectAt(tile) is IWaterSource`
      sebelum mengisi air.
      Pilar: Abstract Class & Interface


--------------------------------------------------------------------------------
  SISTEM BERTANI (Farming)   [15 file]
--------------------------------------------------------------------------------

  Tanaman, pertumbuhan harian, dan minigame pelajaran bertani.

  Crop.cs
      Jantung siklus tanaman. Menyimpan state harian (DaysGrown, IsDead),
      menghitung tahap gambar (Stage), menentukan kematangan (IsReady), dan
      menangani panen ulang (AfterHarvest).
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC, State Machine

  CropData.cs
      Data satu jenis tanaman hasil deserialisasi Content/Data/crops.json.
      Hanya berisi properti data dan turunan hitungan (SeedId, Regrows, Hazard,
      CanGrowIn) — bukan logika yang mengubah keadaan.
      Pilar: Inheritance, Enkapsulasi, Komposisi & Asosiasi, MVC, Class Library
      (JSON/IO/GDI+)

  CropLesson.cs
      Data satu minigame bercocok tanam dari Content/Data/lessons.json (judul,
      tujuan, fakta, jumlah aksi, gerakan). Enum LessonWidgetKind memetakan
      satu nilai JSON ke satu widget;
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Event, MVC, Class Library
      (JSON/IO/GDI+)

  CutWidget.cs
      Minigame "potong tangkai": klik tahan lalu sabet melintasi garis
      putus-putus; sabetan kena buah = salah. Kembang kol dipotong di bawah
      bunga, labu disisakan sedikit tangkai.
      Pilar: Inheritance, Polymorphism, Abstract Class & Interface, Event,
      Class Library (JSON/IO/GDI+)

  HazardKind.cs
      Daftar hama tanaman (None/Aphid/Snail/Crow/Mold) dan tampilannya: nama
      manusia (Name) serta warna titik penanda (DotColor). Hama tidak
      mematikan, tapi kalau dibiarkan 2 hari panen berikutnya berkurang 1 buah.
      Pilar: Enkapsulasi

  LessonBook.cs
      "Buku Tani" — menyimpan bintang (0..3) per id minigame. Nilai 0 tetap
      dicatat (= sudah pernah dilihat) supaya tutorial tidak muncul terus.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  LessonCanvas.cs
      Kanvas adegan minigame. Memetakan koordinat papan 0..1 ke piksel (At/Px)
      dan menyediasi gambar GDI+ siap pakai: sprite, tanaman bergoyang, tangan,
      label, pewarnaan ulang.
      Pilar: Inheritance, Komposisi & Asosiasi

  LessonDatabase.cs
      Memuat semua minigame dari Content/Data/lessons.json SEKALI saat game
      mulai, memvalidasi isinya (id ganda, widget salah ketik, tanaman/hama
      tidak ada, dua pelajaran untuk satu tanaman/hama), lalu mengindeksnya…
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      Class Library (JSON/IO/GDI+), Exception

  LessonWidget.cs
      Induk abstrak + TEMPLATE METHOD untuk semua minigame. Update()/Draw()
      milik induk (kedipan, pesan pendek, efek buah terbang & serpihan);
      turunan hanya mengisi Play() dan DrawScene().
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Event, Class Library (JSON/IO/GDI+)

  PickWidget.cs
      Minigame "petik yang benar, biarkan yang salah": terong ungu, cabai
      merah, kale daun tua, atau daun berbintik jamur. Klik target salah = satu
      kesalahan; target benar terbang ke keranjang.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Event

  PullWidget.cs
      Minigame "cabut": parsnip ditarik ke atas, jagung dipatahkan ke bawah.
      Tanah harus digoyang kiri-kanan dulu (Looseness); menarik paksa saat
      masih keras = daun putus.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event, State Machine

  ScrubWidget.cs
      Minigame "gosok pelan sampai bersih": kentang = sibak gundukan tanah di
      atas umbi; kutu daun = usap daun dengan spons. Gosokan terlalu cepat
      (Speed > MaxSpeed) = salah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event

  ShooWidget.cs
      Minigame "usir burung": burung datang bergantian dari kiri/kanan menuju
      tanaman. Klik sebelum sampai = berhasil; kalau sempat mematuk = salah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event, State Machine

  SnailWidget.cs
      Minigame "ambil bekicot": sibak daun yang menutupi bekicot, tahan klik
      lalu seret ke ember (BasketSpot). Bekicot yang dibiarkan terlalu lama
      menggigit daun = salah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event

  TwistWidget.cs
      Minigame "putar buah sampai lepas" (tomat): tahan klik di buah lalu putar
      satu putaran penuh (MathF.Tau). Putaran terlalu cepat (> MaxSpin
      rad/detik) = buah pecah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event


--------------------------------------------------------------------------------
  SISTEM MEMANCING (Fishing)   [3 file]
--------------------------------------------------------------------------------

  Data ikan, perilaku ikan, dan minigame gulungan.

  FishBehavior.cs
      mendefinisikan "cara ikan melawan" lewat kontrak PullAt(seconds), lalu
      menyediakan empat gaya konkret yang dipilih dari teks fish.json.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  FishData.cs
      menyimpan satu baris data ikan dari Content/Data/fish.json (harga, musim,
      difficulty, ukuran, fakta, gaya melawan) dan menyediakan cara membuat
      gaya serta mengundi ukuran.
      Pilar: Komposisi & Asosiasi, MVC, Class Library (JSON/IO/GDI+)

  ReelFight.cs
      mesin state tarik-ulur ikan. Tahan tombol = gulung (Distance turun,
      Tension naik), lepas = ulur (Tension turun, Distance naik).
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+), State Machine


--------------------------------------------------------------------------------
  DUNIA & PETA (World)   [8 file]
--------------------------------------------------------------------------------

  Grid tile, warp, marker, dan pemuatan peta.

  GameLocation.cs
      base class (kelas induk) SEMUA area dunia — Farm, Town, FarmHouse,
      Forest. Memegang TileMap + daftar objek dunia, menjalankan update objek
      tiap frame, dan menjadi "wasit" tabrakan antar objek.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Class Library (JSON/IO/GDI+)

  MapFormatException.cs
      custom exception (pengecualian khusus) untuk kegagalan file map — tidak
      ada, kosong, atau formatnya salah. Dilempar MapLoader dan
      GameLocation.AddBuilding; ditangkap spesifik di Program.cs.
      Pilar: Exception

  MapLoader.cs
      membaca file peta teks dari disk (Content/Maps/*.txt), mem-parsing huruf
      per huruf menjadi TileType[,] + titik spawn + daftar hiasan, lalu
      menyusunnya menjadi TileMap.
      Pilar: Abstract Class & Interface, Class Library (JSON/IO/GDI+),
      Exception

  MapMarker.cs
      mencatat "hiasan" yang ditemukan MapLoader/Forest di peta (hurufnya apa +
      di tile mana); nanti GameLocation mengubahnya menjadi objek dunia
      sungguhan (pohon, batu, ...) lewat CreateScenery.
      Pilar: Enkapsulasi

  Tile.cs
      mewakili SATU petak peta: posisinya (X,Y), jenisnya (TileType), dan
      aturan mainnya (bisa dilewati? bisa dicangkul?).
      Pilar: Enkapsulasi

  TileMap.cs
      menyimpan grid 2D berisi semua Tile satu lokasi, menjadi sumber jawaban
      "tile/area ini bisa dilewati?", dan menggambar hanya tile yang sedang
      terlihat kamera.
      Pilar: Enkapsulasi, Komposisi & Asosiasi

  TileType.cs
      daftar semua jenis petak (tile) yang mungkin ada di peta; hasil parsing
      MapLoader disimpan di Tile.Type dan menjadi acuan gambar tile di
      IAssetProvider (Rendering/).
      Pilar: —

  Warp.cs
      data titik pindah antar lokasi — pemain menginjak Tile, lalu dipindah ke
      TargetTile di lokasi bernama TargetLocation.
      Pilar: Enkapsulasi, Komposisi & Asosiasi


--------------------------------------------------------------------------------
  LOKASI (World/Locations)   [4 file]
--------------------------------------------------------------------------------

  Empat lokasi game: farm, town, farmhouse, forest.

  Farm.cs
      lokasi kebun milik pemain — memuat farm.txt, memasang rumah, pintu, kotak
      kirim, sumur, dekorasi, papan petunjuk, lampu, warp ke Town & Forest, dan
      menumbuhkan barang liar (forage) tiap hari baru.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface

  FarmHouse.cs
      lokasi interior rumah pemain — kasur untuk tidur, perapian, meja,
      jendela, karpet, dan keset keluar (warp kembali ke Farm).
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface

  Forest.cs
      lokasi hutan sumber kayu & batu. Petanya TIDAK dari file .txt, melainkan
      dibuat prosedural oleh GenerateMap(seed). Pohon & batu pulih sedikit demi
      sedikit setiap hari baru.
      Pilar: Inheritance, Polymorphism

  Town.cs
      lokasi Desa Tandur — alun-alun berair mancur, toko bibit dengan penjual
      (Bu Sari), rumah-rumah berpintu terkunci, dermaga Raka, lampu, bangku,
      warp ke Farm, dan barang liar di padang seberang sungai.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi


--------------------------------------------------------------------------------
  OBJEK DUNIA (World/Objects)   [16 file]
--------------------------------------------------------------------------------

  Benda statis interaktif: pohon, kasur, kotak kirim, petak tanah.

  BreakableScenery.cs
      hiasan alam yang bisa dipukul dengan alat sampai hancur dan memberi bahan
      (kayu/batu). Induk menyimpan alur "nyawa → bergetar → hancur → drop",
      turunan hanya mengisi data: alat wajib, nyawa, bahan, jumlah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Class Library (JSON/IO/GDI+)

  Building.cs
      gambar bangunan besar (rumah, toko) sebagai dekorasi. Tabrakan dinding
      diurus tile 'B' di file map, jadi Building sendiri tidak solid; pintu dan
      meja toko adalah objek terpisah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Class Library (JSON/IO/GDI+)

  Decoration.cs
      hiasan luar ruangan (peti, tong, orang-orangan sawah, tumpukan kayu) yang
      bisa punya kotak tabrakan lebih kecil dari tile. Sama seperti Furniture,
      tetapi collision-nya bisa disetel per objek supaya terasa pas.
      Pilar: Inheritance, Polymorphism, Enkapsulasi

  FallingTree.cs
      efek visual sekali pakai saat pohon ditebang — gambar pohon berputar di
      pangkal batang, makin cepat seperti jatuh sungguhan, lalu hilang dengan
      semburan daun dan getaran layar.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class & Interface

  FarmhouseDoor.cs
      pintu rumah setinggi pemain. Door mengurus deteksi pemain di depan dan
      sprite buka/tutup, lalu mewajibkan turunan menentukan label dan aksi X.
      FarmhouseDoor mengarahkan pemain masuk ke FarmHouse lewat WarpTo;
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Furniture.cs
      perabot rumah (meja, pot, karpet, jendela, keset) yang bedanya hanya data
      gambar/ukuran/solid/datar. Bed bisa dipakai tidur; Fireplace memancarkan
      cahaya berkedip seperti api.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+)

  HoeDirt.cs
      JANTUNG SISTEM BERTANI. Satu objek HoeDirt = satu petak tanah yang sudah
      dicangkul.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Event, Class Library (JSON/IO/GDI+),
      Exception

  Interactives.cs
      objek interaktif kecil yang dikelompokkan dalam satu file. Mailbox = baca
      surat + ambil hadiah; Well = isi penyiram / minum; Fountain = lempar
      koin; Bench = duduk; NoticeBoard = baca kabar & quest;
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Class Library (JSON/IO/GDI+)

  LampPost.cs
      tiang lampu jalan yang solid; gambar 2 tile tinggi, menyala hangat dengan
      kedipan kecil. Cahayanya tidak digambar di kelas ini — ia hanya
      "menyerahkan" daftar Light.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  LockedDoor.cs
      pintu rumah warga yang TIDAK bisa dimasuki. Ia memakai kerangka Door
      (sprite, deteksi kedekatan) tetapi mematikan pembukaan otomatis dan
      mengubah aksi X menjadi pesan dari warga/rumah.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Scenery.cs
      induk hiasan alam hasil file map (semak, rumput, bunga, teratai). Turunan
      hanya menentukan nama sprite, variasi warna, dan apakah ikut bergoyang.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  ShipmentLine.cs
      SATU baris laporan penjualan malam hari, misalnya "Parsnip x1 = 35 g".
      Objek data polos (bukan GameObject): dibuat saat kotak kirim dijual,
      dikirim ke DaySummary, lalu digambar HUD sebagai daftar penjualan.
      Pilar: Enkapsulasi, Abstract Class & Interface

  ShippingBin.cs
      kotak kirim di kebun. Tombol X membuka menu untuk MEMASUKKAN barang;
      barang belum terjual saat itu.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, MVC, Class Library (JSON/IO/GDI+)

  ShopCounter.cs
      meja toko. Tombol X mengecek jam buka dan quest penjual, lalu MEMINTA
      IGameServices.OpenShop(); meja tidak tahu cara kerja menu/transaksi.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, MVC, Class Library (JSON/IO/GDI+)

  Sign.cs
      papan petunjuk di kebun/kota. Tombol X menampilkan teksnya di kotak
      dialog; tidak ada logika transaksi maupun perubahan dunia.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  WorldObject.cs
      lapisan induk KEDUA untuk semua benda dunia yang DIAM di satu tempat dan
      menempel pada grid tile (HoeDirt, ShippingBin, pintu, pohon, lampu jalan,
      ...).
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  RENDER & EFEK (Rendering)   [13 file]
--------------------------------------------------------------------------------

  Semua yang bergambar & bersuara: sprite, cahaya, partikel, suara.

  BrushCache.cs
      menyimpan SolidBrush/Pen buatan sekali per warna (dan per lebar pena)
      supaya ratusan objek per frame tidak membuat kuas baru terus-menerus —
      mengurangi beban GC.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi

  ChunkCache.cs
      cache gambar peta per potongan 8x8 tile. Tiap potongan digambar SEKALI ke
      Bitmap, lalu tiap frame cukup ditempel (2-6 DrawImageUnscaled).
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      Class Library (JSON/IO/GDI+)

  DebugOverlay.cs
      Overlay debug untuk developer (toggle F3): garis grid tile, kotak hitbox
      merah tiap GameObject, kotak kuning tile sasaran alat, dan panel teks
      info di pojok layar (FPS, lokasi, posisi, tile, arah, waktu, energi…
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Event, MVC

  HeldItem.cs
      Helper statis untuk menggambar alat yang SEDANG DIPEGANG Player saat aksi
      (cangkul, penyiram, kapak, joran): ikon alat diputar sesuai sudut ayunan
      dan arah hadap, dengan titik putar di gagang agar alat tetap me…
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Event

  IAssetProvider.cs
      kontrak "sumber gambar". Pemanggil hanya menyebut jenis tile / sprite
      key; implementator yang memutuskan BAGAIMANA menggambarnya (PNG dari
      folder Assets atau kotak warna).
      Pilar: Polymorphism, Abstract Class & Interface, Class Library
      (JSON/IO/GDI+)

  Light.cs
      data satu sumber cahaya bulat (posisi, jari-jari, warna, intensitas).
      LampPost, Building, Fireplace, dan ParticleSystem menghasilkan Light;
      Core/Game.cs mengumpulkannya;
      Pilar: Enkapsulasi, Komposisi & Asosiasi

  Lighting.cs
      efek cahaya waktu (fajar/siang/senja/malam) + "peta cahaya" kecil 320x192
      yang dihitung dari sekumpulan Light, diperbesar halus ke layar, lalu
      dilengkapi bloom pada lampu kuat.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Event

  Particles.cs
      sistem partikel: serpihan cangkul/siram/panen, asap, riak, kilau, dan
      kunang-kunang yang juga memancarkan cahaya. Alur: Emit -> Update -> Draw;
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  PlaceholderAssets.cs
      implementasi "darurat" IAssetProvider yang menggambar semua tile dan
      sprite dengan kotak warna, huruf, dan pena — tanpa file gambar.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Renderer.cs
      View yang menggambar SATU frame dunia: latar tile dari ChunkCache,
      bayangan, objek yang diurutkan menurut Y kaki (DrawOrder), partikel, lalu
      overlay (kursor, marker NPC, gelembung, teks melayang).
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Event, MVC

  SoundPlayer.cs
      Pemutar efek suara (MVP 6): memuat semua file WAV dari Assets/SFX sekali
      saat game mulai, mengelompokkan varian ("hoe", "hoe_2", "hoe_3" → grup
      "hoe"), lalu Play() memutar satu varian acak (tidak sama dengan ya…
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      Class Library (JSON/IO/GDI+)

  SpriteAssets.cs
      implementasi "nyata" IAssetProvider: memuat semua PNG dari folder Assets/
      sekali saat startup, lalu menggambar tile (dengan autotile
      rumput/air/pagar/jembatan) dan sprite.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)

  Vignette.cs
      efek tepi layar sedikit lebih gelap supaya mata fokus ke tengah.
      Gambarnya dibuat SEKALI di konstruktor, lalu setiap frame hanya ditempel
      — tidak menghitung ulang gradient.
      Pilar: Enkapsulasi, Komposisi & Asosiasi


--------------------------------------------------------------------------------
  ANTARMUKA / VIEW (UI)   [16 file]
--------------------------------------------------------------------------------

  HUD, menu, dialog, toast — lapisan tampilan murni.

  AdminPanel.cs
      panel bantu presentasi/demo (toggle F9). Menampilkan daftar tombol
      AdminCommand di sisi kanan layar, mendeteksi klik, dan menggambar status
      saklar; isi aksi ada di kelas command-nya.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, MVC, Class Library (JSON/IO/GDI+)

  BackpackMenu.cs
      menggambar menu tas (tombol B) — grid slot, judul level tas, info barang
      terpilih, dan bayangan barang yang sedang diseret.
      Pilar: Polymorphism, Komposisi & Asosiasi, MVC

  CropLessonView.cs
      menggambar layar minigame bercocok tanam — bingkai, langit/tanah,
      keranjang, kemajuan, nyawa, fakta, dan bintang. Aturan main ada di
      CropLessonState;
      Pilar: Polymorphism, Komposisi & Asosiasi, Abstract Class & Interface,
      MVC

  DialogueBox.cs
      menggambar kotak dialog di bawah layar — label nama, teks halaman yang
      sudah "diketik", nomor halaman, tanda lanjut berkedip, dan potret
      pembicara. Durasi/isi halaman diatur DialogueState;
      Pilar: Komposisi & Asosiasi, MVC

  FishingView.cs
      menggambar seluruh adegan memancing — pancing di tangan, senar, kail,
      bayangan ikan, meter tenaga, tanda "!", panel tarik-ulur, ikan melompat,
      dan kartu tangkapan.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  FloatingPopups.cs
      teks melayang di atas dunia ("+6 Kayu", "+15 energi", "-1g") dengan ikon,
      efek pop, naik pelan, lalu memudar.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  GameForm.cs
      jendela utama game — titik masuk SETELAH Program.Main(). GameForm hanya
      menerima event Windows (keyboard, mouse, paint, resize, fokus),
      menuliskannya ke Game.Input, lalu menjalankan game loop lewat Timer;
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Event, MVC

  Hud.cs
      HUD di atas dunia (koordinat layar, tidak ikut kamera) — jam, tanggal,
      musim, uang, bar energi, toolbar, pelacak quest, spanduk, tanda
      "Tersimpan", layar gelap, dan ringkasan akhir hari.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  InteractionPrompt.cs
      gelembung petunjuk di atas benda yang bisa diperiksa ("[X] Bicara", "[X]
      Panen") plus kursor tile (bingkai bidik) saat pemain memegang alat/bibit.
      Hanya MENYIMPAN sasaran dan MENGGAMBAR;
      Pilar: Komposisi & Asosiasi, Abstract Class & Interface, MVC, Class
      Library (JSON/IO/GDI+)

  ItemSlotView.cs
      satu-satunya tempat menggambar SATU slot barang (latar, bingkai, ikon,
      jumlah, bar daya tahan/air). Dipakai BackpackMenu dan ShippingBinMenu
      supaya tampilan slot konsisten;
      Pilar: Polymorphism, Abstract Class & Interface, MVC, Class Library
      (JSON/IO/GDI+)

  JournalMenu.cs
      menggambar jurnal (tombol J) — quest aktif di kiri, warga + hati
      pertemanan di kanan — dan halaman Buku Tani (Tab) berisi daftar pelajaran
      minigame beserta bintang.
      Pilar: Komposisi & Asosiasi, MVC

  MenuList.cs
      widget daftar pilihan yang dipakai ulang oleh layar judul (TitleState)
      dan menu jeda (PauseState). State memanggil Update() tiap frame untuk
      membaca input dan mendapat indeks pilihan;
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Event, MVC

  ShippingBinMenu.cs
      menggambar menu kotak kirim — tas pemain di kiri, isi kotak di kanan,
      info barang terpilih, tooltip, dan bayangan drag & drop.
      Pilar: Polymorphism, Komposisi & Asosiasi, MVC

  ShopMenu.cs
      menggambar menu toko di tengah layar — judul/uang, daftar barang dengan
      harga (merah kalau tidak terjangkau), indikator gulir, dan petunjuk
      tombol. Pilihan & pembelian diurus ShopState;
      Pilar: Komposisi & Asosiasi, MVC

  ToastQueue.cs
      antrean pesan singkat di kiri bawah ("+1 Parsnip", "Gagal menanam") yang
      hilang sendiri setelah 2,5 detik. Hijau = berhasil, oranye = gagal;
      maksimal 4 pesan.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC

  UiPanel.cs
      "design system" mini untuk semua menu — panel kayu berbingkai dengan
      sudut membulat, label tag, dan helper GraphicsPath.
      Pilar: Enkapsulasi, Abstract Class & Interface, MVC, Class Library
      (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  SOSIAL (Social)   [4 file]
--------------------------------------------------------------------------------

  NPC (data), surat, dan poin pertemanan.

  Letter.cs
      satu surat dari mail.json: hari datang, pengirim, isi (Pages), lampiran
      (Items), dan uang. Menjadi isi antrean MailSystem, lalu dibaca kotak
      surat di dunia.
      Pilar: Komposisi & Asosiasi, Abstract Class & Interface, MVC, Class
      Library (JSON/IO/GDI+)

  MailSystem.cs
      kotak surat (MVP 5). Surat dari mail.json masuk antrean "belum dibaca"
      setiap pagi sesuai harinya; bendera merah di kotak menandakan ada surat,
      X = baca yang paling lama.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      MVC, Class Library (JSON/IO/GDI+)

  NpcData.cs
      cetakan data warga hasil deserialisasi npcs.json (nama, peran, dialog
      harian, dialog akrab, dan daftar hadiah yang disukai/dibenci). Dipakai
      Npc untuk bicara & menerima hadiah.
      Pilar: Komposisi & Asosiasi, MVC, Class Library (JSON/IO/GDI+)

  Relationships.cs
      pertemanan pemain dengan tiap warga (100 poin = 1 hati, maksimal 10
      hati). Menyimpan poin per NPC, batas bicara/hadiah per hari, dan aturan
      tambah/kurangi poin.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC


--------------------------------------------------------------------------------
  TOKO (Shops)   [3 file]
--------------------------------------------------------------------------------

  Kerangka toko + toko bibit.

  SeedShop.cs
      toko Bu Sari. Mengisi etalase dengan alat pertanian, upgrade tas, dan
      bibit yang dibuat otomatis dari crops.json sesuai musim; aturan beli
      tetap milik Shop.
      Pilar: Inheritance, Polymorphism, Komposisi & Asosiasi, Class Library
      (JSON/IO/GDI+)

  Shop.cs
      kontrak & aturan beli bersama semua toko (cek tas → bayar → barang masuk
      tas). Turunan hanya menentukan isi etalase lewat GetStock(); aturan
      tas/bayar ditulis sekali di sini.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, MVC, Class Library (JSON/IO/GDI+)

  ShopEntry.cs
      satu baris barang di etalase: objek contoh Item (nama/gambar/id), harga,
      dan info singkat. Menjadi penghubung antara logika toko dan menu toko.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC


--------------------------------------------------------------------------------
  WAKTU & HARI (Systems)   [5 file]
--------------------------------------------------------------------------------

  Tanggal, musim, ringkasan hari, alasan tidur.

  DaySummary.cs
      wadah data (data holder) untuk layar "Ringkasan Malam": tanggal lama &
      baru, alasan tidur, daftar barang yang terjual dari kotak kirim, uang
      setelah penjualan, dan rasio energi saat bangun.
      Pilar: Enkapsulasi, Komposisi & Asosiasi

  GameDate.cs
      satu tanggal di kalender game (tahun, musim, hari 1..28). Dipakai HUD,
      surat, musim tanam, dan ringkasan malam. Objeknya TIDAK diubah setelah
      dibuat; NextDay() membuat objek tanggal BARU.
      Pilar: Polymorphism, Enkapsulasi

  Season.cs
      daftar 4 musim game; panjang satu musim (28 hari) disimpan di
      GameDate.DaysPerSeason.
      Pilar: —

  SleepReason.cs
      alasan hari berakhir; nilainya menentukan berapa banyak energi pemain
      saat bangun.
      Pilar: —

  TimeManager.cs
      jam & kalender game — memajukan menit game otomatis tiap frame,
      menghitung pingsan jam 02:00, menyediakan teks jam untuk HUD, dan
      mengganti tanggal saat tidur.
      Pilar: Enkapsulasi, Abstract Class & Interface, Class Library
      (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  QUEST (Quests)   [2 file]
--------------------------------------------------------------------------------

  Data quest dan buku catatan quest.

  QuestData.cs
      DTO (data transfer object) untuk satu quest dari
      Content/Data/quests.json. Quest baru = objek JSON baru, tanpa kelas/kode
      baru; QuestLog memakai objek ini sebagai Model.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      MVC, Class Library (JSON/IO/GDI+)

  QuestLog.cs
      buku catatan quest: quest aktif/selesai, progres, hadiah, dan tanda
      "!"/"?" di atas kepala warga. Semua aturan ada di sini; Npc hanya
      bertanya ke QuestLog.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      MVC, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  ADMIN / CHEAT (Admin)   [2 file]
--------------------------------------------------------------------------------

  Panel & perintah untuk demo/pengetesan (ubah waktu, beri barang).

  AdminCommand.cs
      perintah mode demo (panel admin). Teks tombol (Label) dipetakan ke aksi
      (Execute) lewat override polimorfik, bukan switch-case; tombol baru =
      satu kelas turunan.
      Pilar: Inheritance, Polymorphism, Enkapsulasi, Komposisi & Asosiasi,
      Abstract Class & Interface, MVC, Class Library (JSON/IO/GDI+)

  AdminSettings.cs
      state saklar mode demo untuk presentasi (clock pause, fast growth,
      instant bite). Tidak disimpan ke save.json: setiap game dibuka, semua
      saklar mati lagi.
      Pilar: Enkapsulasi, MVC, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  SIMPAN / MUAT (Saving)   [4 file]
--------------------------------------------------------------------------------

  Serialisasi JSON seluruh dunia ke slot save.

  ObjectSave.cs
      "foto" satu benda dunia di file simpanan: jenis (Kind), tile (X/Y), angka
      tambahan (umur tunggul, hari tumbuh, ...) dan teks id.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, MVC, Class
      Library (JSON/IO/GDI+)

  SaveData.cs
      seluruh isi save.json dalam bentuk data polos
      (angka/teks/list/dictionary) supaya mudah diserialisasi System.Text.Json
      dan tetap dibaca manusia.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, MVC, Class Library
      (JSON/IO/GDI+)

  SaveSystem.cs
      mengubah object-graph Game menjadi SaveData (JSON) dan sebaliknya. Simpan
      memakai atomic write (tulis .tmp lalu File.Move);
      Pilar: Inheritance, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+), Exception

  SavedObjectFactory.cs
      kebalikan ISaveable.ToSave() — menerima ObjectSave dari file lalu membuat
      objek dunia konkret (pohon, batu, tanah dicangkul, barang liar, ...).
      Jenis baru cukup ditambah satu `case`.
      Pilar: Polymorphism, Enkapsulasi, Komposisi & Asosiasi, Abstract Class &
      Interface, Class Library (JSON/IO/GDI+)


--------------------------------------------------------------------------------
  UNIT TEST / xUNIT (Tests)   [3 file]
--------------------------------------------------------------------------------

  Pengujian otomatis logika inti.

  InventoryTests.cs
      menguji susun ulang tas secara drag & drop: pindah ke slot kosong, tukar
      dua barang berbeda, gabung barang sejenis dengan sisa yang tidak muat.
      Bukan kode game, hanya verifikasi.
      Pilar: Enkapsulasi, Komposisi & Asosiasi, Abstract Class & Interface,
      MVC, Class Library (JSON/IO/GDI+)

  LessonWidgetTests.cs
      menguji LOGIKA minigame bercocok tanam tanpa gambar: gerakan yang benar
      (goyang lalu tarik, usap pita batang, putuputih pelan, pilih target baik,
      gosok halus, klik burung, seret bekicot) menyelesaikan lesson;
      Pilar: Inheritance, Enkapsulasi, Abstract Class & Interface, Class
      Library (JSON/IO/GDI+)

  ReelFightTests.cs
      menguji Model logika murni tanpa UI. (1) ReelFightTests → mesin
      tarik-ulur ikan Fishing/ReelFight.cs: menahan terus = senar putus, tak
      pernah menggulung = ikan lepas, menekan berirama = ikan tertangkap,
      Tension…
      Pilar: Enkapsulasi, Abstract Class & Interface, Class Library
      (JSON/IO/GDI+)



================================================================================
  7. WORKFLOW — DARI PROGRAM.CS SAMPAI GAME BERJALAN
================================================================================

  FASE A — STARTUP (sekali, saat game dibuka)

   1. Program.cs
        Main() menjalankan Application.Run(new GameForm()) — jendela dibuka.
   2. UI/GameForm.cs
        Constructor membuat otak game: new Game(new SpriteAssets()).
   3. Core/Game.cs
        Game membangun dunia: Player = new Player("Petani"), 4 lokasi (Farm,
        Town, FarmHouse, Forest), lalu masuk ke TitleState (layar judul).
   4. UI/GameForm.cs
        Pasang Timer 10ms dan event input (KeyDown/KeyUp/Mouse). Semua event
        DITULISKAN ke Core/InputManager.cs — GameForm hanya mencatat, tidak
        memutuskan.
   5. Core/States/TitleState.cs
        Pemain pilih "Main Baru" -> Game.StartNewGame(): barang awal, bangun di
        FarmHouse, surat kakek -> ChangeState(new PlayingState).

  FASE B — TIAP TICK TIMER (berulang, sekitar 100x per detik)

   6. UI/GameForm.cs
        Timer tick -> GameLoop -> Game.Update().
   7. Core/Game.cs
        Game meneruskan ke state yang sedang aktif -> PlayingState.Update().
   8. Core/States/PlayingState.cs
        MEMBACA InputManager (polling), lalu memutuskan:

          tombol C          -> Player.UseSelectedItem -> Tool.Use (cangkul / penyiram / kapak)
          tombol X          -> Player.Interact -> objek di tile (IInteractable: panen, kasur, ...)
          tombol B / Esc    -> ganti state (BackpackState / PauseState)
          arah + Shift      -> Player.SetMovementIntent(arah, lari) — hanya keinginan,
                               bukan gerakan langsung (pola intent vs input)

   9. World/GameLocation.cs
        CurrentLocation.Update -> SEMUA objek di lokasi dipanggil .Update-nya
        (polimorfisme) -> Player.Update -> Character.Move -> TryMove: tabrakan
        dicek, posisi & animasi jalan diperbarui.
   10. Core/Game.cs
        Time.Update (jam hari jalan), TryWarp (injak ujung jalan -> pindah
        lokasi lewat WarpState), Camera dan Toasts di-update.

  FASE C — MENGGAMBAR (akhir tiap frame)

   11. UI/GameForm.cs
        Invalidate() -> OnPaint -> Game.Draw().
   12. Core/Game.cs + state
        Dunia digambar berlapis: tile -> objek (diurutkan Y) -> Player ->
        cahaya/partikel -> HUD.
   13. UI/GameForm.cs
        Hasil back buffer ditempel ke jendela (piksel tetap tajam) — lalu
        kembali ke FASE B, begitu terus sampai game ditutup.

================================================================================
  Selesai. Rujukan teori panjang selalu ada di file yang disebut (lihat kamus).
================================================================================
