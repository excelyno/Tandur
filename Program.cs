// =====================================================================
// SUMMARY — Program.cs
// Jenis: static class berisi entry point / titik masuk aplikasi (C# .NET 10, WinForms)
// Peran dalam proyek: file PERTAMA yang dijalankan Windows saat game dimulai.
//   Tugasnya satu: menyalakan mesin WinForms, membuka jendela utama game
//   (GameForm), dan menangkap error fatal saat startup (file map / data JSON
//   rusak) supaya muncul pesan yang bisa dipahami, bukan crash diam-diam.
// Ketergantungan: memakai UI/GameForm.cs (jendela utama, yang membangun seluruh
//   dunia game), World/MapFormatException.cs dan Data/GameDataException.cs
//   (jenis error yang ditangkap di sini).
// Dipakai oleh: tidak ada file lain — ini puncak rantai pemanggilan; semua file
//   lain "hidup" di bawahnya lewat constructor GameForm.
// Materi PBO: namespace, class static, entry point, attribute, exception
//   handling (try/catch), komposisi objek (new GameForm()).
// Materi kuliah (referensi): 1 Pengenalan Dasar C#; 2 Class, Object, Atribute, Method, Namespace;
//   6 Association, Composition, dan Aggregation; 9 Winform GUI, OOP, dan Event
// =====================================================================
namespace FarmGame;
// namespace = "alamat" logika untuk mengelompokkan class, seperti folder berisi
// file. Semua class proyek ini bernama FarmGame.<Sesuatu>. Manfaatnya: nama
// class kita tidak bentrok dengan class milik library lain yang namanya sama
// (misal ada dua class "Item" di library berbeda, tetap aman selama namespace-
// nya beda).
// Tanda `;` langsung setelah nama = file-scoped namespace (fitur C# 10):
// SELURUH isi file ini otomatis masuk namespace FarmGame tanpa perlu kurawal
// pembungkus { }. Padanan gaya lama: namespace FarmGame { ...seluruh isi... }.

