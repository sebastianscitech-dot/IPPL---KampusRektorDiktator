using UnityEngine;

public class DirtyActionManager : MonoBehaviour
{
    public static DirtyActionManager Instance { get; private set; }

    [Header("Biaya Kubur Bukti")]
    public int moneyCost = 100;
    public int humanCost = 2;

    [Header("Efek Kubur Bukti")]
    public float exposureReduction = 10f;

    [Header("Uang Suapan (satu per satu, harus lunas dulu)")]
    public float auraSuap = 20f;
    public float kecurigaanSuap = 5f;

    [Header("Kurung Dosen (sekali per dosen per hari)")]
    public int uangKurungDosen = 100;
    public float kepatuhanTurun = 30f;
    public float auraKurung = 5f;
    public float kecurigaanKurung = 20f;

    [Header("Korbankan Mahasiswa")]
    public int uangKorban = 150;
    public float auraKorban = 10f;
    public float kecurigaanKorban = 25f;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    // Aksi kotor hanya bisa saat Siang atau Malam, dan tidak saat pause/event/game over
    public bool BisaAksiKotor()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver || gm.IsEventActive || gm.IsPaused) return false;
        return gm.CurrentPhase == GameManager.GamePhase.Siang || gm.CurrentPhase == GameManager.GamePhase.Malam;
    }

    // Mengorbankan mahasiswa secara langsung hanya terbuka di jalur Gelap
    public static bool AuraGelap => AuraManager.Instance != null && AuraManager.Instance.Category == AuraManager.AuraCategory.Gelap;
    public bool BisaKorban => AuraGelap && BisaAksiKotor();

    public bool BisaKurung(LecturerAI dosen)
    {
        return dosen != null && BisaAksiKotor() && dosen.hariTerakhirDikurung != GameManager.Instance.CurrentDay;
    }

    public bool KurungDosen(LecturerAI dosen)
    {
        if (!BisaKurung(dosen)) return false;

        dosen.Kurung(kepatuhanTurun, GameManager.Instance.CurrentDay);
        ResourceManager.Instance.AddMoney(uangKurungDosen);
        Konsekuensi(auraKurung, kecurigaanKurung);
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat($"{dosen.lecturerName} dikurung");
        Debug.Log($"<color=red>{dosen.lecturerName} dikurung!</color> Uang +{uangKurungDosen}, kepatuhan jadi {dosen.compliance}.");
        return true;
    }

    // Dipilih langsung lewat interaksi (mahasiswa berbintang pun bisa)
    public void Korbankan(StudentAI mahasiswa)
    {
        if (mahasiswa == null || !BisaKorban || ResourceManager.Instance.HumanCount <= 0) return;

        mahasiswa.Hilang();
        ResourceManager.Instance.AddMoney(uangKorban);
        Konsekuensi(auraKorban, kecurigaanKorban);
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat("Seorang mahasiswa dikorbankan");
        Debug.Log($"<color=red>Seorang mahasiswa dikorbankan!</color> Uang +{uangKorban}.");
    }

    public const int JedaSuap = 3; // hari

    public int HariSuapBerikutnya => ResourceManager.Instance.HariSuap + JedaSuap;

    public bool SuapSiap => ResourceManager.Instance.HutangSuap <= 0
        && (ResourceManager.Instance.HariSuap == 0 || GameManager.Instance.CurrentDay >= HariSuapBerikutnya);

    public void BayarSuap()
    {
        ResourceManager r = ResourceManager.Instance;
        if (r.HutangSuap <= 0 || !r.SpendMoney(r.HutangSuap)) return;
        r.HutangSuap = 0;
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat("Utang suapan dilunasi");
    }

    public void AmbilSuap(int jumlah)
    {
        ResourceManager r = ResourceManager.Instance;
        if (!SuapSiap || jumlah <= 0 || jumlah > Aturan.MaksSuap(r.Money)) return;

        r.HariSuap = GameManager.Instance.CurrentDay;
        r.AddMoney(jumlah, false);
        r.HutangSuap = Aturan.KembaliSuap(jumlah);
        Konsekuensi(auraSuap, kecurigaanSuap);
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat($"Uang suapan {jumlah} diterima, harus kembali {r.HutangSuap}");
    }

    // Aura dulu, supaya Investigator menilai Aura sesudah aksi
    public void Konsekuensi(float auraTurun, float kecurigaanNaik)
    {
        if (AuraManager.Instance != null) AuraManager.Instance.AddAura(-auraTurun);
        if (WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.TambahKecurigaan(kecurigaanNaik * (Building.Ada(BuildingType.RuangBawahTanah) ? 0.5f : 1f));
    }

    public int BiayaKubur => GameManager.Harga(moneyCost);

    public bool BisaKubur => ResourceManager.Instance.Money >= BiayaKubur
        && ResourceManager.Instance.HumanCount >= humanCost && StudentAI.TanpaBintang().Length >= humanCost;

    public void BuryEvidence()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        if (!BisaKubur) return;

        Konfirmasi.Tampil($"Kubur bukti?\nUang -{BiayaKubur} dan {humanCost} mahasiswa hilang selamanya.\nEksposur -{exposureReduction}%.", "Kubur", Kubur);
    }

    private void Kubur()
    {

        if (ResourceManager.Instance == null || ExposureManager.Instance == null) return;

        // Yang dikubur hanya mahasiswa, dan sosoknya ikut hilang dari kampus
        StudentAI[] mahasiswa = StudentAI.TanpaBintang();

        if (BisaKubur)
        {
            // 1. Potong Resource
            ResourceManager.Instance.SpendMoney(BiayaKubur);
            ResourceManager.Instance.RemoveHuman(humanCost);
            for (int i = 0; i < humanCost; i++)
            {
                int j = Random.Range(i, mahasiswa.Length);
                (mahasiswa[i], mahasiswa[j]) = (mahasiswa[j], mahasiswa[i]);
                mahasiswa[i].gameObject.SetActive(false);
                Destroy(mahasiswa[i].gameObject);
            }

            // 2. Turunkan Eksposur
            ExposureManager.Instance.ReduceExposure(exposureReduction);

            Debug.Log($"<color=green>BUKTI DIKUBUR!</color> Eksposur turun {exposureReduction}%. Uang -{BiayaKubur}, Mahasiswa -{humanCost}.");
        }
        else
        {
            Debug.LogWarning("Gagal Kubur Bukti: Uang atau Manusia tidak cukup!");
        }
    }
}