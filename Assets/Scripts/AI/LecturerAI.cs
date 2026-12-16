using UnityEngine;

public class LecturerAI : HumanAI
{
    [Header("Stats")]
    public float compliance = 100f; // 0 - 100
    public float auraPerDay = 2f;

    [Header("State")]
    public bool isStriking = false; // Sedang mogok atau tidak
    private SpriteRenderer sr;
    private Color originalColor;

    public string lecturerName = "Dosen Anonim";
    public bool canWorkNight = false;
    public int hariTerakhirDikurung = 0;

    protected override void Awake()
    {
        base.Awake();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) originalColor = sr.color; // Simpan warna asli (Kuning)
    }

    private bool BisaMalam => canWorkNight ||
        (GameManager.Instance != null && hariMenginap == GameManager.Instance.CurrentDay);

    protected override bool Diam => isStriking; // Kalau mogok, dia diam aja

    protected override Vector2 PilihTujuan(GameManager.GamePhase fase)
    {
        bool mengajar = fase == GameManager.GamePhase.Pagi || fase == GameManager.GamePhase.Siang
            || (fase == GameManager.GamePhase.Malam && BisaMalam);

        if (mengajar) return DiGedung(BuildingType.Kelas);
        if (fase == GameManager.GamePhase.Malam) return DiGedung(BuildingType.Rumah, BuildingType.KantorRektor);
        return DiGedung(BuildingType.RuangDosen, BuildingType.KantorRektor);
    }

    // Fungsi yang dipanggil GameManager tiap hari
    public void DoDailyWork(bool isNightShift)
    {
        if (isNightShift && !BisaMalam) return; // Kalau nggak bisa malam
        if (isStriking)
        {
            Debug.LogWarning($"{lecturerName} mogok! Tidak menghasilkan Aura.");
            return;
        }

        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.AddAura(auraPerDay);
            Debug.Log($"<color=cyan>{lecturerName} mengajar {(isNightShift ? "Malam" : "Siang")}!</color> Aura +{auraPerDay}");
        }
    }

    // Fungsi untuk mengurangi kepatuhan
    public void ReduceCompliance(float amount)
    {
        compliance -= amount;
        Debug.Log($"Kepatuhan Dosen turun menjadi {compliance}");

        if (compliance <= 30f && !isStriking)
        {
            StartStrike();
        }
    }

    // Dipaksa: mogoknya berhenti, tapi kepatuhan turun (bisa mogok lagi kalau gaji nunggak)
    public void Kurung(float turun, int hari)
    {
        hariTerakhirDikurung = hari;
        compliance = Mathf.Max(0f, compliance - turun);
        RestoreStrike(false);
    }

    // Pulihkan status mogok saat load
    public void RestoreStrike(bool striking)
    {
        isStriking = striking;
        if (sr != null) sr.color = striking ? Color.red : originalColor;
    }

    public void Appease(float complianceBoost)
    {
        compliance += complianceBoost;

        if (compliance > 30f)
        {
            isStriking = false;
            if (sr != null) sr.color = originalColor; // Balik ke warna kuning
            Debug.Log($"<color=green>{lecturerName} BERHENTI MOGOK!</color> Kepatuhan naik jadi {compliance}");
        }
        else
        {
            Debug.Log($"{lecturerName} masih kesal. Kepatuhan sekarang: {compliance}");
        }
    }

    private void StartStrike()
    {
        isStriking = true;
        if (sr != null) sr.color = Color.red; // Ubah warna jadi merah tanda ngamuk
        Debug.LogError($"<color=red>DOSEN MOGOK!</color> {gameObject.name} menolak mengajar!");

        // Opsional: Kalau compliance 0, dia kabur
        if (compliance <= 0)
        {
            Debug.Log($"Dosen {gameObject.name} KABUR dari kampus!");
            Destroy(gameObject); // Hancurkan objek
            if (GameManager.Instance != null) GameManager.Instance.lecturerCount--;
        }
    }
}