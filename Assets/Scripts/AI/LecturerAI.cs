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

    public int gaji = 30;
    public float nyawa = 100f;
    public float kegilaan;
    public SifatDosen sifat;

    public void UbahKegilaan(float jumlah) => kegilaan = Mathf.Clamp(kegilaan + jumlah, 0f, 100f);

    public void UbahNyawa(float jumlah)
    {
        if (jumlah < 0f && sifat == SifatDosen.Abadi) return;
        nyawa = Mathf.Clamp(nyawa + jumlah, 0f, 100f);
        if (nyawa <= 0f && AksiTambahan.Instance != null) AksiTambahan.Instance.DosenMeninggal(this);
    }

    public void PulihHarian()
    {
        float gila = -3f;
        if (AuraManager.Instance != null && AuraManager.Instance.Category == AuraManager.AuraCategory.Gelap) gila += 5f;
        if (sifat == SifatDosen.Nyentrik) gila += 6f;
        UbahKegilaan(gila);
        UbahNyawa(5f);
    }

    protected override void Awake()
    {
        base.Awake();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) originalColor = sr.color; // Simpan warna asli (Kuning)
    }

    private bool BisaMalam => canWorkNight ||
        (GameManager.Instance != null && hariMenginap == GameManager.Instance.CurrentDay);

    // Dosen Night Owl tetap mengajar saat Malam
    protected override bool Pulang(GameManager.GamePhase fase) =>
        base.Pulang(fase) && !(fase == GameManager.GamePhase.Malam && canWorkNight);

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
            float aura = Aturan.AuraMengajar(auraPerDay, kegilaan, sifat);
            AuraManager.Instance.AddAura(aura);
            Debug.Log($"<color=cyan>{lecturerName} mengajar {(isNightShift ? "Malam" : "Siang")}!</color> Aura {aura:F1}");
        }
        if (isNightShift)
        {
            UbahKegilaan(5f);
            UbahNyawa(-5f); // Kurang tidur
        }
    }

    // Fungsi untuk mengurangi kepatuhan
    public void ReduceCompliance(float amount)
    {
        compliance = Mathf.Max(compliance - amount, Aturan.BatasKepatuhan(sifat));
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
        compliance = Mathf.Max(Aturan.BatasKepatuhan(sifat), compliance - turun);
        RestoreStrike(false);
        UbahKegilaan(20f);
        UbahNyawa(-25f);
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