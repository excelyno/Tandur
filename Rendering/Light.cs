// =====================================================================
// SUMMARY — Light.cs
// Jenis: readonly struct (C# .NET 10, System.Drawing/System.Numerics)
// Peran dalam proyek: data satu sumber cahaya bulat (posisi, jari-jari, warna, intensitas). LampPost,
//   Building, Fireplace, dan ParticleSystem menghasilkan Light; Core/Game.cs mengumpulkannya;
//   Lighting.cs mengubahnya jadi peta cahaya dan bloom.
// Ketergantungan: memakai Vector2 dan Color (BCL); dipakai ILightSource.GetLights(), Core/Game.cs
//   CollectLights, dan Rendering/Lighting.cs (AddLight/DrawBloom).
// Materi PBO: struct (value type) vs class, readonly/imutabilitas, get-only property, static readonly field.
// Materi kuliah (referensi): 2 Class, Object, Atribute, Method, Namespace; 5 Enkapsulasi (Encapsulation); 6 Association, Composition, dan Aggregation
// =====================================================================
namespace FarmGame.Rendering;
// File-scoped namespace FarmGame.Rendering.

/// <summary>Satu sumber cahaya bulat di dunia (piksel logis): lampu, jendela, api, kunang-kunang.</summary>
// [MATERI 2 — Class, Object, Atribute, Method, Namespace] `struct` = value type: nilainya tersalin saat dikirim, berbeda dengan class yang dikirim sebagai referensi.
// `readonly` = field tidak bisa diubah setelah dibuat, jadi Light aman dipindahkan antar method.
public readonly struct Light
{
    // [MATERI 5 — Enkapsulasi (Encapsulation)] Property get-only: hanya constructor yang mengisi, luar hanya bisa membaca.
    public Vector2 Position { get; }
    public float Radius { get; }
    public Color Color { get; }
    public float Intensity { get; }   // 0..1, seberapa kuat menghapus gelap

    // Parameter opsional intensity = 1f: pemanggil boleh tidak menyebutnya (default menyala penuh).
    public Light(Vector2 position, float radius, Color color, float intensity = 1f)
    {
        Position = position;
        Radius = radius;
        Color = color;
        Intensity = intensity;
    }

    /// <summary>Warna cahaya lampu & jendela (kuning hangat).</summary>
    // [MATERI 6 — Association, Composition, dan Aggregation] `static` = satu warna bersama untuk semua Light, bukan milik per objek.
    public static readonly Color Warm = Color.FromArgb(255, 205, 120);
}
