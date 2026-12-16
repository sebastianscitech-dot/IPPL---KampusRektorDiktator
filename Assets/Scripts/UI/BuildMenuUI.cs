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
        Tampil(BuildManager.Instance.isBuildMode);
    }

    private void OnDestroy()
    {
        if (BuildManager.Instance == null) return;
        BuildManager.Instance.OnBuildModeToggled -= Tampil;
        BuildManager.Instance.OnBerubah -= Gambar;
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

        // Harga di tombol mengikuti diskon
        foreach (var d in bm.jenis)
        {
            Transform t = panel.transform.Find("BtnBangun" + d.type);
            if (t != null) t.GetComponentInChildren<TMP_Text>(true).text = $"{d.buildingName} ({BuildManager.Harga(d.cost)})";
        }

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
