// =====================================================================
// SUMMARY — InputManager.cs
// Jenis: class (C# .NET 10, WinForms, GDI+)
// Peran dalam proyek: pusat data input keyboard & mouse. GameForm MENCATAT kejadian input ke sini, lalu
//   Game/state MEMBACAnya lewat pertanyaan siap pakai: jalan (8 arah), pakai alat, interaksi, navigasi menu,
//   pilih slot toolbar, posisi mouse.
// Ketergantungan: tidak memakai kelas proyek lain (hanya tipe bawaan: Keys, MouseButtons, Point, Vector2);
//   diisi oleh UI/GameForm.cs (penerjemah event WinForms), dibaca oleh Game dan semua state.
// Materi PBO: konsep EVENT vs POLLING — konsep utama file ini, dijelaskan penuh di bawah; ditambah
//   encapsulation, koleksi HashSet (Set), property turunan (menghitung dari data dasar).
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation);
//   9 Winform GUI, OOP, dan Event
// =====================================================================

namespace FarmGame.Core;

/// <summary>
/// Mencatat tombol keyboard & mouse yang sedang ditahan dan yang baru ditekan di frame ini.
/// GameForm mengisi datanya, Game / state yang membacanya.
/// </summary>
// KONSEP UTAMA — INPUT: EVENT (KEJADIAN) vs POLLING (PENGECEKAN BERKALA), dijelaskan penuh di sini:
// (1) APA ITU EVENT: program GUI tidak berjalan lurus dari atas ke bawah; ia bereaksi terhadap KEJADIAN
//     (event) yang dikirim OS — tombol ditekan, mouse digerakkan, jendela di-resize, dst. Di WinForms, setiap
//     Control punya event bernama KeyDown, KeyUp, MouseDown, MouseMove, MouseWheel; kita MEMASANG method
//     handler (di UI/GameForm.cs) yang otomatis dipanggil SETIAP kali kejadian itu terjadi.
// (2) MASALAHNYA: kalau logika game ditulis langsung di handler event, logika itu jalan DI LUAR loop Update:
//     waktunya tidak terkendali, urutannya campur aduk dengan update dunia, dan satu tombol bisa memicu efek
//     berkali-kali (OS mengirim "auto-repeat" KeyDown berulang selama tombol ditahan).
// (3) SOLUSI PROYEK INI — DUA LAPIS:
//     - LAPIS EVENT: GameForm menerima event WinForms dan hanya MENCATAT ke InputManager (KeyDown(), KeyUp(),
//       MouseDown(), SetMousePosition(), ...). Tidak ada logika game di sini.
//     - LAPIS POLLING: saat Update frame berjalan, game MEMBACA catatan itu (IsHeld, WasPressed, MousePosition)
//       kapan pun ia butuh. Semua keputusan input diproses rapi di dalam frame, tepat sekali per frame.
// (4) BEDA "DITAHAN" vs "BARU DITEKAN": _heldKeys = tombol yang masih ditekan (gerak kontinu: berjalan, isi
//     tenaga lempar). _pressedKeys = tombol yang BARU turun frame ini saja (aksi sekali: pakai alat, buka
//     menu). Setelah EndFrame() di akhir frame, daftar "baru ditekan" dikosongkan sehingga SATU tekanan =
//     SATU aksi. Tanpa pembedaan ini, menahan tombol akan memicu aksinya terus-menerus.
// (5) Penerapan: bandingkan GetMoveVector() (pakai IsHeld — jalan selama ditahan) dengan UseToolPressed
//     (pakai WasPressed — ayun sekali per tekanan).
// [MATERI 9 — Winform GUI, OOP, dan Event] InputManager menjembatani EVENT WinForms (KeyDown/KeyUp dari GameForm) menjadi data yang di-POLLING game loop.
public class InputManager
{
    // HashSet<T>: kumpulan TANPA duplikat; cek "apakah berisi x" (Contains) dan tambah (Add) berjalan O(1).
    // Tipe Keys / MouseButtons = enum WinForms untuk kode tombol (konsep enum: Systems/Season.cs).
    private readonly HashSet<Keys> _heldKeys = new();      // tombol yang sedang ditahan
    private readonly HashSet<Keys> _pressedKeys = new();   // tombol yang BARU ditekan frame ini
    private readonly HashSet<MouseButtons> _heldMouse = new();
    private readonly HashSet<MouseButtons> _pressedMouse = new();   // tombol mouse BARU ditekan
    private readonly HashSet<MouseButtons> _releasedMouse = new();  // tombol mouse BARU dilepas
    private int _wheelDelta;                               // putaran roda mouse frame ini

