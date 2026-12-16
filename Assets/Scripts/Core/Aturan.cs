using UnityEngine;

public enum SifatDosen { Biasa, Teladan, Penjilat, Nyentrik, Abadi, Peneliti }

// Rumus permainan yang tidak butuh scene, supaya bisa diuji (lihat Assets/Editor/Tests)
public static class Aturan
{
    public const int UktPerMahasiswa = 30;
    public const int Pinjaman = 300;
    public const int PinjamanKembali = 390;
    public const int TenorPinjaman = 5;
    public const float BatasGila = 70f;

    public static int UKT(int mahasiswa, float bonus) => Mathf.RoundToInt(mahasiswa * UktPerMahasiswa * (1f + bonus));
    public static float BonusUKT(int admin) => Mathf.Min(admin * 0.1f, 0.5f);
    public static float RedamEksposur(int satpam) => Mathf.Min(satpam * 0.2f, 0.6f);
    public static float DiskonBangun(int pekerja) => Mathf.Min(pekerja * 0.1f, 0.3f);
    public static bool HariGajian(int hari, int interval) => hari % Mathf.Max(1, interval) == 0;

    // Dosen yang terlalu gila mengajar dengan cara chaos: Aura turun
    public static float AuraMengajar(float aura, float kegilaan, SifatDosen sifat)
    {
        if (kegilaan >= BatasGila) return -aura;
        return sifat == SifatDosen.Teladan ? aura * 1.5f : aura;
    }

    public static float BatasKepatuhan(SifatDosen sifat) => sifat == SifatDosen.Penjilat ? 35f : 0f;
    public static int DanaPenelitian(int dosen, int peneliti) => 30 * dosen + 30 * peneliti;
    public static int Sumbangan(int manusia) => 8 * manusia;

    public static string Keterangan(SifatDosen sifat)
    {
        switch (sifat)
        {
            case SifatDosen.Teladan: return "Aura mengajar x1,5";
            case SifatDosen.Penjilat: return "Tidak pernah mogok";
            case SifatDosen.Nyentrik: return "Cepat gila";
            case SifatDosen.Abadi: return "Nyawa tidak berkurang";
            case SifatDosen.Peneliti: return "Dana penelitian x2";
            default: return "Tanpa keunikan";
        }
    }
}
