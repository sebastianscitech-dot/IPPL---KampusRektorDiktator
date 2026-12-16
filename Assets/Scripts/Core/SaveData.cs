using System;

[Serializable]
public class StudentData
{
    public float posX;
    public float posY;
}

[Serializable]
public class BuildingSaveData
{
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
    public bool isStriking;
    public float posX;
    public float posY;
}

[Serializable]
public class StaffSaveData
{
    public string name;
    public StaffType type;
    public int salary;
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
    public StudentData[] investigators; // hanya posisi
    public LecturerSaveData[] lecturers;
    public StaffSaveData[] staffs;
    public LecturerData[] pendingLecturers;
    public StaffData[] pendingStaff;
    public int version; // 0 = save lama tanpa data di atas
}