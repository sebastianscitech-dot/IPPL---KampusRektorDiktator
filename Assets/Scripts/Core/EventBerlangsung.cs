using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class EventAktif
{
    public string judul;
    public int mulaiHari;    // Hari dipilih; efek mulai besoknya
    public int berakhirHari; // Hari terakhir efek berlaku
    public float pengaliUKT = 1f;
    public int biayaPerBangunan;
    public float auraHarian;
    public int menginap;
}

// Event yang efeknya berjalan beberapa hari, ditampilkan sebagai daftar di bawah penunjuk waktu
public class EventBerlangsung : MonoBehaviour
{
    public static EventBerlangsung Instance { get; private set; }

    public GameObject panel;
    public TMP_Text textDaftar;

    public List<EventAktif> daftar = new List<EventAktif>();

    private void Awake() => Instance = this;

    private static int Hari => GameManager.Instance.CurrentDay;
    private static bool Jalan(EventAktif e) => Hari > e.mulaiHari && Hari <= e.berakhirHari;

    public bool Ada(string judul) => daftar.Exists(e => e.judul == judul && Hari <= e.berakhirHari);

    public void Mulai(GameEvent evt, int lama)
    {
        daftar.Add(new EventAktif
        {
            judul = evt.eventTitle,
            // Menginap berlaku sejak malam ini, efek lain mulai besok
            mulaiHari = evt.mahasiswaMenetap > 0 ? Hari - 1 : Hari,
            berakhirHari = evt.mahasiswaMenetap > 0 ? Hari + lama - 1 : Hari + lama,
            menginap = evt.mahasiswaMenetap,
            pengaliUKT = evt.pengaliUKT,
            biayaPerBangunan = evt.biayaPerBangunan,
            auraHarian = evt.auraHarian
        });
    }

    public float PengaliUKT
    {
        get
        {
            float kali = 1f;
            foreach (var e in daftar)
                if (Jalan(e)) kali *= e.pengaliUKT;
            return kali;
        }
    }

    public void Pagi()
    {
        foreach (var e in daftar)
        {
            if (!Jalan(e)) continue;
            if (e.biayaPerBangunan > 0) ResourceManager.Instance.ForceSpendMoney(e.biayaPerBangunan * Building.Semua.Count);
            if (e.auraHarian != 0f) AuraManager.Instance.AddAura(e.auraHarian);
            if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat($"{e.judul} masih berlangsung");
        }
    }

    public void Bersihkan() => daftar.RemoveAll(e => Hari > e.berakhirHari);

    private void Update()
    {
        if (GameManager.Instance == null) return;
        panel.SetActive(daftar.Count > 0);
        if (daftar.Count == 0) return;

        var baris = new List<string>();
        foreach (var e in daftar)
        {
            string efek = "";
            if (e.pengaliUKT != 1f) efek += $"UKT x{e.pengaliUKT}  ";
            if (e.biayaPerBangunan > 0) efek += $"-{e.biayaPerBangunan}/bangunan  ";
            if (e.auraHarian != 0f) efek += $"Aura {e.auraHarian:+0;-0}";
            if (e.menginap > 0) efek += $"{e.menginap} mahasiswa menginap";
            int sisa = e.berakhirHari - Mathf.Max(Hari - 1, e.mulaiHari);
            baris.Add($"<b>{e.judul}</b> ({(Hari == e.mulaiHari ? "mulai besok, " : "")}{sisa} hari)\n<size=80%>{efek}</size>");
        }
        textDaftar.text = string.Join("\n", baris);
        RectTransform r = (RectTransform)panel.transform;
        r.sizeDelta = new Vector2(r.sizeDelta.x, 16f + daftar.Count * 64f);
    }
}
