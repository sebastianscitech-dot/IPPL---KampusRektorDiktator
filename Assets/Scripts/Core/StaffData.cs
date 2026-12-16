using UnityEngine;

public enum StaffType { Admin, Satpam, Pekerja }

[System.Serializable]
public class StaffData
{
    public string staffName;
    public StaffType staffType;
    public int salary;

    public static StaffData GenerateRandomStaff(int day)
    {
        StaffData newStaff = new StaffData();

        // Pilih tipe staff secara acak
        int randomType = Random.Range(0, 3);
        newStaff.staffType = (StaffType)randomType;

        // Kasih nama sesuai tipenya
        switch (newStaff.staffType)
        {
            case StaffType.Admin:
                newStaff.staffName = "Admin " + GetRandomName();
                break;
            case StaffType.Satpam:
                newStaff.staffName = "Satpam " + GetRandomName();
                break;
            case StaffType.Pekerja:
                newStaff.staffName = "Pekerja " + GetRandomName();
                break;
        }

        // Gaji staff lebih murah dari dosen (misal 15 - 30)
        newStaff.salary = Random.Range(15, 31) + (day * 2);

        return newStaff;
    }

    private static string GetRandomName()
    {
        string[] names = { "Budi", "Siti", "Agus", "Joko", "Rina", "Dodi", "Ujang", "Asep" };
        return names[Random.Range(0, names.Length)];
    }
}