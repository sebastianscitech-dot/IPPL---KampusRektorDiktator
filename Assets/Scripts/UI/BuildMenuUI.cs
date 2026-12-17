using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Menu di sisi kiri saat mode bangun
public class BuildMenuUI : MonoBehaviour
{
    public GameObject panel;
    public TextMeshProUGUI textInfo;
    public Button btnUpgrade;
    public Button btnPindah;
    public Button btnHancurkan;

    private void Start()
    {
        BuildManager.Instance.OnBuildModeToggled += Tampil;
        BuildManager.Instance.OnBerubah += Gambar;
        foreach (var d in BuildManager.Instance.jenis)
        {
            Transform t = Tombol(d.type);
            if (t == null) continue;
            BuildingType tipe = d.type;
            t.gameObject.AddComponent<PenunjukArahkan>().saatMasuk = () => TampilkanSyarat(tipe);
            warnaTombol = t.GetComponent<Image>().color;
        }
        // Tombol Jalan dibuat dari salinan tombol Kelas
        tombolJalan = Instantiate(Tombol(BuildingType.Kelas).gameObject, panel.transform).GetComponent<Button>();
        tombolJalan.name = "BtnJalan";
        Destroy(tombolJalan.GetComponent<PenunjukArahkan>());
        tombolJalan.onClick = new Button.ButtonClickedEvent();
        tombolJalan.onClick.AddListener(BuildManager.Instance.PilihJalan);

        // Deskripsi berada di bawah tombol terbawah; huruf mengecil kalau isinya panjang
        RectTransform info = textInfo.rectTransform;
        info.anchoredPosition = new Vector2(info.anchoredPosition.x, -175f);
        info.sizeDelta = new Vector2(info.sizeDelta.x, 200f);
        textInfo.enableAutoSizing = true;
        textInfo.fontSizeMin = 14f;
        textInfo.fontSizeMax = textInfo.fontSize;

        Tampil(BuildManager.Instance.isBuildMode);
    }

    private void OnDestroy()
    {
        if (BuildManager.Instance == null) return;
        BuildManager.Instance.OnBuildModeToggled -= Tampil;
        BuildManager.Instance.OnBerubah -= Gambar;
    }

    private Color warnaTombol;
    private Button tombolJalan;

    private Transform Tombol(BuildingType tipe) => panel.transform.Find("BtnBangun" + tipe);

    private void TampilkanSyarat(BuildingType tipe)
    {
        if (BuildManager.Instance.Terbuka(tipe)) return;
        foreach (var s in Aturan.UrutanBuka)
            if (s.tipe == tipe) textInfo.text = $"Terbuka kalau uang mencapai {s.uang} dan ada {s.mahasiswa} mahasiswa";
    }

    // Yang sudah terbuka tampil berurutan, ditambah satu kotak ??? untuk yang berikutnya
    private void SusunTombol()
    {
        BuildManager bm = BuildManager.Instance;
        var urutan = new System.Collections.Generic.List<BuildingType> { BuildingType.Kelas, BuildingType.RuangDosen };
        foreach (var s in Aturan.UrutanBuka)
        {
            urutan.Add(s.tipe);
            if (!bm.Terbuka(s.tipe)) break;
        }
        if (bm.Terbuka(BuildingType.RuangBawahTanah)) urutan.Add(BuildingType.RuangBawahTanah);

        if (tombolJalan != null)
        {
            RectTransform rj = (RectTransform)tombolJalan.transform;
            rj.anchoredPosition = new Vector2(rj.anchoredPosition.x, 319f);
            rj.sizeDelta = new Vector2(rj.sizeDelta.x, 42f);
            tombolJalan.GetComponentInChildren<TMP_Text>(true).text = $"Jalan ({GameManager.Harga(Aturan.BiayaJalan)}/petak)";
        }

        foreach (var d in bm.jenis)
        {
            Transform t = Tombol(d.type);
            if (t == null) continue;
            int posisi = urutan.IndexOf(d.type);
            t.gameObject.SetActive(posisi >= 0);
            if (posisi < 0) continue;

            RectTransform r = (RectTransform)t;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, 319f - (posisi + 1) * 46f);
            r.sizeDelta = new Vector2(r.sizeDelta.x, 42f);
            bool buka = bm.Terbuka(d.type);
            t.GetComponent<Image>().color = buka ? warnaTombol : new Color(0.04f, 0.04f, 0.05f, 1f);
            TMP_Text teks = t.GetComponentInChildren<TMP_Text>(true);
            teks.text = buka ? $"{d.buildingName} ({BuildManager.Harga(d.cost)})" : "???";
        }
    }

    private void Tampil(bool aktif)
    {
        panel.SetActive(aktif);
        Gambar();
    }

    private void Gambar()
    {
        BuildManager bm = BuildManager.Instance;
        Building b = bm.Terpilih;

        btnUpgrade.gameObject.SetActive(b != null);
        btnPindah.gameObject.SetActive(b != null);
        btnHancurkan.gameObject.SetActive(b != null);

        SusunTombol();

        string isi = "";
        if (b != null)
        {
            isi = $"{b.data.buildingName} (Lv {b.level}/{Building.LevelMaks})\n{b.data.keterangan}\n";
            if (b.Kapasitas > 0) isi += $"Kapasitas {b.Kapasitas}\n";
            if (b.AuraHarian > 0) isi += $"Aura +{b.AuraHarian}/hari\n";
            if (b.level < Building.LevelMaks) isi += $"Upgrade: {BuildManager.Harga(b.BiayaUpgrade)}\n";
        }
        else if (bm.Dipilih != null) isi = bm.Dipilih.keterangan + "\n";

        textInfo.text = isi + bm.Pesan;
    }
}