    // Tombol untuk slot toolbar 1..12: 1 2 3 4 5 6 7 8 9 0 - =
    private static readonly Keys[] SlotKeys =
    {
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6,
        Keys.D7, Keys.D8, Keys.D9, Keys.D0, Keys.OemMinus, Keys.Oemplus
    };

    // ---------- Diisi oleh GameForm ----------

    // Dipanggil GameForm saat event KeyDown. Trik di bawah: HashSet.Add mengembalikan false kalau elemen
    // sudah ada — dipakai menyaring auto-repeat OS, jadi tekanan berulang tidak masuk daftar "baru ditekan".
    public void KeyDown(Keys key)
    {
        // Add() bernilai true hanya kalau tombol belum ditahan sebelumnya
        if (_heldKeys.Add(key))
            _pressedKeys.Add(key);
    }

    public void KeyUp(Keys key) => _heldKeys.Remove(key);

    /// <summary>Catat tombol mouse yang baru ditekan (hanya sekali sampai dilepas).</summary>
    public void MouseDown(MouseButtons button)
    {
        if (_heldMouse.Add(button))
            _pressedMouse.Add(button);
    }

    // MouseUp dicatat ke daftar "baru dilepas" (mis. dipakai untuk melepas kail saat memancing).
    public void MouseUp(MouseButtons button)
    {
        _heldMouse.Remove(button);
        _releasedMouse.Add(button);
    }

    public void MouseWheel(int delta) => _wheelDelta += delta;

    /// <summary>Posisi mouse di koordinat game (960x576), bukan koordinat jendela. Diisi GameForm.</summary>
    // [MATERI 5 — Enkapsulasi (Encapsulation)] `private set`: posisi mouse dicatat lewat event, tapi hanya bisa diubah dari dalam class ini.
    public Point MousePosition { get; private set; } = new(-1, -1);

    public void SetMousePosition(Point position) => MousePosition = position;

    /// <summary>Dipanggil saat jendela kehilangan fokus (Alt+Tab) supaya tombol tidak "nyangkut".</summary>
    public void ReleaseAll()
    {
        _heldKeys.Clear();
        _heldMouse.Clear();
    }

    // Dipanggil Game.Update di akhir TIAP frame: semua kejadian "frame ini" (baru ditekan, baru dilepas,
    // putaran roda) dianggap sudah selesai diproses lalu dikosongkan. Inilah jantung pembedaan pressed vs held.
    /// <summary>Dipanggil di akhir setiap frame.</summary>
    public void EndFrame()
    {
        _pressedKeys.Clear();
        _pressedMouse.Clear();
        _releasedMouse.Clear();
        _wheelDelta = 0;
    }

    // ---------- Dibaca oleh game ----------

    // Method & property "kenyamanan" di bawah: data dasar (HashSet) dibungkus jadi pertanyaan yang enak
    // dibaca — mis. IsRunning = "apakah Shift ditahan?". Pemanggil tidak perlu tahu tombol persisnya
    // (encapsulation); ganti kontrol tinggal ubah di satu tempat ini.
    public bool IsHeld(Keys key) => _heldKeys.Contains(key);

    public bool WasPressed(Keys key) => _pressedKeys.Contains(key);

    public bool IsMouseHeld(MouseButtons button) => _heldMouse.Contains(button);

    public bool MouseDownPressed(MouseButtons button) => _pressedMouse.Contains(button);

