using System.Collections.Generic;
using UnityEngine;

// A* di grid setengah kotak. Gedung menghalangi jalan, kecuali gedung asal dan tujuan.
public static class Pathfinder
{
    private const float Sel = 0.5f;
    private const int Batas = 100;      // 100 sel = 50 unit dari tengah
    private const int MaksCek = 6000;

    private static readonly Vector2Int[] Arah =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    public static List<Vector2> Cari(Vector2 dari, Vector2 ke)
    {
        Vector2Int awal = KeSel(dari), akhir = KeSel(ke);
        Building gedungAsal = GedungDi(dari), gedungTujuan = GedungDi(ke);

        var antre = new List<(float nilai, Vector2Int sel)>();
        var datang = new Dictionary<Vector2Int, Vector2Int>();
        var biaya = new Dictionary<Vector2Int, float> { [awal] = 0f };
        Masuk(antre, (0f, awal));

        int cek = 0;
        while (antre.Count > 0 && cek++ < MaksCek)
        {
            Vector2Int kini = Keluar(antre);
            if (kini == akhir)
            {
                var jalur = new List<Vector2> { ke };
                while (datang.TryGetValue(kini, out Vector2Int sebelum))
                {
                    kini = sebelum;
                    if (kini != awal) jalur.Add((Vector2)kini * Sel);
                }
                jalur.Reverse();
                return jalur;
            }

            foreach (var a in Arah)
            {
                Vector2Int n = kini + a;
                if (Mathf.Abs(n.x) > Batas || Mathf.Abs(n.y) > Batas) continue;

                Building halangan = GedungDi((Vector2)n * Sel);
                if (halangan != null && halangan != gedungAsal && halangan != gedungTujuan) continue;

                if (n != akhir && !PetaKampus.BisaLewat((Vector2)n * Sel)) continue; // Pagar dan rawa

                // Jalan lebih disukai
                float baru = biaya[kini] + a.magnitude * (PetaKampus.AdaJalan((Vector2)n * Sel) ? 0.6f : 1f);
                if (biaya.TryGetValue(n, out float lama) && lama <= baru) continue;

                biaya[n] = baru;
                datang[n] = kini;
                Masuk(antre, (baru + Vector2Int.Distance(n, akhir), n));
            }
        }

        return new List<Vector2> { ke }; // Tidak ketemu: jalan lurus saja
    }

    private static Vector2Int KeSel(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x / Sel), Mathf.RoundToInt(p.y / Sel));

    private static Building GedungDi(Vector2 p)
    {
        foreach (var b in Building.Semua)
        {
            if (b.data == null) continue;
            Vector2 pusat = b.transform.position;
            if (Mathf.Abs(p.x - pusat.x) < b.data.size.x * 0.5f && Mathf.Abs(p.y - pusat.y) < b.data.size.y * 0.5f) return b;
        }
        return null;
    }

    // Binary heap sederhana
    private static void Masuk(List<(float nilai, Vector2Int sel)> h, (float nilai, Vector2Int sel) x)
    {
        h.Add(x);
        int i = h.Count - 1;
        while (i > 0 && h[(i - 1) / 2].nilai > h[i].nilai)
        {
            (h[i], h[(i - 1) / 2]) = (h[(i - 1) / 2], h[i]);
            i = (i - 1) / 2;
        }
    }

    private static Vector2Int Keluar(List<(float nilai, Vector2Int sel)> h)
    {
        Vector2Int hasil = h[0].sel;
        h[0] = h[h.Count - 1];
        h.RemoveAt(h.Count - 1);
        int i = 0;
        while (true)
        {
            int kecil = i, kiri = i * 2 + 1, kanan = i * 2 + 2;
            if (kiri < h.Count && h[kiri].nilai < h[kecil].nilai) kecil = kiri;
            if (kanan < h.Count && h[kanan].nilai < h[kecil].nilai) kecil = kanan;
            if (kecil == i) return hasil;
            (h[i], h[kecil]) = (h[kecil], h[i]);
            i = kecil;
        }
    }
}
