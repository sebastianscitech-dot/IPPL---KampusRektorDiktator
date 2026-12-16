using System.Collections.Generic;
using UnityEngine;

public class StaffAI : HumanAI
{
    public string staffName;
    public StaffType staffType;
    public int salary;

    public float loyalitas = 70f; // Di bawah 30 = membangkang, efeknya hilang
    public bool Membangkang => loyalitas < 30f;

    private SpriteRenderer sr;
    private Color warnaAsli;

    protected override void Awake()
    {
        base.Awake();
        loyalitas = Random.Range(50f, 90f);
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) warnaAsli = sr.color;
    }

    public void UbahLoyalitas(float jumlah) => SetLoyalitas(loyalitas + jumlah);

    public void SetLoyalitas(float nilai)
    {
        loyalitas = Mathf.Clamp(nilai, 0f, 100f);
        if (sr != null) sr.color = Membangkang ? Color.red : warnaAsli;
    }

    private static readonly List<StaffAI> semua = new List<StaffAI>();
    private void OnEnable() => semua.Add(this);
    private void OnDisable() => semua.Remove(this);

    public static int Jumlah(StaffType tipe) => semua.FindAll(s => s.staffType == tipe && !s.Membangkang).Count;

    // Efek tiap tipe staf, ada batas maksimalnya
    public static float BonusUKT => Mathf.Min(0.5f, 0.1f * Jumlah(StaffType.Admin));          // Admin: UKT naik
    public static float RedamEksposur => Mathf.Min(0.6f, 0.2f * Jumlah(StaffType.Satpam));    // Satpam: Eksposur melambat
    public static float DiskonBangun => Mathf.Min(0.3f, 0.1f * Jumlah(StaffType.Pekerja));    // Pekerja: bangun lebih murah

    public string Tugas
    {
        get
        {
            switch (staffType)
            {
                case StaffType.Admin: return "UKT +10% per Admin (maks 50%)";
                case StaffType.Satpam: return "Eksposur 20% lebih lambat per Satpam (maks 60%)";
                default: return "Biaya bangun -10% per Pekerja (maks 30%)";
            }
        }
    }

    protected override Vector2 PilihTujuan(GameManager.GamePhase fase)
    {
        // Satpam berkeliling terus, termasuk malam
        if (staffType == StaffType.Satpam || hariMenginap == GameManager.Instance.CurrentDay) return KelilingGedung();

        if (fase == GameManager.GamePhase.Malam) return DiGedung(BuildingType.Rumah, BuildingType.KantorRektor);
        if (staffType == StaffType.Admin) return DiGedung(BuildingType.KantorRektor);
        return KelilingGedung(); // Pekerja mengurus fasilitas
    }

    private Vector2 KelilingGedung() =>
        Building.Semua.Count > 0 ? DiDalam(Building.Semua[Random.Range(0, Building.Semua.Count)]) : Sekitar();
}
