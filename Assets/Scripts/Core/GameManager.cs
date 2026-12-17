using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject studentPrefab;

    [Header("Managers")]
    public WorldDirectorAI worldDirectorAI;

    public EventPopupUI eventPopupUI;
    public LaporanHarianUI laporanHarian;

    public static GameManager Instance { get; private set; }

    public enum GamePhase { Starting, Pagi, Siang, Malam }
    public GamePhase CurrentPhase { get; private set; }

    public GameObject gameOverPanel;
    public bool IsPaused { get; private set; } = false;
    public event Action<bool> OnPauseToggled;

    public bool IsEventActive { get; private set; } = false;
    private bool isLoading = false; // Penanda kalau lagi loading

    public int daysInDebt { get; private set; } = 0;
    public int CurrentDay { get; private set; } = 1;
    public bool IsGameOver { get; private set; } = false;

    public TMPro.TextMeshProUGUI textGameOverReason; //

    [Header("Staff Prefabs")]
    public GameObject lecturerPrefab;
    public GameObject staffPrefab;

    [Header("Penghuni")]

    public int lecturerCount = 0;
    public int staffCount = 0;

    [Header("Ads System (Iklan)")]
    public int studentSpawnAmount = 3;
    public int adsCost = 50;
    public int totalAds = 0;

    public event Action<GamePhase> OnPhaseChanged;

    [Header("Waktu (detik). Persiapan tidak dibatasi")]
    public float durasiPagi = 20f;
    public float durasiSiang = 60f;
    public float durasiMalam = 20f;
    public GameObject[] panelPenahanWaktu; // Waktu berhenti selama salah satunya terbuka

    public float WaktuFase { get; private set; }

    public static int Harga(int dasar) => Aturan.Harga(dasar, Instance != null ? Instance.CurrentDay : 1);

    public float Durasi(GamePhase fase) =>
        fase == GamePhase.Pagi ? durasiPagi : fase == GamePhase.Siang ? durasiSiang : fase == GamePhase.Malam ? durasiMalam : 0f;

    // Posisi jarum dalam satu hari: 0 = awal Pagi, 1 = akhir Malam
    public float KemajuanHari
    {
        get
        {
            float lewat = CurrentPhase == GamePhase.Siang ? durasiPagi
                : CurrentPhase == GamePhase.Malam ? durasiPagi + durasiSiang : 0f;
            if (CurrentPhase != GamePhase.Starting) lewat += Mathf.Min(WaktuFase, Durasi(CurrentPhase));
            return lewat / (durasiPagi + durasiSiang + durasiMalam);
        }
    }

    public bool WaktuBerjalan
    {
        get
        {
            if (CurrentPhase == GamePhase.Starting || IsGameOver || IsEventActive || IsPaused) return false;
            if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode) return false;
            if (KunciTab.KelolaTerbuka || KunciTab.AksiTerbuka) return true; // Waktu tetap jalan
            if (panelPenahanWaktu != null)
                foreach (var p in panelPenahanWaktu)
                    if (p != null && p.activeInHierarchy) return false;
            return true;
        }
    }

    public void MajukanWaktu(float detik)
    {
        if (!WaktuBerjalan) return;
        WaktuFase += detik;
        if (WaktuFase < Durasi(CurrentPhase)) return;
        if (AdaTertunda) WaktuFase = Durasi(CurrentPhase); // Jangan lompati event atau laporan yang belum dilihat
        else NextPhase();
    }

    public void PulihkanWaktu(float detik) => WaktuFase = detik;

    // Event dan laporan menunggu sampai panel Kelola ditutup
    private GameEvent eventTertunda;
    private GameEvent eventSusulan; // Kejadian langka: dua event dalam satu hari
    [Range(0f, 1f)] public float peluangDuaEvent = 0.08f;
    private bool laporanTertunda;
    public bool AdaTertunda => eventTertunda != null || laporanTertunda;

    private void TampilkanTertunda()
    {
        if (!AdaTertunda || IsEventActive || IsPaused || KunciTab.KelolaTerbuka) return;

        IsEventActive = true;
        if (eventTertunda != null)
        {
            if (eventPopupUI != null) eventPopupUI.ShowEvent(eventTertunda);
            eventTertunda = eventSusulan;
            eventSusulan = null;
        }
        else
        {
            laporanTertunda = false;
            laporanHarian.Tampilkan();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {
        SetPhase(GamePhase.Starting);
    }

    private void Update()
    {
        if (IsGameOver) return;

        TampilkanTertunda();
        MajukanWaktu(Time.deltaTime);

        // if (ResourceManager.Instance.Money <= 0)
        //    TriggerGameOver("BANGKRUT: Utang menumpuk tak terbayar!");

        // TAMBAHAN: Cek Eksposur
        if (ExposureManager.Instance != null && Aturan.Dipenjara(ExposureManager.Instance.Exposure))
        {
            TriggerGameOver("DIPENJARA: Eksposur mencapai 100%!");
        }
    }

    public void TogglePause()
    {
        if (IsGameOver) return;

        IsPaused = !IsPaused;
        // 0 = berhenti total, 1 = jalan normal
        Time.timeScale = IsPaused ? 0f : 1f;
        OnPauseToggled?.Invoke(IsPaused);
    }

    public void SetPhase(GamePhase newPhase)
    {
        CurrentPhase = newPhase;
        WaktuFase = 0f;
        OnPhaseChanged?.Invoke(newPhase);

        if (isLoading) return; // Saat load cukup pulihkan fase, tanpa efeknya

        MintaNaikGaji(); // Sebelum yang baru direkrut tiba

        if (RecruitmentManager.Instance != null)
            RecruitmentManager.Instance.ProcessPendingHires();

        if (newPhase == GamePhase.Starting && laporanHarian != null) laporanHarian.MulaiHari();
        if (newPhase == GamePhase.Starting && EventBerlangsung.Instance != null) EventBerlangsung.Instance.Bersihkan();

        if (newPhase == GamePhase.Pagi)
        {
            Building.SelesaikanKonstruksi();
            StudentAI.CekSakit();
            SpawnStudents();
            Building.EfekHarian();
            if (EventBerlangsung.Instance != null) EventBerlangsung.Instance.Pagi();
            if (AksiTambahan.Instance != null) AksiTambahan.Instance.Pagi();
            // SpawnStaff();
            // TriggerLecturerWork();
            GenerateNewCandidates();
        }

        if (newPhase == GamePhase.Siang)
        {
            TriggerRandomEvent();
            ProcessEconomics();
            TriggerLecturerWork(false); // Dosen ngajar Siang
        }

        if (newPhase == GamePhase.Malam)
        {
            PaySalaries();
            TriggerLecturerWork(true); // Dosen Night Owl ngajar Malam

            if (laporanHarian != null && !IsGameOver)
            {
                laporanTertunda = true;
                TampilkanTertunda(); // Selama laporan dibaca permainan ditahan
            }
        }
    }
    private void GenerateNewCandidates()
    {
        if (RecruitmentManager.Instance != null)
            RecruitmentManager.Instance.GenerateCandidates();
    }
    private void SpawnStudents()
    {
        if (studentPrefab == null) return;

        // Mahasiswa hanya datang selama masih ada bangku di Kelas
        int bangku = Building.TotalKapasitas(BuildingType.Kelas);
        if (ResourceManager.Instance != null) bangku -= ResourceManager.Instance.HumanCount;

        for (int i = 0; i < Mathf.Min(studentSpawnAmount, bangku); i++)
        {
            Vector2 spawnPos = new Vector2(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(-5f, 5f));
            Instantiate(studentPrefab, spawnPos, Quaternion.identity).GetComponent<HumanAI>().DatangDariSelatan();
            if (ResourceManager.Instance != null) ResourceManager.Instance.AddHuman(1);
        }
    }

    private void SpawnStaff()
    {
        // Buat nyoba, tiap pagi spawn 1 dosen dan 1 pengurus kalau belum ada
        if (lecturerCount < 2 && lecturerPrefab != null)
        {
            Instantiate(lecturerPrefab, new Vector2(-3, 2), Quaternion.identity);
            lecturerCount++;
        }

        if (staffCount < 2 && staffPrefab != null)
        {
            Instantiate(staffPrefab, new Vector2(3, 2), Quaternion.identity);
            staffCount++;
        }
    }

    private void TriggerLecturerWork(bool isNight)
    {
        LecturerAI[] lecturers = FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude);
        foreach (var dosen in lecturers)
        {
            dosen.DoDailyWork(isNight);
        }
    }

    private void MintaNaikGaji()
    {
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude))
        {
            if (UnityEngine.Random.value >= Aturan.PeluangNaikGaji(d.compliance)) continue;
            d.gaji += Aturan.NaikGaji;
            string pesan = $"{d.lecturerName} minta gaji naik jadi {Harga(d.gaji)}";
            if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat(pesan);
            Notifikasi.Kirim(pesan);
        }
    }

    private void PaySalaries()
    {
        int totalSalary = 0;
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) totalSalary += d.gaji;
        foreach (var s in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude)) totalSalary += s.salary;
        totalSalary = Harga(totalSalary);

        // Jadwal gaji: kalau tidak dibayar harian, gaji ditumpuk dan orang-orang mulai gelisah
        AksiTambahan jadwal = AksiTambahan.Instance;
        if (jadwal != null)
        {
            jadwal.gajiTertunda += totalSalary;
            if (!Aturan.HariGajian(CurrentDay, jadwal.intervalGaji))
            {
                foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) d.ReduceCompliance(3f);
                foreach (var s in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude)) s.UbahLoyalitas(-3f);
                return;
            }
            totalSalary = jadwal.gajiTertunda;
            jadwal.gajiTertunda = 0;
        }
        if (totalSalary <= 0) return;

        // Gaji dipotong sekali. Uang boleh minus (utang), lihat ProcessDailyDebt.
        ResourceManager.Instance.BayarGaji(totalSalary);
        Debug.Log($"<color=yellow>Gaji Dipotong: -{totalSalary}</color>");

        if (ResourceManager.Instance.Money < 0)
        {
            Debug.LogWarning("GAJI TIDAK TERCUKUPI! Dosen dan Staf murka!");

            LecturerAI[] lecturers = FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude);
            foreach (var dosen in lecturers)
            {
                dosen.ReduceCompliance(40f); // Turun 40 poin tiap nunggak gaji
            }
            foreach (var staf in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude)) staf.UbahLoyalitas(-25f);
        }
    }

    // Tombol Next Phase: terkunci selama ada tab terbuka
    public void DebugNextPhase()
    {
        if (KunciTab.Bebas) NextPhase();
    }

    public void PicuEvent(GameEvent evt = null)
    {
        if (IsEventActive || IsGameOver || AdaTertunda) return;
        if (evt == null) { TriggerRandomEvent(); return; }
        eventTertunda = evt;
        TampilkanTertunda();
    }

    // Sandbox: ganti hari tanpa menjalankan efek fase
    public void SetHari(int hari)
    {
        CurrentDay = Mathf.Max(1, hari);
        OnPhaseChanged?.Invoke(CurrentPhase);
    }

    // Sandbox: loncat ke fase mana pun, efek fasenya tetap berjalan
    public void LompatKe(GamePhase fase)
    {
        if (IsGameOver) return;
        if (eventPopupUI != null) eventPopupUI.Tutup();
        if (laporanHarian != null) laporanHarian.Sembunyikan();
        IsEventActive = false;
        eventTertunda = null;
        eventSusulan = null;
        laporanTertunda = false;
        SetPhase(fase);
    }

    public void EndEvent()
    {
        IsEventActive = false;
    }

    private void TriggerRandomEvent()
    {
        if (worldDirectorAI != null)
        {
            worldDirectorAI.TrySpawnNaturalInvestigator();

            GameEvent pickedEvent = worldDirectorAI.PickRandomEvent();
            if (pickedEvent != null)
            {
                eventTertunda = pickedEvent;
                if (UnityEngine.Random.value < peluangDuaEvent)
                {
                    eventSusulan = worldDirectorAI.PickRandomEvent(pickedEvent);
                    if (eventSusulan != null) Notifikasi.Kirim("Hari yang sibuk: dua kejadian sekaligus!");
                }
                TampilkanTertunda();
            }
        }
    }

    private void ProcessEconomics()
    {
        if (ResourceManager.Instance == null) return;

        int totalUKT = Aturan.UKT(ResourceManager.Instance.HumanCount - StudentAI.JumlahDiskors, StaffAI.BonusUKT);
        if (EventBerlangsung.Instance != null) totalUKT = Mathf.RoundToInt(totalUKT * EventBerlangsung.Instance.PengaliUKT);

        if (totalUKT > 0)
        {
            ResourceManager.Instance.AddMoney(totalUKT);
            Debug.Log($"[Ekonomi] Menerima UKT sebesar {totalUKT} dari {ResourceManager.Instance.HumanCount} mahasiswa.");
        }
        else
        {
            Debug.Log("[Ekonomi] Tidak ada mahasiswa, tidak ada UKT masuk.");
        }

        // Nanti di sini kita bisa kurangi uang untuk gaji Dosen & Pengurus
    }

    public void NextPhase()
    {
        if (IsEventActive || IsGameOver || AdaTertunda) return;

        switch (CurrentPhase)
        {
            case GamePhase.Starting: SetPhase(GamePhase.Pagi); break;
            case GamePhase.Pagi: SetPhase(GamePhase.Siang); break;
            case GamePhase.Siang: SetPhase(GamePhase.Malam); break;
            case GamePhase.Malam:
                CurrentDay++;
                ProcessDailyDebt(); // TAMBAHKAN INI: Cek utang tiap ganti hari
                if (!IsGameOver) CekKehabisanManusia();
                if (!IsGameOver) SetPhase(GamePhase.Starting); // Cegah ganti fase kalau udah mati
                break;
        }
    }

    private void ProcessDailyDebt()
    {
        if (ResourceManager.Instance.Money <= 0)
        {
            daysInDebt++;
            Debug.LogWarning($"<color=orange>PERINGATAN!</color> Kampus dalam bahaya bangkrut. Sisa waktu: {3 - daysInDebt} hari lagi!");

            if (Aturan.Bangkrut(daysInDebt))
            {
                TriggerGameOver("BANGKRUT: Kampus tidak bisa membayar utang selama 3 hari!");
            }
        }
        else
        {
            // Kalau uang positif, reset timer
            if (daysInDebt > 0)
            {
                Debug.Log("<color=green>Utang lunas! Peringatan bangkrut dibatalkan.</color>");
            }
            daysInDebt = 0;
        }
    }

    // Setelah hari ke-3, kampus tanpa mahasiswa, dosen, dan staf = kalah
    private void CekKehabisanManusia()
    {
        int antre = RecruitmentManager.Instance != null
            ? RecruitmentManager.Instance.PendingLecturers.Count + RecruitmentManager.Instance.PendingStaff.Count : 0;

        if (Aturan.KehabisanManusia(CurrentDay, ResourceManager.Instance.HumanCount, lecturerCount, staffCount, antre))
            TriggerGameOver("KEHABISAN MANUSIA: Kampusmu kosong!");
    }

    public bool BuyAds(int paket = 0)
    {
        int harga = Aturan.HargaPaket(adsCost, totalAds, paket, out int hargaSesudah);
        if (!ResourceManager.Instance.SpendMoney(Harga(harga))) return false;

        studentSpawnAmount += Aturan.TambahPaket[paket];
        totalAds += Aturan.TambahPaket[paket];
        adsCost = hargaSesudah;
        Debug.Log($"<color=cyan>Iklan dibeli!</color> Mahasiswa per hari jadi {studentSpawnAmount}.");
        return true;
    }

    public void SetData(int savedDay, string savedPhase)
    {
        isLoading = true;
        if (eventPopupUI != null) eventPopupUI.Tutup();
        if (laporanHarian != null) laporanHarian.Sembunyikan();
        IsEventActive = false;
        eventTertunda = null;
        eventSusulan = null;
        laporanTertunda = false;
        CurrentDay = savedDay;
        if (System.Enum.TryParse(savedPhase, out GamePhase phase))
        {
            SetPhase(phase);
        }
        isLoading = false;
    }

    public void SetProgressData(SaveData data)
    {
        daysInDebt = data.daysInDebt;
        studentSpawnAmount = data.studentSpawnAmount;
        adsCost = data.adsCost;
        totalAds = data.totalAds;
        lecturerCount = data.lecturers.Length;
        staffCount = data.staffs.Length;
    }

    private string Statistik()
    {
        ResourceManager r = ResourceManager.Instance;
        return $"Bertahan sampai hari ke-{CurrentDay}\n" +
            $"Uang: {r.Money}   Mahasiswa: {r.HumanCount}\n" +
            $"Dosen: {lecturerCount}   Staf: {staffCount}\n" +
            $"Aura: {AuraManager.Instance.Aura:F0}   Eksposur: {ExposureManager.Instance.Exposure:F0}%";
    }

    private void TriggerGameOver(string reason)
    {
        if (Sandbox.Aktif && !Sandbox.BisaKalah) return; // Sandbox tidak bisa kalah, kecuali diaktifkan

        IsGameOver = true;
        IsEventActive = false; // Matikan event biar gak nyangkut
        Debug.LogError($"[GAME OVER] {reason}");
        if (laporanHarian != null) laporanHarian.Sembunyikan();
        if (eventPopupUI != null) eventPopupUI.panelUtama.SetActive(false);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            // TAMBAHKAN INI: Ubah teks penyebab kematian
            if (textGameOverReason != null) textGameOverReason.text = reason + "\n\n<size=60%>" + Statistik() + "</size>";
        }

        Time.timeScale = 0f;
    }
}