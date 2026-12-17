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
    public InteraksiUI detail;    // Panel stats dan aksi untuk yang dipilih
    public TMP_Text textDetail;   // Keterangan pelamar yang dipilih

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
        ClearSelection(); // Daftar pelamar bisa berganti saat waktu berjalan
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
        RecruitmentManager rm = RecruitmentManager.Instance;
        if (rm == null) return;

        // 1. Dosen Pelamar
        Kosongkan(contentPelamarDosen);
        foreach (var data in rm.availableLecturers)
        {
            CardSelection sel = Kartu(cardPelamarDosenPrefab, contentPelamarDosen, data.lecturerName,
                BarisDosen(data.salary, "Pelamar", data.auraPerDay, data.kegilaan) + $"\n\nRekrut: {RecruitmentManager.BiayaRekrut(data.salary)}");
            sel.type = CardSelection.CardType.Lecturer; sel.lecturerData = data;
        }

        // 2. Dosen Aktif
        Kosongkan(contentDosenAktif);
        foreach (var dosen in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude))
        {
            string status = dosen.isStriking ? "<color=#FF6B6B>Mogok</color>" : "<color=#6BE36B>Aktif</color>";
            CardSelection sel = Kartu(cardDosenAktifPrefab, contentDosenAktif, dosen.lecturerName,
                BarisDosen(dosen.gaji, status, dosen.auraPerDay, dosen.kegilaan));
            sel.type = CardSelection.CardType.Lecturer; sel.activeLecturer = dosen;
        }
        foreach (var data in rm.PendingLecturers)
            Kartu(cardDosenAktifPrefab, contentDosenAktif, data.lecturerName,
                BarisDosen(data.salary, "<color=#FFC94D>Otw</color>", data.auraPerDay, data.kegilaan));

        // 3. Staff Pelamar
        Kosongkan(contentPelamarStaff);
        foreach (var data in rm.availableStaff)
        {
            CardSelection sel = Kartu(cardPelamarStaffPrefab, contentPelamarStaff, data.staffName,
                BarisStaf(data.staffType, data.salary) + $"\n\nRekrut: {RecruitmentManager.BiayaRekrut(data.salary)}");
            sel.type = CardSelection.CardType.Staff; sel.staffData = data;
        }

        // 4. Staff Aktif
        Kosongkan(contentStaffAktif);
        foreach (var staf in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude))
        {
            CardSelection sel = Kartu(cardStaffAktifPrefab, contentStaffAktif, staf.staffName, BarisStaf(staf.staffType, staf.salary));
            sel.type = CardSelection.CardType.Staff; sel.activeStaff = staf;
        }
        foreach (var data in rm.PendingStaff)
            Kartu(cardStaffAktifPrefab, contentStaffAktif, data.staffName,
                BarisStaf(data.staffType, data.salary) + "\nStatus: <color=#FFC94D>Otw</color>");

        UpdateButtons();
    }

    private static void Kosongkan(Transform isi)
    {
        foreach (Transform child in isi) Destroy(child.gameObject);
    }

    // Kartu Otw tidak diberi data, jadi tidak bisa dipilih
    private CardSelection Kartu(GameObject prefab, Transform induk, string nama, string isi)
    {
        GameObject card = Instantiate(prefab, induk);
        card.transform.localScale = Vector3.one;
        TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(true);
        texts[0].text = nama;
        texts[1].text = isi;
        for (int i = 2; i < texts.Length; i++) texts[i].text = "";
        CardSelection sel = card.GetComponent<CardSelection>();
        sel.managePanel = this;
        return sel;
    }

    // Urutan isi kartu: nama, gaji, status, aura, kegilaan
    private static string BarisDosen(int gaji, string status, float aura, float kegilaan) =>
        $"Gaji: {GameManager.Harga(gaji)}\nStatus: {status}\nAura: {aura:F1}\nKegilaan: {kegilaan:F0}";

    // Staf: nama, tipe, gaji
    private static string BarisStaf(StaffType tipe, int gaji) => $"Tipe: {tipe}\nGaji: {GameManager.Harga(gaji)}";

    private void TulisDetail()
    {
        if (textDetail == null) return;
        string isi = "";
        if (panelHireDosen.activeSelf)
        {
            LecturerData d = selectedCandidate;
            isi = d == null ? "Pilih kartu untuk melihat kemampuannya"
                : $"Mengajar di Kelas{(d.canWorkNight ? ", termasuk Malam (Night Owl)" : " saat Pagi dan Siang")}: Aura +{d.auraPerDay:F1}\n" +
                  $"Sifat {d.sifat}: {Aturan.Keterangan(d.sifat)}\nKepatuhan {d.compliance:F0}. Di bawah 80 bisa minta naik gaji.";
        }
        else if (panelHireStaff.activeSelf)
        {
            StaffData s = selectedStaffCandidate;
            isi = s != null ? $"Peran {s.staffType}: {Aturan.Peran(s.staffType)}"
                : $"Admin: {Aturan.Peran(StaffType.Admin)}\nSatpam: {Aturan.Peran(StaffType.Satpam)}\nPekerja: {Aturan.Peran(StaffType.Pekerja)}";
        }
        textDetail.text = isi;
    }

    // --- LOGIKA SELEKSI ---
    public void SelectCandidate(LecturerData data, CardSelection card) { if (selectedCandidateCard != null) selectedCandidateCard.SetSelected(false); selectedCandidate = data; selectedCandidateCard = card; card.SetSelected(true); UpdateButtons(); }
    public void SelectActiveLecturer(LecturerAI ai, CardSelection card) { if (selectedActiveCard != null) selectedActiveCard.SetSelected(false); selectedActiveLecturer = ai; selectedActiveCard = card; card.SetSelected(true); UpdateButtons(); if (detail != null) detail.BukaDariKelola(ai); }

    public void SelectStaffCandidate(StaffData data, CardSelection card) { if (selectedStaffCandidateCard != null) selectedStaffCandidateCard.SetSelected(false); selectedStaffCandidate = data; selectedStaffCandidateCard = card; card.SetSelected(true); UpdateButtons(); }
    public void SelectActiveStaff(StaffAI ai, CardSelection card) { if (selectedActiveStaffCard != null) selectedActiveStaffCard.SetSelected(false); selectedActiveStaff = ai; selectedActiveStaffCard = card; card.SetSelected(true); UpdateButtons(); if (detail != null) detail.BukaDariKelola(ai); }

    // --- UPDATE TOMBOL ---
    private void UpdateButtons()
    {
        bool adaTempat = RecruitmentManager.Instance != null && RecruitmentManager.Instance.AdaTempatTinggal;
        LabelHire(btnHireDosen, ref labelHireDosen, adaTempat, selectedCandidate?.salary);
        LabelHire(btnHireStaff, ref labelHireStaff, adaTempat, selectedStaffCandidate?.salary);
        TulisDetail();
        if (btnHireDosen != null) btnHireDosen.interactable = adaTempat && selectedCandidate != null && Mampu(selectedCandidate.salary);
        if (btnFireDosen != null) btnFireDosen.interactable = (selectedActiveLecturer != null);
        if (btnAppeaseDosen != null) btnAppeaseDosen.interactable = (selectedActiveLecturer != null && selectedActiveLecturer.isStriking);

        if (btnKurungDosen != null) btnKurungDosen.interactable = (DirtyActionManager.Instance != null && DirtyActionManager.Instance.BisaKurung(selectedActiveLecturer));

        if (btnHireStaff != null) btnHireStaff.interactable = adaTempat && selectedStaffCandidate != null && Mampu(selectedStaffCandidate.salary);
        if (btnFireStaff != null) btnFireStaff.interactable = (selectedActiveStaff != null);
    }

    // --- EKSEKUSI TOMBOL ---
    private string labelHireDosen, labelHireStaff;

    private static bool Mampu(int gaji) => Sandbox.Gratis || ResourceManager.Instance.Money >= RecruitmentManager.BiayaRekrut(gaji);

    private void LabelHire(Button tombol, ref string asli, bool adaTempat, int? gaji)
    {
        if (tombol == null) return;
        var teks = tombol.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (teks == null) return;
        if (asli == null) asli = teks.text;
        teks.text = !adaTempat ? "Ruang Dosen penuh" : gaji == null ? asli : $"{asli} ({RecruitmentManager.BiayaRekrut(gaji.Value)})";
    }

    public void ExecuteHire() { if (selectedCandidate != null && RecruitmentManager.Instance.TryHireLecturer(selectedCandidate)) { ClearSelection(); Invoke("RefreshUI", 0.05f); } }
    public void ExecuteFire()
    {
        var orang = selectedActiveLecturer;
        if (orang == null) return;
        Konfirmasi.Tampil($"Pecat {orang.lecturerName}?\nTidak bisa dibatalkan.", "Pecat", () =>
        {
            if (orang == null) return;
            orang.gameObject.SetActive(false);
            Destroy(orang.gameObject);
            GameManager.Instance.lecturerCount--;
            ClearSelection();
            Invoke("RefreshUI", 0.05f);
        });
    }
    public void ExecuteAppease()
    {
        if (selectedActiveLecturer == null) return;

        if (ResourceManager.Instance.SpendMoney(GameManager.Harga(appeaseCost)))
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
    public void ExecuteFireStaff()
    {
        var orang = selectedActiveStaff;
        if (orang == null) return;
        Konfirmasi.Tampil($"Pecat {orang.staffName}?\nTidak bisa dibatalkan.", "Pecat", () =>
        {
            if (orang == null) return;
            orang.gameObject.SetActive(false);
            Destroy(orang.gameObject);
            GameManager.Instance.staffCount--;
            ClearSelection();
            Invoke("RefreshUI", 0.05f);
        });
    }
}