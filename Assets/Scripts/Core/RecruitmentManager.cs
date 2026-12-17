using UnityEngine;
using System.Collections.Generic;

public class RecruitmentManager : MonoBehaviour
{
    public static RecruitmentManager Instance { get; private set; }

    public List<LecturerData> availableLecturers = new List<LecturerData>();
    public List<StaffData> availableStaff = new List<StaffData>();
    private List<StaffData> pendingHiresStaff = new List<StaffData>();

    // Antrean dosen yang udah di-hire tapi belum muncul di map
    private List<LecturerData> pendingHires = new List<LecturerData>();

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {
        GenerateCandidates();
    }

    public void GenerateCandidates()
    {
        availableLecturers.Clear();
        int currentDay = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;

        if (currentDay == 1)
        {
            // HARI 1: Dijamin ada 2 kandidat
            availableLecturers.Add(LecturerData.GenerateRandomLecturer(currentDay, false));
            availableLecturers.Add(LecturerData.GenerateRandomLecturer(currentDay, false));
            Debug.Log("Hari 1: Ada 2 Dosen untuk direkrut!");
        }
        else
        {
            // HARI BIASA: 0 - 2 kandidat secara random
            int jumlahKandidat = Random.Range(0, 3);
            for (int i = 0; i < jumlahKandidat; i++)
            {
                bool isNightOwl = Random.value > 0.8f; // 20% chance bisa kerja malam
                availableLecturers.Add(LecturerData.GenerateRandomLecturer(currentDay, isNightOwl));
            }
        }

        availableStaff.Clear();
        int jumlahKandidatStaff = Random.Range(1, 3); // Biasanya 1-2 staff nongol
        for (int i = 0; i < jumlahKandidatStaff; i++)
        {
            availableStaff.Add(StaffData.GenerateRandomStaff(currentDay));
        }
    }

    // Dosen + staf (termasuk yang masih antre) dibatasi kapasitas Rumah dan Kantor Rektor
    public bool AdaTempatTinggal
    {
        get
        {
            GameManager gm = GameManager.Instance;
            int penghuni = gm.lecturerCount + gm.staffCount + pendingHires.Count + pendingHiresStaff.Count;
            return penghuni < Building.KapasitasHunian;
        }
    }

    // 3x gaji hari ini, dibulatkan ke kelipatan 5
    public static int BiayaRekrut(int gaji) => Aturan.BiayaRekrut(GameManager.Harga(gaji));

    public bool TryHireLecturer(LecturerData data)
    {
        if (!AdaTempatTinggal) return false;
        int hireCost = BiayaRekrut(data.salary);

        if (ResourceManager.Instance.SpendMoney(hireCost))
        {

            // Masukkan ke antrean (belum muncul di map)
            pendingHires.Add(data);
            availableLecturers.Remove(data); // Hilang dari daftar pelamar

            Debug.Log($"<color=green>{data.lecturerName} diterima kerja!</color> (Biaya Hire: {hireCost}). Dia akan datang di fase berikutnya.");
            return true;
        }
        else
        {
            Debug.LogWarning("Uang tidak cukup untuk biaya Hire!");
            return false;
        }
    }

    public bool TryHireStaff(StaffData data)
    {
        if (!AdaTempatTinggal) return false;

        int hireCost = BiayaRekrut(data.salary);

        if (ResourceManager.Instance.SpendMoney(hireCost))
        {
            pendingHiresStaff.Add(data); // Masuk antrean
            availableStaff.Remove(data); // Hilang dari daftar pelamar

            Debug.Log($"<color=green>Staff {data.staffName} diterima kerja!</color>");
            return true;
        }
        else
        {
            Debug.LogWarning("Uang tidak cukup untuk biaya Hire Staff!");
            return false;
        }
    }

    // Dipakai SaveSystem: orang yang sudah dibayar tapi belum muncul di map
    public List<LecturerData> PendingLecturers => pendingHires;
    public List<StaffData> PendingStaff => pendingHiresStaff;

    // Fungsi ini dipanggil GameManager setiap ganti fase
    public void ProcessPendingHires()
    {
        // Pindahkan semua antrean ke map
        List<LecturerData> toSpawn = new List<LecturerData>(pendingHires);
        pendingHires.Clear();

        foreach (var data in toSpawn)
        {
            if (GameManager.Instance != null && GameManager.Instance.lecturerPrefab != null)
            {
                GameObject newLecturerObj = Instantiate(GameManager.Instance.lecturerPrefab, Vector2.zero, Quaternion.identity);
                LecturerAI ai = newLecturerObj.GetComponent<LecturerAI>();

                if (ai != null)
                {
                    ai.compliance = data.compliance;
                    ai.auraPerDay = data.auraPerDay;
                    ai.canWorkNight = data.canWorkNight;
                    ai.lecturerName = data.lecturerName; // Simpan nama di AI
                    ai.kegilaan = data.kegilaan;
                    ai.gaji = data.salary;
                    ai.sifat = data.sifat;
                }

                ai?.DatangDariSelatan();
                GameManager.Instance.lecturerCount++;
            }
        }

        List<StaffData> toSpawnStaff = new List<StaffData>(pendingHiresStaff);
        pendingHiresStaff.Clear();

        foreach (var data in toSpawnStaff)
        {
            if (GameManager.Instance != null && GameManager.Instance.staffPrefab != null)
            {
                GameObject newStaffObj = Instantiate(GameManager.Instance.staffPrefab, new Vector3(2, 0, 0), Quaternion.identity);
                StaffAI ai = newStaffObj.GetComponent<StaffAI>();

                if (ai != null)
                {
                    ai.staffName = data.staffName;
                    ai.staffType = data.staffType;
                    ai.salary = data.salary;
                }

                ai?.DatangDariSelatan();
                GameManager.Instance.staffCount++;
            }
        }
    }
}