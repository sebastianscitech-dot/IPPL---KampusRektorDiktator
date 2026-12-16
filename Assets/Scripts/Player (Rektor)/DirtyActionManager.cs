using UnityEngine;

public class DirtyActionManager : MonoBehaviour
{
    public static DirtyActionManager Instance { get; private set; }

    [Header("Biaya Kubur Bukti")]
    public int moneyCost = 100;
    public int humanCost = 2;

    [Header("Efek Kubur Bukti")]
    public float exposureReduction = 30f;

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

    // Dipanggil tombol di ActionPanel
    public void KorbankanMahasiswa()
    {
        StudentAI[] students = FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude);
        if (students.Length > 0) Korbankan(students[Random.Range(0, students.Length)]);
    }

    // Dipakai juga oleh interaksi E pada satu mahasiswa tertentu
    public void Korbankan(StudentAI mahasiswa)
    {
        if (mahasiswa == null || !BisaAksiKotor() || ResourceManager.Instance.HumanCount <= 0) return;

        Destroy(mahasiswa.gameObject);
        ResourceManager.Instance.RemoveHuman(1);
        ResourceManager.Instance.AddMoney(uangKorban);
        Konsekuensi(auraKorban, kecurigaanKorban);
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat("Seorang mahasiswa dikorbankan");
        Debug.Log($"<color=red>Seorang mahasiswa dikorbankan!</color> Uang +{uangKorban}.");
    }

    // Aura dulu, supaya Investigator menilai Aura sesudah aksi
    public void Konsekuensi(float auraTurun, float kecurigaanNaik)
    {
        if (AuraManager.Instance != null) AuraManager.Instance.AddAura(-auraTurun);
        if (WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.TambahKecurigaan(kecurigaanNaik * (Building.Ada(BuildingType.RuangBawahTanah) ? 0.5f : 1f));
    }

    public void BuryEvidence()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        if (ResourceManager.Instance == null || ExposureManager.Instance == null) return;

        if (ResourceManager.Instance.Money >= moneyCost && ResourceManager.Instance.HumanCount >= humanCost)
        {
            // 1. Potong Resource
            ResourceManager.Instance.SpendMoney(moneyCost);
            ResourceManager.Instance.RemoveHuman(humanCost);

            // 2. Turunkan Eksposur
            ExposureManager.Instance.ReduceExposure(exposureReduction);

            Debug.Log($"<color=green>BUKTI DIKUBUR!</color> Eksposur turun {exposureReduction}%. Uang -{moneyCost}, Manusia -{humanCost}.");
        }
        else
        {
            Debug.LogWarning("Gagal Kubur Bukti: Uang atau Manusia tidak cukup!");
        }
    }
}