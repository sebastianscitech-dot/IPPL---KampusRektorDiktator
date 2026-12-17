using System.Collections.Generic;
using UnityEngine;

// Lahan kampus (awal area ITK) sesuai sketsa: ukuran maksimum dan jalan yang sudah ada
public class PetaKampus : MonoBehaviour
{
    public static PetaKampus Instance { get; private set; }

    public static readonly Rect Kotak = Rect.MinMaxRect(-28.6f, -18.4f, 56.5f, 24.2f);
    private const float LebarJalan = 0.45f;

    private static readonly Vector2[][] JalanAsli =
    {
        new[] { new Vector2(-7.6f, 1.0f), new Vector2(-7.2f, -0.2f), new Vector2(-6.7f, -1.5f), new Vector2(-6.0f, -2.6f), new Vector2(-4.8f, -3.5f), new Vector2(-3.5f, -4.6f), new Vector2(-2.1f, -5.8f), new Vector2(-0.6f, -6.6f) },
        new[] { new Vector2(1.9f, 3.6f), new Vector2(2.0f, 2.3f), new Vector2(2.1f, 0.6f), new Vector2(2.1f, -1.9f), new Vector2(1.8f, -2.9f), new Vector2(1.2f, -3.5f), new Vector2(0.6f, -4.1f), new Vector2(-0.0f, -4.8f), new Vector2(-0.3f, -5.5f), new Vector2(-0.6f, -6.6f) },
        new[] { new Vector2(9.7f, 1.8f), new Vector2(9.7f, 1.0f), new Vector2(9.4f, -0.2f), new Vector2(8.9f, -1.5f), new Vector2(8.3f, -2.7f), new Vector2(7.4f, -3.8f), new Vector2(6.6f, -4.8f), new Vector2(5.8f, -5.4f), new Vector2(4.4f, -5.8f), new Vector2(3.1f, -6.1f), new Vector2(1.0f, -6.4f), new Vector2(-0.6f, -6.5f) },
        new[] { new Vector2(-0.6f, -6.6f), new Vector2(-0.9f, -8.1f), new Vector2(-1.1f, -9.5f), new Vector2(-1.2f, -11.7f), new Vector2(-1.4f, -13.2f), new Vector2(-1.7f, -14.8f), new Vector2(-1.8f, -16.5f), new Vector2(-1.8f, -17.6f), new Vector2(-1.9f, -21.0f), new Vector2(-1.9f, -22.4f), new Vector2(-1.4f, -23.5f), new Vector2(-1.4f, -23.9f), new Vector2(-1.7f, -24.4f), new Vector2(-1.8f, -25.0f) },
        new[] { new Vector2(-1.8f, -17.6f), new Vector2(-0.5f, -17.2f), new Vector2(1.6f, -17.0f), new Vector2(3.3f, -16.8f), new Vector2(5.6f, -16.4f), new Vector2(7.7f, -16.1f), new Vector2(9.7f, -15.7f), new Vector2(12.2f, -15.3f), new Vector2(14.8f, -14.9f), new Vector2(18.0f, -14.5f), new Vector2(21.4f, -14.2f), new Vector2(24.1f, -14.0f), new Vector2(24.7f, -13.8f), new Vector2(26.2f, -13.0f), new Vector2(27.3f, -12.6f), new Vector2(28.1f, -11.9f) }
    };

    private static readonly HashSet<Vector2Int> jalanAsli = new HashSet<Vector2Int>();
    private static readonly HashSet<Vector2Int> jalanBangun = new HashSet<Vector2Int>();
    private static readonly Color32 WarnaJalan = new Color32(232, 214, 150, 255);

    private const int Piksel = 8; // piksel per unit
    private Color32[] dasar; // tanah + jalan lama, tanpa jalan buatan
    private Texture2D tekstur;
    private Rect luas;
    private int w, h;
    private bool perluGambar;

    private void Awake()
    {
        Instance = this;
        jalanBangun.Clear();
        Gambar();
    }

    public static bool DiLahan(Vector2 p) => Kotak.Contains(p);
    public static bool BisaLewat(Vector2 p) => DiLahan(p);

