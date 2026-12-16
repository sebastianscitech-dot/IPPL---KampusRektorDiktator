using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ManagePanelUI : MonoBehaviour
{
    [Header("Sub-Panels")]
    public GameObject panelHireDosen;
    public GameObject panelManageDosen;
    public GameObject panelHireStaff;   // TAMBAHAN
    public GameObject panelManageStaff; // TAMBAHAN

    [Header("Hire Lecturer")]
    public Transform contentPelamarDosen;
    public GameObject cardPelamarDosenPrefab;
    public Button btnHireDosen;

    [Header("Manage Lecturer")]
    public Transform contentDosenAktif;
    public GameObject cardDosenAktifPrefab;
    public Button btnFireDosen;
    public Button btnAppeaseDosen;
    public Button btnKurungDosen;
    public int appeaseCost = 100; // Samakan dengan teks tombol Bujuk

    [Header("Hire Staff")] // TAMBAHAN
    public Transform contentPelamarStaff;
    public GameObject cardPelamarStaffPrefab;
    public Button btnHireStaff;

    [Header("Manage Staff")] // TAMBAHAN
    public Transform contentStaffAktif;
    public GameObject cardStaffAktifPrefab;
    public Button btnFireStaff;

    // Variabel seleksi Dosen (bawaan lama)
    private LecturerData selectedCandidate;
    private LecturerAI selectedActiveLecturer;
    private CardSelection selectedCandidateCard;
    private CardSelection selectedActiveCard;

    // Variabel seleksi Staff (TAMBAHAN)
    private StaffData selectedStaffCandidate;
    private StaffAI selectedActiveStaff;
    private CardSelection selectedStaffCandidateCard;
    private CardSelection selectedActiveStaffCard;

    private void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        ShowHireDosenPanel(); // Default
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(GameManager.GamePhase newPhase)
    {
        Invoke("RefreshUI", 0.05f);
    }

    // --- FUNGSI BUKA PANEL ---
    public void ShowHireDosenPanel() { SetAllPanelsFalse(); panelHireDosen.SetActive(true); ClearSelection(); RefreshUI(); }
    public void ShowManageDosenPanel() { SetAllPanelsFalse(); panelManageDosen.SetActive(true); ClearSelection(); RefreshUI(); }
    public void ShowHireStaffPanel() { SetAllPanelsFalse(); panelHireStaff.SetActive(true); ClearSelection(); RefreshUI(); }
    public void ShowManageStaffPanel() { SetAllPanelsFalse(); panelManageStaff.SetActive(true); ClearSelection(); RefreshUI(); }

    private void SetAllPanelsFalse()
    {
        panelHireDosen.SetActive(false);
        panelManageDosen.SetActive(false);
        panelHireStaff.SetActive(false);
        panelManageStaff.SetActive(false);
    }

    private void ClearSelection()
    {
        selectedCandidate = null; selectedActiveLecturer = null;
        selectedCandidateCard = null; selectedActiveCard = null;
        selectedStaffCandidate = null; selectedActiveStaff = null;
        selectedStaffCandidateCard = null; selectedActiveStaffCard = null;
        UpdateButtons();
    }

    // --- REFRESH UI (SPAWN KARTU) ---
    public void RefreshUI()
    {
        if (RecruitmentManager.Instance == null) return;

        // 1. Dosen Pelamar
        foreach (Transform child in contentPelamarDosen) Destroy(child.gameObject);
        foreach (var data in RecruitmentManager.Instance.availableLecturers)
        {
            GameObject card = Instantiate(cardPelamarDosenPrefab, contentPelamarDosen);
            card.transform.localScale = Vector3.one;
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            if (texts.Length >= 3) { texts[0].text = data.lecturerName; texts[1].text = $"Gaji: {data.salary}/hr | {data.sifat}"; texts[2].text = $"Aura: {data.auraPerDay:F1} {(data.canWorkNight ? "[Malam]" : "")}"; }

            CardSelection sel = card.GetComponent<CardSelection>();
            sel.type = CardSelection.CardType.Lecturer; sel.lecturerData = data; sel.managePanel = this;
        }

        // 2. Dosen Aktif
        foreach (Transform child in contentDosenAktif) Destroy(child.gameObject);
        LecturerAI[] activeLecturers = FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude);
        foreach (var dosen in activeLecturers)
        {
            GameObject card = Instantiate(cardDosenAktifPrefab, contentDosenAktif);
            card.transform.localScale = Vector3.one;
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            if (texts.Length >= 2) { texts[0].text = dosen.lecturerName; texts[1].text = $"Status: {(dosen.isStriking ? "<color=red>Mogok</color>" : "<color=green>Aktif</color>")}\nAura: {dosen.auraPerDay:F1}"; }

            CardSelection sel = card.GetComponent<CardSelection>();
            sel.type = CardSelection.CardType.Lecturer; sel.activeLecturer = dosen; sel.managePanel = this;
        }

        // 3. Staff Pelamar (TAMBAHAN)
        foreach (Transform child in contentPelamarStaff) Destroy(child.gameObject);
        foreach (var data in RecruitmentManager.Instance.availableStaff)
        {
            GameObject card = Instantiate(cardPelamarStaffPrefab, contentPelamarStaff);
            card.transform.localScale = Vector3.one;
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            if (texts.Length >= 3) { texts[0].text = data.staffName; texts[1].text = $"Tipe: {data.staffType}"; texts[2].text = $"Gaji: {data.salary}/hr"; }

            CardSelection sel = card.GetComponent<CardSelection>();
            sel.type = CardSelection.CardType.Staff; sel.staffData = data; sel.managePanel = this;
        }

        // 4. Staff Aktif (TAMBAHAN)
        foreach (Transform child in contentStaffAktif) Destroy(child.gameObject);
        StaffAI[] activeStaffs = FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude);
        foreach (var staf in activeStaffs)
        {
            GameObject card = Instantiate(cardStaffAktifPrefab, contentStaffAktif);
            card.transform.localScale = Vector3.one;
            TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>();
            if (texts.Length >= 2) { texts[0].text = staf.staffName; texts[1].text = $"Tipe: {staf.staffType}"; }

            CardSelection sel = card.GetComponent<CardSelection>();
            sel.type = CardSelection.CardType.Staff; sel.activeStaff = staf; sel.managePanel = this;
        }

        UpdateButtons();
    }

    // --- LOGIKA SELEKSI ---
    public void SelectCandidate(LecturerData data, CardSelection card) { if (selectedCandidateCard != null) selectedCandidateCard.SetSelected(false); selectedCandidate = data; selectedCandidateCard = card; card.SetSelected(true); UpdateButtons(); }
    public void SelectActiveLecturer(LecturerAI ai, CardSelection card) { if (selectedActiveCard != null) selectedActiveCard.SetSelected(false); selectedActiveLecturer = ai; selectedActiveCard = card; card.SetSelected(true); UpdateButtons(); }

    public void SelectStaffCandidate(StaffData data, CardSelection card) { if (selectedStaffCandidateCard != null) selectedStaffCandidateCard.SetSelected(false); selectedStaffCandidate = data; selectedStaffCandidateCard = card; card.SetSelected(true); UpdateButtons(); }
    public void SelectActiveStaff(StaffAI ai, CardSelection card) { if (selectedActiveStaffCard != null) selectedActiveStaffCard.SetSelected(false); selectedActiveStaff = ai; selectedActiveStaffCard = card; card.SetSelected(true); UpdateButtons(); }

    // --- UPDATE TOMBOL ---
    private void UpdateButtons()
    {
        bool adaTempat = RecruitmentManager.Instance != null && RecruitmentManager.Instance.AdaTempatTinggal;
        LabelHire(btnHireDosen, ref labelHireDosen, adaTempat);
        LabelHire(btnHireStaff, ref labelHireStaff, adaTempat);
        if (btnHireDosen != null) btnHireDosen.interactable = (selectedCandidate != null && adaTempat);
        if (btnFireDosen != null) btnFireDosen.interactable = (selectedActiveLecturer != null);
        if (btnAppeaseDosen != null) btnAppeaseDosen.interactable = (selectedActiveLecturer != null && selectedActiveLecturer.isStriking);

        if (btnKurungDosen != null) btnKurungDosen.interactable = (DirtyActionManager.Instance != null && DirtyActionManager.Instance.BisaKurung(selectedActiveLecturer));

        if (btnHireStaff != null) btnHireStaff.interactable = (selectedStaffCandidate != null && adaTempat);
        if (btnFireStaff != null) btnFireStaff.interactable = (selectedActiveStaff != null);
    }

    // --- EKSEKUSI TOMBOL ---
    private string labelHireDosen, labelHireStaff;

    private void LabelHire(Button tombol, ref string asli, bool adaTempat)
    {
        if (tombol == null) return;
        var teks = tombol.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (teks == null) return;
        if (asli == null) asli = teks.text;
        teks.text = adaTempat ? asli : "Rumah penuh";
    }

    public void ExecuteHire() { if (selectedCandidate != null && RecruitmentManager.Instance.TryHireLecturer(selectedCandidate)) { ClearSelection(); Invoke("RefreshUI", 0.05f); } }
    public void ExecuteFire() { if (selectedActiveLecturer != null) { Destroy(selectedActiveLecturer.gameObject); GameManager.Instance.lecturerCount--; ClearSelection(); Invoke("RefreshUI", 0.05f); } }
    public void ExecuteAppease()
    {
        if (selectedActiveLecturer == null) return;

        if (ResourceManager.Instance.SpendMoney(appeaseCost))
        {
            selectedActiveLecturer.Appease(50f); // Naikkan kepatuhan 50 poin
            ClearSelection();
            Invoke("RefreshUI", 0.05f);
        }
        else
        {
            Debug.LogWarning("Uang tidak cukup untuk membujuk dosen!");
        }
    }

    public void ExecuteKurung()
    {
        if (DirtyActionManager.Instance != null && DirtyActionManager.Instance.KurungDosen(selectedActiveLecturer))
        {
            ClearSelection();
            Invoke("RefreshUI", 0.05f);
        }
    }

    public void ExecuteHireStaff() { if (selectedStaffCandidate != null && RecruitmentManager.Instance.TryHireStaff(selectedStaffCandidate)) { ClearSelection(); Invoke("RefreshUI", 0.05f); } }
    public void ExecuteFireStaff() { if (selectedActiveStaff != null) { Destroy(selectedActiveStaff.gameObject); GameManager.Instance.staffCount--; ClearSelection(); Invoke("RefreshUI", 0.05f); } }
}