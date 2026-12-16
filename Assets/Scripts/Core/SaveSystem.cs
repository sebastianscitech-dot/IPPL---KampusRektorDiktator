using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    private string savePath;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
        savePath = Application.persistentDataPath + "/savegame.json";
    }

    public void SaveGame()
    {
        SaveData data = new SaveData();

        if (ResourceManager.Instance != null)
        {
            data.money = ResourceManager.Instance.Money;
            data.humanCount = ResourceManager.Instance.HumanCount;
        }
        if (AuraManager.Instance != null) data.aura = AuraManager.Instance.Aura;
        if (GameManager.Instance != null)
        {
            data.currentDay = GameManager.Instance.CurrentDay;
            data.currentPhase = GameManager.Instance.CurrentPhase.ToString();
        }

        // --- SIMPAN MAHASISWA ---
        StudentAI[] studentsInScene = FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude);
        data.students = new StudentData[studentsInScene.Length];
        for (int i = 0; i < studentsInScene.Length; i++)
        {
            data.students[i] = new StudentData
            {
                posX = studentsInScene[i].transform.position.x,
                posY = studentsInScene[i].transform.position.y
            };
        }

        // --- SIMPAN GEDUNG ---
        Building[] buildingsInScene = FindObjectsByType<Building>(FindObjectsInactive.Exclude);
        data.buildings = new BuildingSaveData[buildingsInScene.Length];
        for (int i = 0; i < buildingsInScene.Length; i++)
        {
            data.buildings[i] = new BuildingSaveData
            {
                posX = buildingsInScene[i].transform.position.x,
                posY = buildingsInScene[i].transform.position.y
            };
        }

        SaveProgress(data);

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log($"Game Disimpan! ({data.students.Length} Mahasiswa, {data.buildings.Length} Gedung)");
    }

    public void LoadGame()
    {
        if (!File.Exists(savePath)) return;

        string json = File.ReadAllText(savePath);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        // Data progres duluan, supaya HUD membaca hitungan utang yang benar
        if (data.version >= 1) LoadProgress(data);

        // 1. Kembalikan Angka
        if (ResourceManager.Instance != null) ResourceManager.Instance.SetData(data.money, data.humanCount);
        if (AuraManager.Instance != null) AuraManager.Instance.SetData(data.aura);
        if (GameManager.Instance != null) GameManager.Instance.SetData(data.currentDay, data.currentPhase);

        // 2. HANCURKAN OBJEK LAMA DI SCENE
        StudentAI[] oldStudents = FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude);
        foreach (var s in oldStudents) Destroy(s.gameObject);

        Building[] oldBuildings = FindObjectsByType<Building>(FindObjectsInactive.Exclude);
        foreach (var b in oldBuildings) Destroy(b.gameObject);

        // 3. MUNCULKAN KEMBALI DARI DATA
        if (GameManager.Instance != null && GameManager.Instance.studentPrefab != null)
        {
            foreach (var sData in data.students)
            {
                Instantiate(GameManager.Instance.studentPrefab, new Vector3(sData.posX, sData.posY, 0), Quaternion.identity);
            }
        }

        if (BuildManager.Instance != null && BuildManager.Instance.buildingPrefab != null)
        {
            foreach (var bData in data.buildings)
            {
                GameObject newBuilding = Instantiate(BuildManager.Instance.buildingPrefab, new Vector3(bData.posX, bData.posY, 0), Quaternion.identity);
            }
        }

        Debug.Log("Game Berhasil Dimuat beserta Gedung & Mahasiswanya!");
    }

    private void SaveProgress(SaveData data)
    {
        data.version = 1;

        if (ExposureManager.Instance != null) data.exposure = ExposureManager.Instance.Exposure;

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            data.daysInDebt = gm.daysInDebt;
            data.studentSpawnAmount = gm.studentSpawnAmount;
            data.adsCost = gm.adsCost;
            data.totalAds = gm.totalAds;
        }
        if (ActionManager.Instance != null) data.bribeCount = ActionManager.Instance.jumlahSuapInv;
        if (WorldDirectorAI.Instance != null) data.investigatorSpawnBonus = WorldDirectorAI.Instance.investigatorSpawnBonus;

        InvestigatorAI[] investigators = FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude);
        data.investigators = new StudentData[investigators.Length];
        for (int i = 0; i < investigators.Length; i++)
        {
            Vector3 p = investigators[i].transform.position;
            data.investigators[i] = new StudentData { posX = p.x, posY = p.y };
        }

        LecturerAI[] lecturers = FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude);
        data.lecturers = new LecturerSaveData[lecturers.Length];
        for (int i = 0; i < lecturers.Length; i++)
        {
            LecturerAI l = lecturers[i];
            data.lecturers[i] = new LecturerSaveData
            {
                name = l.lecturerName,
                compliance = l.compliance,
                auraPerDay = l.auraPerDay,
                canWorkNight = l.canWorkNight,
                isStriking = l.isStriking,
                posX = l.transform.position.x,
                posY = l.transform.position.y
            };
        }

        StaffAI[] staffs = FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude);
        data.staffs = new StaffSaveData[staffs.Length];
        for (int i = 0; i < staffs.Length; i++)
        {
            StaffAI st = staffs[i];
            data.staffs[i] = new StaffSaveData
            {
                name = st.staffName,
                type = st.staffType,
                salary = st.salary,
                posX = st.transform.position.x,
                posY = st.transform.position.y
            };
        }

        if (RecruitmentManager.Instance != null)
        {
            data.pendingLecturers = RecruitmentManager.Instance.PendingLecturers.ToArray();
            data.pendingStaff = RecruitmentManager.Instance.PendingStaff.ToArray();
        }
    }

    private void LoadProgress(SaveData data)
    {
        GameManager gm = GameManager.Instance;

        if (ExposureManager.Instance != null) ExposureManager.Instance.SetData(data.exposure);
        if (ActionManager.Instance != null) ActionManager.Instance.jumlahSuapInv = data.bribeCount;
        if (WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.investigatorSpawnBonus = data.investigatorSpawnBonus;

        foreach (var old in FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude)) Destroy(old.gameObject);
        foreach (var old in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) Destroy(old.gameObject);
        foreach (var old in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude)) Destroy(old.gameObject);

        if (WorldDirectorAI.Instance != null && WorldDirectorAI.Instance.investigatorPrefab != null)
        {
            foreach (var d in data.investigators)
                Instantiate(WorldDirectorAI.Instance.investigatorPrefab, new Vector3(d.posX, d.posY, 0), Quaternion.identity);
        }

        if (gm == null) return;
        gm.SetProgressData(data);

        if (gm.lecturerPrefab != null)
        {
            foreach (var d in data.lecturers)
            {
                GameObject obj = Instantiate(gm.lecturerPrefab, new Vector3(d.posX, d.posY, 0), Quaternion.identity);
                LecturerAI ai = obj.GetComponent<LecturerAI>();
                ai.lecturerName = d.name;
                ai.compliance = d.compliance;
                ai.auraPerDay = d.auraPerDay;
                ai.canWorkNight = d.canWorkNight;
                ai.RestoreStrike(d.isStriking);
            }
        }

        if (gm.staffPrefab != null)
        {
            foreach (var d in data.staffs)
            {
                GameObject obj = Instantiate(gm.staffPrefab, new Vector3(d.posX, d.posY, 0), Quaternion.identity);
                StaffAI ai = obj.GetComponent<StaffAI>();
                ai.staffName = d.name;
                ai.staffType = d.type;
                ai.salary = d.salary;
            }
        }

        if (RecruitmentManager.Instance != null)
        {
            RecruitmentManager.Instance.PendingLecturers.Clear();
            RecruitmentManager.Instance.PendingLecturers.AddRange(data.pendingLecturers);
            RecruitmentManager.Instance.PendingStaff.Clear();
            RecruitmentManager.Instance.PendingStaff.AddRange(data.pendingStaff);
        }
    }
}
