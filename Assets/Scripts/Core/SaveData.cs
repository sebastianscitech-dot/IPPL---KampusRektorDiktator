using System;

[Serializable]
public class StudentData
{
    public bool spesial;
    public int menginapSampai;
    public int skorsSampai;
    public float posX;
    public float posY;
}

[Serializable]
public class BuildingSaveData
{
    public bool konstruksi;
    public BuildingType type;
    public int level;
    public bool awal;
    public float posX;
    public float posY;
}

[Serializable]
public class LecturerSaveData
{
    public string name;
    public float compliance;
    public float auraPerDay;
    public bool canWorkNight;
    public int gaji;
    public bool isStriking;
    public int hariTerakhirDikurung;
    public float nyawa;
    public float kegilaan;
    public SifatDosen sifat;
    public int hariMenginap;
    public int hariBonus;
    public float posX;
    public float posY;
}

[Serializable]
public class StaffSaveData
{
    public string name;
    public StaffType type;
    public int salary;
    public float loyalitas;
    public int hariMenginap;
    public int hariBonus;
    public float posX;
    public float posY;
}

[Serializable]
public class SaveData
{
    public int money;
    public int humanCount;
    public float aura;
    public int currentDay;
    public string currentPhase;

    // TAMBAHAN: Array untuk nyimpen banyak mahasiswa & gedung
    public StudentData[] students;
    public BuildingSaveData[] buildings;

    public float exposure;
    public int daysInDebt;
    public int studentSpawnAmount;
    public int adsCost;
    public int totalAds;
    public int bribeCount;
    public int investigatorSpawnBonus;
    public float kecurigaan;
    public int intervalGaji;
    public int gajiTertunda;
    public int hariTraktir;
    public int hariDana, hariJual, hariSumbang;
    public int utang, jatuhTempo;
    public LecturerData[] dosenMati;
    public StudentData[] homeless; // hanya posisi
    public StudentData[] makhluk;  // hanya posisi
    public StudentData[] investigators; // hanya posisi
    public LecturerSaveData[] lecturers;
    public StaffSaveData[] staffs;
    public LecturerData[] pendingLecturers;
    public StaffData[] pendingStaff;
    public float waktuFase;
    public bool eksposurTerungkap;
    public int hutangSuap;
    public int hariSuap;
    public int[] jalan; // pasangan x, y
    public int tingkatBuka;
    public EventAktif[] eventAktif;
    public int version; // 0 = save lama tanpa data di atas
}