    public bool MouseUpPressed(MouseButtons button) => _releasedMouse.Contains(button);

    public bool IsRunning => IsHeld(Keys.ShiftKey);

    /// <summary>Pakai alat: C atau klik kiri.</summary>
    public bool UseToolPressed => WasPressed(Keys.C) || _pressedMouse.Contains(MouseButtons.Left);

    /// <summary>Periksa / panen / makan: X atau klik kanan.</summary>
    /// <summary>C atau klik kiri sedang DITAHAN (isi tenaga lempar, gulung senar).</summary>
    public bool UseToolHeld => IsHeld(Keys.C) || _heldMouse.Contains(MouseButtons.Left);

    public bool InteractPressed => WasPressed(Keys.X) || _pressedMouse.Contains(MouseButtons.Right);

    /// <summary>Lanjut (layar ringkasan): Enter, Spasi, atau tombol aksi.</summary>
    public bool ConfirmPressed => WasPressed(Keys.Enter) || WasPressed(Keys.Space) || UseToolPressed || InteractPressed;

    // ---------- MVP 2: menu (toko) ----------

    /// <summary>Naik di menu: W / panah atas / roda mouse ke atas.</summary>
    public bool MenuUpPressed => WasPressed(Keys.W) || WasPressed(Keys.Up) || WheelDirection < 0;

    /// <summary>Turun di menu: S / panah bawah / roda mouse ke bawah.</summary>
    public bool MenuDownPressed => WasPressed(Keys.S) || WasPressed(Keys.Down) || WheelDirection > 0;

    /// <summary>Pilih / beli: C, Enter, Spasi, atau klik kiri.</summary>
    public bool MenuSelectPressed => UseToolPressed || WasPressed(Keys.Enter) || WasPressed(Keys.Space);

    /// <summary>Tutup menu: Esc, X, atau klik kanan.</summary>
    public bool MenuClosePressed => WasPressed(Keys.Escape) || InteractPressed;

    /// <summary>Slot yang dipilih lewat tombol angka, atau -1 kalau tidak ada.</summary>
    public int GetPressedSlot()
    {
        for (int i = 0; i < SlotKeys.Length; i++)
        {
            if (WasPressed(SlotKeys[i]))
                return i;
        }
        return -1;
    }

    /// <summary>Arah roda mouse: +1 (putar ke bawah = slot kanan), -1 (ke atas), 0 (diam).</summary>
    // Delta roda WinForms bernilai positif saat digulung KE ATAS; dibalik dengan tanda minus supaya arahnya
    // cocok dengan susunan slot toolbar. Math.Sign menyederhanakan jadi +1 / -1 / 0.
    public int WheelDirection => Math.Sign(-_wheelDelta);

    /// <summary>Arah gerak 8 arah dari WASD / panah. Dinormalkan supaya diagonal tidak lebih cepat.</summary>
    // Vector2 = struktur matematika (x, y) bertipe float dari System.Numerics (beda dengan Point yang
    // bilangan bulat — cocok untuk arah/kecepatan, bukan piksel layar).
    // Tanpa Normalize, panjang vektor diagonal = akar(1^2+1^2) = 1,41 -> jalan menyamping LEBIH CEPAT dari
    // jalan lurus. Normalize membuat panjang vektor jadi 1 (arah tetap dipertahankan); besar kecepatannya
    // baru ditentukan pemain (PlayerWalkSpeed * arah). Itulah makna "dinormalkan" di summary di bawah.
    public Vector2 GetMoveVector()
    {
        Vector2 dir = Vector2.Zero;
        if (IsHeld(Keys.W) || IsHeld(Keys.Up)) dir.Y -= 1;
        if (IsHeld(Keys.S) || IsHeld(Keys.Down)) dir.Y += 1;
        if (IsHeld(Keys.A) || IsHeld(Keys.Left)) dir.X -= 1;
        if (IsHeld(Keys.D) || IsHeld(Keys.Right)) dir.X += 1;

        if (dir != Vector2.Zero)
            dir = Vector2.Normalize(dir);
        return dir;
    }
}
