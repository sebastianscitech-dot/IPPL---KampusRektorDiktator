using UnityEngine;

public class StudentAI : HumanAI
{
    // Mahasiswa spesial: tidak pernah terpilih acak untuk dikorbankan
    public bool Spesial { get; private set; }

    [HideInInspector] public int skorsSampai; // Diskors sampai hari ini (termasuk)
    public bool Diskors => skorsSampai > 0 && GameManager.Instance != null && GameManager.Instance.CurrentDay <= skorsSampai;

    public void Skors() => skorsSampai = GameManager.Instance.CurrentDay + Aturan.LamaSkors - 1;

    // Yang diskors keluar kampus sampai masa skorsnya habis
    protected override bool Pulang(GameManager.GamePhase fase) => Diskors || base.Pulang(fase);

    public static int JumlahDiskors =>
        System.Array.FindAll(FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude), m => m.Diskors).Length;

    private SpriteRenderer bintang;
    private static Sprite gambarBintang;

    public void SetSpesial(bool nilai)
    {
        Spesial = nilai;
        if (nilai && bintang == null)
        {
            bintang = new GameObject("Bintang").AddComponent<SpriteRenderer>();
            bintang.sprite = GambarBintang();
            bintang.sortingOrder = 5;
            Vector3 s = transform.lossyScale;
            bintang.transform.SetParent(transform, false);
            bintang.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            bintang.transform.localPosition = new Vector3(0f, 0.5f + 0.3f / s.y, 0f);
        }
        if (bintang != null) bintang.gameObject.SetActive(nilai);
    }

    // Pilihan acak (kubur bukti, event) tidak pernah mengenai yang berbintang
    public static StudentAI[] TanpaBintang() =>
        System.Array.FindAll(FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude), m => !m.Spesial && !m.Diskors);

    public void Hilang()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
        ResourceManager.Instance.RemoveHuman(1);
    }

    public static void Menginapkan(int jumlah, int sampaiHari)
    {
        var calon = new System.Collections.Generic.List<StudentAI>(TanpaBintang());
        for (int i = 0; i < jumlah && calon.Count > 0; i++)
        {
            int k = Random.Range(0, calon.Count);
            calon[k].menginapSampai = sampaiHari;
            calon.RemoveAt(k);
        }
    }

    // Pagi: yang semalam menginap tanpa disuruh bisa jatuh sakit dan tidak kembali
    public static void CekSakit()
    {
        int hari = GameManager.Instance.CurrentDay, sakit = 0;
        foreach (var m in FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude))
        {
            if (m.menginapSampai <= 0 || hari - 1 > m.menginapSampai || Random.value >= 0.15f) continue;
            m.Hilang();
            sakit++;
        }
        if (sakit == 0) return;
        string pesan = $"{sakit} mahasiswa jatuh sakit setelah menginap dan tidak kembali";
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat(pesan);
        Notifikasi.Kirim(pesan);
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        if (bintang != null) bintang.color = new Color(1f, 0.85f, 0.2f, Alfa);
    }

    // Bintang lima sudut digambar lewat kode (huruf bintang tidak ada di font)
    private static Sprite GambarBintang()
    {
        if (gambarBintang != null) return gambarBintang;
        const int n = 64;
        var titik = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float sudut = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? n * 0.5f : n * 0.22f;
            titik[i] = new Vector2(n / 2f + Mathf.Cos(sudut) * r, n / 2f + Mathf.Sin(sudut) * r);
        }
        var tekstur = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool dalam = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                    if (titik[i].y > y != titik[j].y > y &&
                        x < (titik[j].x - titik[i].x) * (y - titik[i].y) / (titik[j].y - titik[i].y) + titik[i].x) dalam = !dalam;
                tekstur.SetPixel(x, y, dalam ? Color.white : Color.clear);
            }
        tekstur.Apply();
        gambarBintang = Sprite.Create(tekstur, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 0.45f);
        return gambarBintang;
    }

    protected override Vector2 PilihTujuan(GameManager.GamePhase fase)
    {
        switch (fase)
        {
            case GameManager.GamePhase.Pagi:
            case GameManager.GamePhase.Siang:
                // Kebanyakan kuliah, sebagian nongkrong
                return Random.value < 0.8f
                    ? DiGedung(BuildingType.Kelas)
                    : DiGedung(BuildingType.Kantin, BuildingType.Perpustakaan, BuildingType.Kelas);
            case GameManager.GamePhase.Malam:
                return Random.value < 0.5f ? DiGedung(BuildingType.Kantin) : Sekitar();
            default:
                return Sekitar();
        }
    }
}
