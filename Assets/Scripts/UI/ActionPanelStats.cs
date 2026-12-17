using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Panel Aksi [Q]: iklan dan Investigator
public class ActionPanelStats : MonoBehaviour
{
    public TextMeshProUGUI textAdsInfo;
    public TextMeshProUGUI textInvInfo;
    public Button btnAds, btnSuap, btnUsir;
    public TextMeshProUGUI textSuapan;
    public Button btnSuapSetengah, btnSuapMaks;

    private void Start()
    {
        btnSuapSetengah.onClick.AddListener(() => Ambil(Aturan.MaksSuap(ResourceManager.Instance.Money) / 2));
        btnSuapMaks.onClick.AddListener(() =>
        {
            // Selama masih berutang, tombol ini menjadi tombol Bayar
            if (ResourceManager.Instance.HutangSuap > 0) DirtyActionManager.Instance.BayarSuap();
            else Ambil(Aturan.MaksSuap(ResourceManager.Instance.Money));
        });
    }

    private static void Ambil(int jumlah) => DirtyActionManager.Instance.AmbilSuap(jumlah);

    private void OnEnable() => UpdateUI();
    private void Update() => UpdateUI();

    private void UpdateUI()
    {
        GameManager gm = GameManager.Instance;
        ActionManager aksi = ActionManager.Instance;
        ResourceManager r = ResourceManager.Instance;
        WorldDirectorAI dunia = WorldDirectorAI.Instance;
        if (gm == null || aksi == null || r == null) return;

        int iklan = GameManager.Harga(gm.adsCost), suap = aksi.GetBribeCost();
        int ada = FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude).Length;

        textAdsInfo.text = $"Iklan dibeli: {gm.totalAds}\nMahasiswa datang per hari: {gm.studentSpawnAmount}";
        textInvInfo.text = $"Di kampus: {ada}   Sudah disuap: {aksi.jumlahSuapInv}";
        if (dunia != null)
            textInvInfo.text += $"\nDatang berikutnya: {1 + dunia.investigatorSpawnBonus}\nKecurigaan: {dunia.kecurigaan:F0}/{dunia.ambangKecurigaan:F0}";

        Atur(btnAds, $"Beli Iklan ({iklan})", Sandbox.Gratis || r.Money >= iklan);
        Atur(btnSuap, $"Suap ({suap})", ada > 0 && (Sandbox.Gratis || r.Money >= suap));
        Atur(btnUsir, "Usir", ada > 0);

        DirtyActionManager kotor = DirtyActionManager.Instance;
        int maks = Aturan.MaksSuap(r.Money), hutang = r.HutangSuap;
        bool siap = kotor.SuapSiap;
        textSuapan.text = hutang > 0
            ? $"<color=#FFB040><b>UANG SUAPAN AKTIF</b></color>\nSisa utang: {hutang}\n20% pendapatan diambil sampai lunas"
            : !siap ? $"Bisa diambil lagi pada Hari {kotor.HariSuapBerikutnya}"
            : $"Aura -{kotor.auraSuap:F0}, Kecurigaan +{kotor.kecurigaanSuap:F0}\nKembali +20%, sekali tiap {DirtyActionManager.JedaSuap} hari";
        Atur(btnSuapSetengah, $"Ambil {maks / 2}", siap);
        if (hutang > 0) Atur(btnSuapMaks, $"Bayar {hutang}", Sandbox.Gratis || r.Money >= hutang);
        else Atur(btnSuapMaks, $"Ambil {maks}", siap);
        btnSuapSetengah.gameObject.SetActive(r.Money > 0 && hutang <= 0); // Saat tidak punya uang hanya ada satu pilihan
    }

    private static void Atur(Button tombol, string label, bool bisa)
    {
        tombol.interactable = bisa;
        tombol.GetComponentInChildren<TMP_Text>(true).text = label;
    }
}
