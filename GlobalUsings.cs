// =====================================================================
// SUMMARY — GlobalUsings.cs
// Jenis: bukan class — kumpulan `global using` directive (C# 10+)
// Peran dalam proyek: mendaftarkan namespace yang otomatis terbuka di SEMUA file
//   .cs proyek, sehingga file lain tidak perlu menulis `using` berulang di atas.
// Ketergantungan: tidak memakai siapa pun. Dipakai (secara kompilasi) oleh
//   seluruh 170+ file .cs lain.
// Materi PBO/teknis: using directive, global using, namespace.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 7 Abstract Class, Interface, dan Class Library
// =====================================================================
// Using global: berlaku untuk semua file, jadi tiap file tidak perlu menulis ulang.
// `global using X` = perintah ke compiler: "seolah-olah SETIAP file dalam proyek
// menulis `using X` di baris pertamanya". Efeknya: nama-nama class dalam namespace X
// bisa dipakai langsung tanpa menulis nama panjangnya (mis. cukup `Player`, bukan
// `FarmGame.Entities.Player`).
// Kelompok 1 — namespace milik .NET (BCL, Base Class Library):
// [MATERI 7 — Abstract Class, Interface, dan Class Library] BCL adalah "class library" siap pakai: kita memakai class-nya, bukan menulis ulang.
global using System.Diagnostics;
// Alat diagnostik: Debug.WriteLine (log saat development), Stopwatch (ukur waktu eksekusi).
global using System.Drawing.Drawing2D;
// API GDI+ tingkat lanjut untuk menggambar: GraphicsPath (bentuk bebas),
// LinearGradientBrush (gradasi warna), Matrix (transformasi), InterpolationMode
// (kualitas peregangan gambar). Game ini menggambar sendiri lewat GDI+, jadi ini penting.
global using System.Numerics;
// Matematika: Vector2 (posisi/kecepatan float x,y) dipakai Player dan Camera.
// Bedakan dengan System.Drawing.Point (koordinat piksel bulat) — Vector2 untuk
// posisi kontinu (bisa pecahan), Point untuk sel piksel/tile yang bulat.
// Kelompok 2 — namespace milik proyek sendiri (satu baris per "folder" kode):
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] namespace mengelompokkan class; `global using` membuatnya terbuka di semua file.
global using FarmGame.Admin;
global using FarmGame.Animation;
global using FarmGame.Core;
global using FarmGame.Core.States;
global using FarmGame.Data;
global using FarmGame.Entities;
global using FarmGame.Entities.Components;
global using FarmGame.Farming;
global using FarmGame.Fishing;
global using FarmGame.Interfaces;
global using FarmGame.Quests;
global using FarmGame.Items;
global using FarmGame.Rendering;
global using FarmGame.Saving;
global using FarmGame.Shops;
global using FarmGame.Social;
global using FarmGame.Systems;
global using FarmGame.UI;
global using FarmGame.World;
global using FarmGame.World.Locations;
global using FarmGame.World.Objects;