    private static Vector2Int Petak(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
    public static bool AdaJalan(Vector2 p) => jalanBangun.Contains(Petak(p)) || jalanAsli.Contains(Petak(p));
    public static bool AdaJalanBangun(Vector2Int petak) => jalanBangun.Contains(petak);

    // Seluruh tapak gedung harus di dalam lahan, di luar rawa, dan tidak menimpa jalan
    public static bool BisaDibangun(Vector2 pos, Vector2Int ukuran)
    {
        float x = ukuran.x * 0.5f - 0.05f, y = ukuran.y * 0.5f - 0.05f;
        for (int i = 0; i <= ukuran.x * 2; i++)
            for (int j = 0; j <= ukuran.y * 2; j++)
            {
                var p = pos + new Vector2(Mathf.Lerp(-x, x, i / (ukuran.x * 2f)), Mathf.Lerp(-y, y, j / (ukuran.y * 2f)));
                if (!BisaLewat(p) || jalanBangun.Contains(Petak(p))) return false;
            }
        foreach (var petak in jalanAsli)
            if (Mathf.Abs(petak.x - pos.x) < ukuran.x * 0.5f && Mathf.Abs(petak.y - pos.y) < ukuran.y * 0.5f) return false;
        return true;
    }

    public static bool BisaDibuatJalan(Vector2Int petak) =>
        BisaLewat(petak) && !AdaJalan(petak) && Building.Kosong(petak, Vector2Int.one);

    public void TambahJalan(Vector2Int petak) => perluGambar |= jalanBangun.Add(petak);
    public void HapusJalan(Vector2Int petak) => perluGambar |= jalanBangun.Remove(petak);

    public static int[] DataJalan()
    {
        var hasil = new List<int>();
        foreach (var p in jalanBangun) { hasil.Add(p.x); hasil.Add(p.y); }
        return hasil.ToArray();
    }

    public void PulihkanJalan(int[] data)
    {
        jalanBangun.Clear();
        perluGambar = true;
        if (data == null) return;
        for (int i = 0; i + 1 < data.Length; i += 2) TambahJalan(new Vector2Int(data[i], data[i + 1]));
    }

    private void LateUpdate()
    {
        if (!perluGambar) return;
        perluGambar = false;

        var warna = (Color32[])dasar.Clone();
        foreach (var petak in jalanBangun)
        {
            Cap(warna, petak, LebarJalan);
            // Sambungkan ke petak jalan di sebelahnya; serong hanya kalau tidak ada belokan siku
            foreach (var arah in Tetangga)
            {
                Vector2Int n = petak + arah;
                if (!AdaJalan(n)) continue;
                if (arah.x != 0 && arah.y != 0 && (AdaJalan(petak + new Vector2Int(arah.x, 0)) || AdaJalan(petak + new Vector2Int(0, arah.y)))) continue;
                Garis(warna, petak, n, LebarJalan);
            }
        }
        tekstur.SetPixels32(warna);
        tekstur.Apply();
    }

    private static readonly Vector2Int[] Tetangga =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    private void Cap(Color32[] warna, Vector2 p, float radius) => Cap(warna, p, radius, WarnaJalan);

    private void Cap(Color32[] warna, Vector2 p, float radius, Color32 c)
    {
        int cx = Mathf.RoundToInt((p.x - luas.xMin) * Piksel), cy = Mathf.RoundToInt((p.y - luas.yMin) * Piksel), r = Mathf.RoundToInt(radius * Piksel);
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r && cx + x >= 0 && cx + x < w && cy + y >= 0 && cy + y < h) warna[(cy + y) * w + cx + x] = c;
    }

    private void Garis(Color32[] warna, Vector2 a, Vector2 b, float radius)
    {
        int langkah = Mathf.CeilToInt(Vector2.Distance(a, b) * 4f) + 1;
        for (int i = 0; i <= langkah; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)langkah);
            if (DiLahan(p)) Cap(warna, p, radius);
        }
    }

    // Tanah digambar lewat kode: hutan di luar pagar, rumput di dalam, lalu jalan
    private void Gambar()
    {
        luas = Rect.MinMaxRect(Kotak.xMin - 4f, Kotak.yMin - 4f, Kotak.xMax + 4f, Kotak.yMax + 4f);
        w = Mathf.CeilToInt(luas.width * Piksel);
        h = Mathf.CeilToInt(luas.height * Piksel);
        dasar = new Color32[w * h];
        var hutan = new Color(0.12f, 0.24f, 0.14f);
        var rumput = new Color(0.33f, 0.55f, 0.27f);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(luas.xMin + (x + 0.5f) / Piksel, luas.yMin + (y + 0.5f) / Piksel);
                bool dalam = DiLahan(p);
                float bintik = Mathf.PerlinNoise(p.x * 0.7f, p.y * 0.7f) - 0.5f;
                dasar[y * w + x] = (dalam ? rumput : hutan) * (1f + bintik * (dalam ? 0.12f : 0.45f));
                dasar[y * w + x].a = 255;
            }

        jalanAsli.Clear();
        foreach (var j in JalanAsli)
            for (int i = 1; i < j.Length; i++)
            {
                Garis(dasar, j[i - 1], j[i], LebarJalan);
                int langkah = Mathf.CeilToInt(Vector2.Distance(j[i - 1], j[i]) * 4f) + 1;
                for (int n = 0; n <= langkah; n++)
                {
                    Vector2 p = Vector2.Lerp(j[i - 1], j[i], n / (float)langkah);
                    if (DiLahan(p)) jalanAsli.Add(Petak(p));
                }
            }

        var sudut = new[] { Kotak.min, new Vector2(Kotak.xMax, Kotak.yMin), Kotak.max, new Vector2(Kotak.xMin, Kotak.yMax) };
        for (int i = 0; i < 4; i++) // Pagar batas lahan
        {
            Vector2 a = sudut[i], b = sudut[(i + 1) % 4];
            int langkah = Mathf.CeilToInt(Vector2.Distance(a, b) * 6f);
            for (int n = 0; n <= langkah; n++) Cap(dasar, Vector2.Lerp(a, b, n / (float)langkah), 0.3f, new Color32(92, 64, 40, 255));
        }

        tekstur = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tekstur.SetPixels32(dasar);
        tekstur.Apply();
        var tanah = new GameObject("Tanah").AddComponent<SpriteRenderer>();
        tanah.transform.SetParent(transform, false);
        tanah.sprite = Sprite.Create(tekstur, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Piksel, 0, SpriteMeshType.FullRect);
        tanah.sortingOrder = -20;
        tanah.transform.position = new Vector3(luas.center.x, luas.center.y, 0f);
        if (Camera.main != null) Camera.main.backgroundColor = hutan;
    }
}
