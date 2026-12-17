using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    // Diisi menu utama kalau pemain memilih "Lanjutkan"
    public static bool muatSaatMulai;

    public const int JumlahSlot = 3;

    public static int Slot
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("SlotSave", 1), 1, JumlahSlot);
        set => PlayerPrefs.SetInt("SlotSave", value);
    }

    // Slot 1 memakai nama file lama supaya save yang sudah ada tidak hilang
    public static string Lokasi(int slot) =>
        Application.persistentDataPath + (slot <= 1 ? "/savegame.json" : $"/savegame{slot}.json");

    public static string LokasiSave => Lokasi(Slot);

    public static bool AdaSave
    {
        get
        {
            for (int i = 1; i <= JumlahSlot; i++)
                if (File.Exists(Lokasi(i))) return true;
            return false;
        }
    }

    // Tombol Save dan Load di menu Pause
    public void BukaSimpan() => PilihSlot.Tampil("Simpan ke slot mana?", PilihSlot.Mode.Simpan, slot =>
    {
        Slot = slot;
        bool tersimpan = SaveGame();
        Notifikasi.Kirim(Sandbox.Aktif ? "Sandbox tidak bisa disimpan"
            : tersimpan ? $"Tersimpan di Slot {slot}" : "Gagal menyimpan, save lama tidak diubah");
    });

    public void BukaMuat() => PilihSlot.Tampil("Muat slot mana?", PilihSlot.Mode.Muat, slot =>
    {
        Slot = slot;
        Notifikasi.Kirim(LoadGame() ? $"Slot {slot} dimuat" : $"Slot {slot} rusak, tidak bisa dimuat");
    });

    private System.Collections.IEnumerator Start()
    {
        if (!muatSaatMulai) yield break;
        muatSaatMulai = false;

        yield return null; // Tunggu semua manager selesai Start
        LoadGame();
        if (RecruitmentManager.Instance != null) RecruitmentManager.Instance.GenerateCandidates();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    // null kalau slot kosong atau filenya rusak
    public static SaveData Baca(int slot)
    {
        try
        {
            SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(Lokasi(slot)));
            bool utuh = d != null && d.currentDay >= 1 && d.students != null && d.buildings != null
                && (d.version < 1 || (d.lecturers != null && d.staffs != null && d.investigators != null
                    && d.pendingLecturers != null && d.pendingStaff != null));
            return utuh ? d : null;
        }
        catch (System.Exception e) when (e is IOException || e is System.ArgumentException || e is System.UnauthorizedAccessException)
        {
            return null;
        }
    }

    public bool SaveGame()
    {
        if (Sandbox.Aktif) return false; // Jangan menimpa permainan normal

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
                posY = studentsInScene[i].transform.position.y,
                spesial = studentsInScene[i].Spesial,
                menginapSampai = studentsInScene[i].menginapSampai,
                skorsSampai = studentsInScene[i].skorsSampai
            };
        }

        // --- SIMPAN GEDUNG ---
        Building[] buildingsInScene = FindObjectsByType<Building>(FindObjectsInactive.Exclude);
        data.buildings = new BuildingSaveData[buildingsInScene.Length];
        for (int i = 0; i < buildingsInScene.Length; i++)
        {
            data.buildings[i] = new BuildingSaveData
            {
                type = buildingsInScene[i].data.type,
                level = buildingsInScene[i].level,
                awal = buildingsInScene[i].awal,
                konstruksi = buildingsInScene[i].konstruksi,
                posX = buildingsInScene[i].transform.position.x,
                posY = buildingsInScene[i].transform.position.y
            };
        }

        SaveProgress(data);

        string json = JsonUtility.ToJson(data, true);
        try
        {
            // Tulis ke file sementara dulu: kalau gagal di tengah jalan, save lama tetap utuh
            string sementara = LokasiSave + ".tmp";
            File.WriteAllText(sementara, json);
            if (File.Exists(LokasiSave)) File.Replace(sementara, LokasiSave, null);
            else File.Move(sementara, LokasiSave);
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning($"Gagal menyimpan: {e.Message}");
            return false;
        }
        Debug.Log($"Game Disimpan! ({data.students.Length} Mahasiswa, {data.buildings.Length} Gedung)");
        return true;
    }

    public bool LoadGame()
    {
        SaveData data = Baca(Slot);
        if (data == null) return false;

        // Data progres duluan, supaya HUD membaca hitungan utang yang benar
        if (data.version >= 1) LoadProgress(data);

        // 1. Kembalikan Angka
        if (ResourceManager.Instance != null) {
            ResourceManager.Instance.SetData(data.money, data.humanCount);
            ResourceManager.Instance.HutangSuap = data.hutangSuap;
            ResourceManager.Instance.HariSuap = data.hariSuap;
        }
        if (PetaKampus.Instance != null) PetaKampus.Instance.PulihkanJalan(data.jalan);
        if (AuraManager.Instance != null) AuraManager.Instance.SetData(data.aura);
        if (GameManager.Instance != null) GameManager.Instance.SetData(data.currentDay, data.currentPhase);

        // 2. HANCURKAN OBJEK LAMA DI SCENE
        StudentAI[] oldStudents = FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude);
        foreach (var s in oldStudents) Destroy(s.gameObject);

        Building[] oldBuildings = FindObjectsByType<Building>(FindObjectsInactive.Exclude);
        // Save lama (sebelum ada jenis gedung) tidak mencatat gedung bawaan, jadi itu dipertahankan
        foreach (var b in oldBuildings)
        {
            if (data.version < 2 && b.awal) continue;
            b.gameObject.SetActive(false);
            Destroy(b.gameObject);
        }

        // 3. MUNCULKAN KEMBALI DARI DATA
        if (GameManager.Instance != null && GameManager.Instance.studentPrefab != null)
        {
            foreach (var sData in data.students)
            {
                var m = Instantiate(GameManager.Instance.studentPrefab, new Vector3(sData.posX, sData.posY, 0), Quaternion.identity).GetComponent<StudentAI>();
                m.SetSpesial(sData.spesial);
                m.menginapSampai = sData.menginapSampai;
                m.skorsSampai = sData.skorsSampai;
            }
        }

        BuildManager bm = BuildManager.Instance;
        if (bm != null && bm.buildingPrefab != null)
        {
            foreach (var bData in data.buildings)
            {
                // Gedung dari save lama dianggap Kelas
                BuildingData jenis = bm.Cari(data.version >= 2 ? bData.type : BuildingType.Kelas);
                Vector2 pos = new Vector2(bData.posX, bData.posY);
                if (data.version < 2 && !Building.Kosong(pos, jenis.size)) continue;
                Building g = bm.Taruh(jenis, pos, bData.level, bData.awal);
                g.konstruksi = bData.konstruksi;
                g.Terapkan();
            }
        }

        if (BuildManager.Instance != null) BuildManager.Instance.tingkatBuka = data.tingkatBuka;
        if (EventBerlangsung.Instance != null)
            EventBerlangsung.Instance.daftar = new System.Collections.Generic.List<EventAktif>(data.eventAktif ?? new EventAktif[0]);
        if (GameManager.Instance != null) GameManager.Instance.PulihkanWaktu(data.waktuFase);

        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.MulaiHari();
        FindAnyObjectByType<HUDManager>()?.Setel();

        Debug.Log("Game Berhasil Dimuat beserta Gedung & Mahasiswanya!");
        return true;
    }

    private static StudentData[] Posisi(Component[] daftar)
    {
        var hasil = new StudentData[daftar.Length];
        for (int i = 0; i < daftar.Length; i++)
            hasil[i] = new StudentData { posX = daftar[i].transform.position.x, posY = daftar[i].transform.position.y };
        return hasil;
    }

    private static void Munculkan<T>(GameObject prefab, StudentData[] daftar) where T : Component
    {
        foreach (var lama in FindObjectsByType<T>(FindObjectsInactive.Exclude))
        {
            lama.gameObject.SetActive(false);
            Destroy(lama.gameObject);
        }
        if (prefab == null || daftar == null) return;
        foreach (var d in daftar) Instantiate(prefab, new Vector3(d.posX, d.posY, 0), Quaternion.identity);
    }

    private void SaveProgress(SaveData data)
    {
        data.version = 11;
        if (ResourceManager.Instance != null) data.hariSuap = ResourceManager.Instance.HariSuap;
        data.jalan = PetaKampus.DataJalan();
        if (ResourceManager.Instance != null) data.hutangSuap = ResourceManager.Instance.HutangSuap;
        if (ExposureManager.Instance != null) data.eksposurTerungkap = ExposureManager.Instance.Terungkap;
        if (GameManager.Instance != null) data.waktuFase = GameManager.Instance.WaktuFase;
        if (BuildManager.Instance != null) data.tingkatBuka = BuildManager.Instance.tingkatBuka;
        if (EventBerlangsung.Instance != null) data.eventAktif = EventBerlangsung.Instance.daftar.ToArray();

        AksiTambahan extra = AksiTambahan.Instance;
        if (extra != null)
        {
            data.intervalGaji = extra.intervalGaji;
            data.gajiTertunda = extra.gajiTertunda;
            data.hariTraktir = extra.hariTraktir;
            data.hariDana = extra.hariDana;
            data.hariJual = extra.hariJual;
            data.hariSumbang = extra.hariSumbang;
            data.utang = extra.utang;
            data.jatuhTempo = extra.jatuhTempo;
            data.dosenMati = extra.dosenMati.ToArray();
        }
        data.homeless = Posisi(FindObjectsByType<HomelessAI>(FindObjectsInactive.Exclude));
        data.makhluk = Posisi(FindObjectsByType<MakhlukAI>(FindObjectsInactive.Exclude));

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
        if (WorldDirectorAI.Instance != null) data.kecurigaan = WorldDirectorAI.Instance.kecurigaan;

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
                gaji = l.gaji,
                isStriking = l.isStriking,
                hariTerakhirDikurung = l.hariTerakhirDikurung,
                hariMenginap = l.hariMenginap,
                hariBonus = l.hariBonus,
                nyawa = l.nyawa,
                kegilaan = l.kegilaan,
                sifat = l.sifat,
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
                loyalitas = st.loyalitas,
                hariMenginap = st.hariMenginap,
                hariBonus = st.hariBonus,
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

        if (ExposureManager.Instance != null)
        {
            ExposureManager.Instance.Terungkap = data.eksposurTerungkap;
            ExposureManager.Instance.SetData(data.exposure);
        }
        if (ActionManager.Instance != null) ActionManager.Instance.jumlahSuapInv = data.bribeCount;
        if (WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.investigatorSpawnBonus = data.investigatorSpawnBonus;
        if (WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.kecurigaan = data.kecurigaan;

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

        AksiTambahan extra = AksiTambahan.Instance;
        if (extra != null)
        {
            extra.intervalGaji = Mathf.Max(1, data.intervalGaji);
            extra.gajiTertunda = data.gajiTertunda;
            extra.hariTraktir = data.hariTraktir;
            extra.hariDana = data.hariDana;
            extra.hariJual = data.hariJual;
            extra.hariSumbang = data.hariSumbang;
            extra.utang = data.utang;
            extra.jatuhTempo = data.jatuhTempo;
            extra.dosenMati = new System.Collections.Generic.List<LecturerData>(data.dosenMati ?? new LecturerData[0]);

            Munculkan<HomelessAI>(extra.homelessPrefab, data.homeless);
            Munculkan<MakhlukAI>(extra.makhlukPrefab, data.makhluk);
        }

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
                if (d.gaji > 0) ai.gaji = d.gaji;
                ai.RestoreStrike(d.isStriking);
                ai.hariTerakhirDikurung = d.hariTerakhirDikurung;
                if (data.version >= 4)
                {
                    ai.nyawa = d.nyawa;
                    ai.kegilaan = d.kegilaan;
                    ai.sifat = d.sifat;
                }
                ai.hariMenginap = d.hariMenginap;
                ai.hariBonus = d.hariBonus;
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
                if (data.version >= 3) ai.SetLoyalitas(d.loyalitas);
                ai.hariMenginap = d.hariMenginap;
                ai.hariBonus = d.hariBonus;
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