// [MATERI 1 — Pengenalan Dasar C#] `Main` adalah entry point: CLR memanggil method ini pertama kali.
internal static class Program   
// a. Internal maksudnya dari internal adalah kode program ini hanya bisa diakses di assembly (file hasil build program yaitu 
// berupa .exe) yang sama. jadi tidak bisa diakses di assemblu atau .exe yang berbeda.
// b. Static maksudnya anggota class ini adalah milik class itu sendiri, bukan milik class lain. Sehingga tidak perlu
// di inisialisasi (dibuat new Program() dan sebagainya), cukup dipanggil menggunakan Program.Main().
{
    // [MATERI 9 — Winform GUI, OOP, dan Event] `[STAThread]` wajib agar komponen COM (dialog, clipboard) dipakai dari UI thread.
    [STAThread]
    // [STAThread] itu Atribut wajib untuk aplikasi WinForms. Menandai thread utama sebagai Single-Threaded Apartment — diperlukan 
    // supaya COM interop (clipboard, OpenFileDialog, MessageBox, dsb.) jalan dengan benar. Tanpa ini, dialog Windows bisa 
    // crash/hang.
    // Dipahami bertahap:
    // 1) Attribute (atribut) = "label" metadata yang ditempelkan pada potongan kode (class,
    //    method, field). Ia TIDAK dieksekusi seperti pernyataan biasa; ia keterangan tambahan
    //    yang dibaca oleh compiler / runtime / tools. Penulisannya dalam kurung siku [Nama].
    // 2) Thread (utas) = satu "jalur eksekusi" di dalam sebuah proses. Satu proses boleh punya
    //    banyak thread yang berjalan (tampak) bersamaan. Aplikasi WinForms punya thread utama
    //    (UI thread) yang menangani semua penggambaran jendela dan respons input.
    // 3) STA (Single-Threaded Apartment) = model Windows untuk mengatur akses ke komponen COM
    //    (teknologi lama Windows agar program bisa saling memakai fitur; contoh: clipboard,
    //    dialog file). Komponen COM jenis ini hanya boleh disentuh SATU thread tertentu.
    // 4) Jadi [STAThread] = perintah ke runtime: "jalankan Main() di thread utama dengan mode
    //    STA". Tanpa atribut ini, pemanggilan dialog Windows (mis. OpenFileDialog, MessageBox)
    //    bisa gagal dengan InvalidOperationException atau menggantung (hang).

    private static void Main()
    // Main() = METHOD ENTRY POINT: nama khusus yang dicari runtime .NET sebagai titik awal
    // eksekusi seluruh program. `private` karena tidak perlu dipanggil dari luar class ini
    // (runtime .NET tetap boleh memanggilnya meskipun private). `static` karena runtime harus
    // bisa menjalankannya SEBELUM ada objek apa pun yang dibuat (tidak perlu new Program()).
    // `void` = tidak mengembalikan nilai apa pun ke pemanggil (varian lain: `int Main()` untuk
    // mengembalikan exit code ke sistem operasi). Tidak ada parameter `string[] args` karena
    // game ini tidak memakai argumen command line (mis. `game.exe --cepat`).
    {
        ApplicationConfiguration.Initialize();
        // Menerapkan konfigurasi aplikasi WinForms dari csproj secara otomatis (cara baru
        // .NET 6+, menggantikan Application.SetHighDpiMode() manual). Yang paling penting:
        // mode DPI. Di csproj proyek ini tertera ApplicationHighDpiMode=PerMonitorV2, artinya
        // game ikut skala tiap monitor (125%/150%) tanpa di-blur oleh Windows. Wajib dipanggil
        // SEBELUM jendela pertama dibuat; kalau tidak, ukuran/skala UI bisa salah.

        try
        // try/catch = mekanisme exception handling (penanganan kesalahan terstruktur).
        // - Exception = objek yang merepresentasikan kegagalan saat program berjalan
        //   (mis. file tidak ditemukan, format data salah).
        // - Blok try memuat kode yang "berisiko gagal". Begitu exception terlempar (throw),
        //   eksekusi langsung LOMPAT keluar dari try menuju catch yang tipenya cocok.
        // - Di sini seluruh umur game (Application.Run) dibungkus try supaya dua jenis
        //   kegagalan startup yang sudah diprediksi (map rusak, data rusak) ditampilkan
        //   sebagai pesan ramah, bukan jendela error bawaan yang menakutkan.
        {
            // [MATERI 6 — Association, Composition, dan Aggregation] Main membuat GameForm; GameForm-lah yang memiliki seluruh objek game.
            // [MATERI 9 — Winform GUI, OOP, dan Event] `Application.Run` menyalakan message loop WinForms (event OS → form).
            Application.Run(new GameForm());
            // Dua hal terjadi dalam satu baris:
            // (1) `new GameForm()` = KOMPOSISI: membuat objek jendela utama. Constructor
            //     GameForm (UI/GameForm.cs) membangun seluruh dunia game secara berantai:
            //     Game, Player, peta, sistem waktu, dll. mulai hidup dari sini.
            // (2) `Application.Run(...)` = menjalankan message loop (pompa pesan Windows):
            //     perulangan tak berujung yang mengantre pesan dari OS (klik mouse, tekan
            //     tombol, permintaan gambar ulang, tick Timer) lalu meneruskannya ke form.
            // Program "menetap" di baris ini berjam-jam selama game dimainkan — Main() baru
            // lanjut ke baris sesudahnya SETELAH jendela game ditutup.
        }
        catch (MapFormatException ex)
        // catch (TipeException nama) = "jika error yang terlempar bertipe ini, tangani di sini".
        // MapFormatException (didefinisikan di World/MapFormatException.cs) dilempar oleh
        // MapLoader saat file peta (Content/*.txt) rusak atau tidak ada. `ex` = objek
        // exception yang tertangkap; ex.Message = pesan kesalahan yang ditulis saat throw.
        {
            // farm.txt rusak / tidak ada
            MessageBox.Show(ex.Message, "Gagal memuat map", MessageBoxButtons.OK, MessageBoxIcon.Error);
            // MessageBox.Show = dialog bawaan Windows. Parameternya berurutan:
            // (1) teks isi pesan (diambil dari exception agar informatif),
            // (2) judul jendela dialog,
            // (3) tombol yang tersedia (hanya OK),
            // (4) ikon (Error = tanda merah).
            // Setelah blok catch selesai, program berhenti NORMAL — bukan crash dengan
            // jejak error (stack trace) yang membingungkan pemain.
        }
        catch (GameDataException ex)
        // Catch kedua untuk jenis error berbeda: GameDataException (Data/GameDataException.cs)
        // dilempar saat file data JSON (crops.json, dsb.) rusak atau tidak ada. Ini contoh
        // CUSTOM EXCEPTION: class error buatan sendiri yang mewarisi Exception (dijelaskan
        // penuh di Data/GameDataException.cs).
        // Jika ada beberapa catch, .NET mencocokkan dari ATAS ke BAWAH; catch pertama yang
        // tipenya cocok yang dipakai, sisanya dilewati. Di sini tidak ada catch umum
        // `catch (Exception)`, artinya error SELAIN dua jenis ini tetap menghentikan program
        // (unhandled exception) — disengaja, agar bug tak terduga tetap terlihat saat dev.
        {
            // crops.json rusak / tidak ada
            MessageBox.Show(ex.Message, "Gagal memuat data", MessageBoxButtons.OK, MessageBoxIcon.Error);
            // Penjelasan parameter MessageBox sudah ada di catch pertama (hindari pengulangan).
        }
    }
}
