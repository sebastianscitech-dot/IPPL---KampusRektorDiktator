using UnityEngine;
using TMPro;

public class HUDManager : MonoBehaviour
{
    [Header("Top Bar")]
    public TextMeshProUGUI textEvent;
    public TextMeshProUGUI textHariWaktu;

    [Header("Resources")]
    public TextMeshProUGUI textUang;
    public TextMeshProUGUI textManusia;
    public TextMeshProUGUI textAura;
    public GameObject resourcesPanel;
    public GameObject pauseMenuPanel;

    [Header("Control Panel")]
    public TextMeshProUGUI textBuildStatus;
    public Color normalColor = Color.white;
    public Color activeBuildColor = Color.red;

    [Header("Pause Button")]
    public TextMeshProUGUI textPauseButton;

    [Header("Player Info")]
    public TextMeshProUGUI textNamaRektor;

    public TextMeshProUGUI textEksposur;
    public TextMeshProUGUI textDebtWarning;

    private void Start()
    {
        PasangTooltip();

        // Daftarkan event listener
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.OnResourceChanged += UpdateResourceUI;
            UpdateResourceUI();
        }
        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.OnAuraChanged += UpdateAuraUI;
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += UpdateTimeUI;
            GameManager.Instance.OnPauseToggled += UpdatePauseUI; // Listener Pause
            UpdateTimeUI(GameManager.Instance.CurrentPhase);
        }
        if (BuildManager.Instance != null)
        {
            BuildManager.Instance.OnBuildModeToggled += UpdateBuildModeUI; // Listener Build
        }
        if (textNamaRektor != null)
        {
            textNamaRektor.text = $"Rektor: {PlayerPrefs.GetString("RektorName", "Rektor Abadi")}";
        }

        if (ExposureManager.Instance != null)
        {
            ExposureManager.Instance.OnExposureChanged += UpdateExposureUI;
            UpdateExposureUI(ExposureManager.Instance.Exposure); // Set awal
        }

    }

    private void OnDisable()
    {
        // Bersihkan listener
        if (ResourceManager.Instance != null)
            ResourceManager.Instance.OnResourceChanged -= UpdateResourceUI;
        if (AuraManager.Instance != null)
            AuraManager.Instance.OnAuraChanged -= UpdateAuraUI;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= UpdateTimeUI;
            GameManager.Instance.OnPauseToggled -= UpdatePauseUI;
        }
        if (BuildManager.Instance != null)
            BuildManager.Instance.OnBuildModeToggled -= UpdateBuildModeUI;
    }

    private void UpdateExposureUI(float value)
    {
        if (textEksposur != null)
            textEksposur.text = $"Eksposur : {value:F1}%"; // Format 1 desimal
    }

    // --- Fungsi Update UI ---

    public void UpdateResourceUI()
    {
        if (ResourceManager.Instance == null) return;

        int money = ResourceManager.Instance.Money;
        int hutang = ResourceManager.Instance.HutangSuap;
        textUang.text = $"Uang : {money}" + (hutang > 0 ? $"  <size=65%><color=#FFB040>Utang suapan {hutang}</color></size>" : "");

        // TAMBAHKAN INI: Kalau minus, teks jadi merah
        textUang.color = (money < 0) ? Color.red : Color.white;

        TulisManusia();

        if (textDebtWarning != null && GameManager.Instance != null)
        {
            if (GameManager.Instance.daysInDebt > 0)
            {
                textDebtWarning.gameObject.SetActive(true);
                int sisaHari = 3 - GameManager.Instance.daysInDebt;
                textDebtWarning.text = $"<color=red>PERINGATAN BANGKRUT: {sisaHari} HARI LAGI!</color>";
            }
            else
            {
                textDebtWarning.gameObject.SetActive(false);
            }
        }
    }

    public GameObject tooltipManusia;
    public TextMeshProUGUI textRincianManusia;

    public UnityEngine.UI.Button btnKuburBukti;

    private AngkaBerubah ubahUang, ubahManusia, ubahAura, ubahEksposur;
    private TextMeshProUGUI textTipAura, textTipKubur;
    private int uangLalu, manusiaLalu, auraLalu;
    private float eksposurLalu;
    private int tunggu = 2; // Lewati beberapa frame setelah mulai atau memuat

    // Dipanggil setelah load supaya selisihnya tidak ikut ditampilkan
    public void Setel() => tunggu = 2;

    private void Update()
    {
        TulisManusia();

        ResourceManager r = ResourceManager.Instance;
        GameManager gm = GameManager.Instance;
        AuraManager a = AuraManager.Instance;
        ExposureManager e = ExposureManager.Instance;
        if (r == null || gm == null || a == null || e == null) return;

        textEksposur.gameObject.SetActive(e.Terungkap);
        if (btnKuburBukti != null) btnKuburBukti.gameObject.SetActive(e.Terungkap);

        int uang = r.Money, manusia = JumlahManusia(), aura = Mathf.RoundToInt(a.Aura);
        float eksposur = e.Exposure;
        if (tunggu > 0) tunggu--;
        else
        {
            if (uang != uangLalu) ubahUang.Tampil($"{uang - uangLalu:+0;-0}");
            if (manusia != manusiaLalu) ubahManusia.Tampil($"{manusia - manusiaLalu:+0;-0}");
            if (aura != auraLalu) ubahAura.Tampil($"{aura - auraLalu:+0;-0}");
            if (eksposur < eksposurLalu - 0.05f) ubahEksposur.Tampil($"-{eksposurLalu - eksposur:0.0}%");
        }
        uangLalu = uang; manusiaLalu = manusia; auraLalu = aura; eksposurLalu = eksposur;

        textTipAura.text = $"Aura sekarang: {a.Aura:F0} ({a.Category})\nGelap (negatif): di bawah -10\nNetral: -10 sampai 10\nTerang (positif): di atas 10";
        DirtyActionManager d = DirtyActionManager.Instance;
        textTipKubur.text = $"Eksposur turun {d.exposureReduction:F0}%\nKonsekuensi: uang -{d.BiayaKubur} dan {d.humanCost} mahasiswa ikut dikubur (yang berbintang aman)";
    }

    private int Homeless => FindObjectsByType<HomelessAI>(FindObjectsInactive.Exclude).Length;
    private int JumlahManusia() =>
        ResourceManager.Instance.HumanCount + GameManager.Instance.lecturerCount + GameManager.Instance.staffCount + Homeless;

    // Total semua manusia di kampus; rinciannya muncul saat disorot mouse
    private void TulisManusia()
    {
        ResourceManager r = ResourceManager.Instance;
        GameManager gm = GameManager.Instance;
        if (r == null || gm == null) return;

        textManusia.text = $"Manusia : {JumlahManusia()}";
        if (textRincianManusia != null)
            textRincianManusia.text = $"Mahasiswa : {r.HumanCount}/{Building.TotalKapasitas(BuildingType.Kelas)}\nDosen : {gm.lecturerCount}\nStaf : {gm.staffCount}\n" +
                $"Dosen + Staf : {gm.lecturerCount + gm.staffCount}/{Building.KapasitasHunian}\nHomeless Guy : {Homeless}/{(AksiTambahan.Instance != null ? AksiTambahan.Instance.maksHomeless : 0)}";
    }

    private void PasangTooltip()
    {
        ubahUang = AngkaBerubah.Pasang(textUang);
        ubahManusia = AngkaBerubah.Pasang(textManusia);
        ubahAura = AngkaBerubah.Pasang(textAura);
        ubahEksposur = AngkaBerubah.Pasang(textEksposur);
        if (tooltipManusia == null) return;

        tooltipManusia.SetActive(false);
        textAura.rectTransform.sizeDelta = new Vector2(380f, 50f);
        textAura.raycastTarget = true;
        Sorot(textManusia.gameObject, tooltipManusia);
        textTipAura = Sorot(textAura.gameObject, Salinan(new Vector2(420f, 20f), new Vector2(470f, 160f)));
        textTipKubur = Sorot(btnKuburBukti.gameObject, Salinan(new Vector2(540f, 56f), new Vector2(520f, 140f)));
    }

    private GameObject Salinan(Vector2 posisi, Vector2 ukuran)
    {
        GameObject tip = Instantiate(tooltipManusia, tooltipManusia.transform.parent);
        RectTransform r = (RectTransform)tip.transform;
        r.anchoredPosition = posisi;
        r.sizeDelta = ukuran;
        return tip;
    }

    // Tooltip muncul selama mouse berada di atas sumbernya
    private static TextMeshProUGUI Sorot(GameObject sumber, GameObject tip)
    {
        tip.SetActive(false);
        PenunjukArahkan arah = sumber.AddComponent<PenunjukArahkan>();
        arah.saatMasuk = () => { tip.transform.SetAsLastSibling(); tip.SetActive(true); };
        arah.saatKeluar = () => tip.SetActive(false);
        TextMeshProUGUI teks = tip.GetComponentInChildren<TextMeshProUGUI>(true);
        teks.fontSize = 24f;
        return teks;
    }

    public void UpdateAuraUI(float auraValue, AuraManager.AuraCategory category)
    {
        textAura.text = $"Aura : {category} | {auraValue:F0}";
    }

    public void UpdateTimeUI(GameManager.GamePhase phase)
    {
        textHariWaktu.text = $"Hari {GameManager.Instance.CurrentDay} - {(phase == GameManager.GamePhase.Starting ? "Persiapan" : phase.ToString())}";
    }

    public void UpdateBuildModeUI(bool isActive)
    {
        if (textBuildStatus != null)
        {
            textBuildStatus.color = isActive ? activeBuildColor : normalColor;
        }
    }

    private void UpdatePauseUI(bool isPaused)
    {
        if (textPauseButton != null)
            textPauseButton.text = isPaused ? ">" : "II";

        // TAMBAHAN: Munculkan/Sembunyikan panel menu
        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(isPaused);
    }

    // Fungsi untuk tombol "X" di Resources (opsional)
    public void ToggleResourcesPanel()
    {
        if (resourcesPanel != null)
            resourcesPanel.SetActive(!resourcesPanel.activeSelf);
    }
}