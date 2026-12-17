using UnityEngine;
using UnityEngine.UI;

// Penunjuk waktu setengah oval: Pagi (kuning), Siang (biru), Malam (abu-abu), dengan jarum
public class DialWaktu : MaskableGraphic
{
    public Color warnaPagi = new Color(1f, 0.85f, 0.2f);
    public Color warnaSiang = new Color(0.15f, 0.6f, 0.9f);
    public Color warnaMalam = new Color(0.4f, 0.4f, 0.48f);
    public Color warnaJarum = Color.white;

    private float kemajuan;

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (!Application.isPlaying || gm == null) return;
        if (!Mathf.Approximately(kemajuan, gm.KemajuanHari))
        {
            kemajuan = gm.KemajuanHari;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        Vector2 pusat = new Vector2(r.center.x, r.yMin);
        float rx = r.width * 0.5f, ry = r.height;

        float total = 100f, pagi = 20f, siang = 60f;
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            total = gm.durasiPagi + gm.durasiSiang + gm.durasiMalam;
            pagi = gm.durasiPagi;
            siang = gm.durasiSiang;
        }

        Juring(vh, pusat, rx, ry, 0f, pagi / total, warnaPagi);
        Juring(vh, pusat, rx, ry, pagi / total, (pagi + siang) / total, warnaSiang);
        Juring(vh, pusat, rx, ry, (pagi + siang) / total, 1f, warnaMalam);

        Vector2 ujung = Titik(pusat, rx * 0.95f, ry * 0.95f, kemajuan);
        Vector2 arah = (ujung - pusat).normalized;
        Vector2 samping = new Vector2(-arah.y, arah.x);
        Vector2 leher = ujung - arah * 16f;
        Segitiga(vh, pusat + samping * 4f, leher + samping * 3f, leher - samping * 3f, warnaJarum);
        Segitiga(vh, pusat + samping * 4f, leher - samping * 3f, pusat - samping * 4f, warnaJarum);
        Segitiga(vh, leher + samping * 10f, ujung, leher - samping * 10f, warnaJarum);
    }

    // 0 = paling kiri, 1 = paling kanan
    private static Vector2 Titik(Vector2 pusat, float rx, float ry, float t)
    {
        float sudut = Mathf.PI * (1f - t);
        return pusat + new Vector2(Mathf.Cos(sudut) * rx, Mathf.Sin(sudut) * ry);
    }

    private void Juring(VertexHelper vh, Vector2 pusat, float rx, float ry, float dari, float ke, Color warna)
    {
        const int potong = 24;
        for (int i = 0; i < potong; i++)
            Segitiga(vh, pusat, Titik(pusat, rx, ry, Mathf.Lerp(dari, ke, i / (float)potong)),
                Titik(pusat, rx, ry, Mathf.Lerp(dari, ke, (i + 1) / (float)potong)), warna);
    }

    private static void Segitiga(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color warna)
    {
        int n = vh.currentVertCount;
        vh.AddVert(a, warna, Vector2.zero);
        vh.AddVert(b, warna, Vector2.zero);
        vh.AddVert(c, warna, Vector2.zero);
        vh.AddTriangle(n, n + 1, n + 2);
    }
}
