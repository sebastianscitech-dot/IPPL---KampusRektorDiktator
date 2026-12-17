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

    // Bangun saat Pagi/Siang di dekat mahasiswa membuat bising
    public static int DendaBangunDekat(int mahasiswaDekat) => Mathf.Min(mahasiswaDekat * 2, 10);

    // Urutan terbukanya gedung; tiap syarat lebih berat dari sebelumnya
    public static readonly (BuildingType tipe, int uang, int mahasiswa)[] UrutanBuka =
    {
        (BuildingType.Rumah, 400, 8),
        (BuildingType.Kantin, 1000, 20),
        (BuildingType.Perpustakaan, 1800, 30),
        (BuildingType.Lab, 3000, 40),
    };

    public static int TingkatBuka(int tingkat, int uang, int mahasiswa)
    {
        while (tingkat < UrutanBuka.Length && uang >= UrutanBuka[tingkat].uang && mahasiswa >= UrutanBuka[tingkat].mahasiswa) tingkat++;
        return tingkat;
    }

    // Semua harga naik 5% dari harga awal tiap hari
    public const float InflasiPerHari = 0.05f;
    public static int Harga(int dasar, int hari) => Mathf.RoundToInt(dasar * (1f + InflasiPerHari * Mathf.Max(0, hari - 1)));
    public static int BiayaRekrut(int gaji) => Mathf.RoundToInt(gaji * 3 / 5f) * 5;

    // Dosen yang kurang patuh bisa minta naik gaji tiap pergantian fase
    public const int NaikGaji = 5;

    public const int LamaSkors = 3; // hari

    // Paket iklan: tambahan mahasiswa per hari dan potongan harga
    public static readonly string[] NamaPaket = { "Selebaran", "Baliho", "Iklan TV" };
    public static readonly int[] TambahPaket = { 1, 2, 4 };
    private static readonly float[] DiskonPaket = { 0f, 0.1f, 0.2f };

    // Sama dengan membeli satu per satu (harga terus naik), dikurangi diskon paket
    public static int HargaPaket(int hargaSatuan, int totalIklan, int paket, out int hargaSesudah)
    {
        int jumlah = 0;
        for (int i = 0; i < TambahPaket[paket]; i++)
        {
            jumlah += hargaSatuan;
            hargaSatuan += 50 * ++totalIklan;
        }
        hargaSesudah = hargaSatuan;
        return Mathf.RoundToInt(jumlah * (1f - DiskonPaket[paket]));
    }

    public static float Eksposur(float kini, float laju, int penyelidik, float redam, float detik) =>
        Mathf.Clamp(kini + laju * penyelidik * (1f - redam) * detik, 0f, 100f);

    public static bool Dipenjara(float eksposur) => eksposur >= 100f;
    public static bool Bangkrut(int hariBerutang) => hariBerutang >= 3;
    public static bool KehabisanManusia(int hari, int mahasiswa, int dosen, int staf, int antre) =>
        hari > 3 && mahasiswa <= 0 && dosen <= 0 && staf <= 0 && antre == 0;
    public static float PeluangNaikGaji(float kepatuhan) => Mathf.Max(0f, 80f - kepatuhan) * 0.005f;

    // Uang suapan: maksimal 2x uang yang dimiliki; kalau tidak punya, penutup utang + 100
    public static int MaksSuap(int uang) => uang > 0 ? uang * 2 : -uang + 100;
    public static int KembaliSuap(int jumlah) => Mathf.RoundToInt(jumlah * 1.2f);
    public static int PotonganSuap(int masuk, int hutang) => Mathf.Min(hutang, Mathf.RoundToInt(masuk * 0.2f));

    // Makin jauh Aura ke satu sisi, makin banyak dan makin sering event sisi itu
    public static float BobotEvent(GameEvent.Jalur jalur, float ambang, float dasar, float aura)
    {
        if (jalur == GameEvent.Jalur.Netral || jalur == GameEvent.Jalur.Langka) return dasar;
        float searah = jalur == GameEvent.Jalur.Terang ? aura : -aura;
        return searah >= ambang && searah > 0f ? dasar * (1f + searah / 25f) : 0f;
    }

    public const int BiayaJalan = 5; // per petak

    public static string Peran(StaffType tipe)
    {
        switch (tipe)
        {
            case StaffType.Admin: return "UKT +10% per Admin (maks 50%)";
            case StaffType.Satpam: return "Eksposur 20% lebih lambat per Satpam (maks 60%)";
            default: return "Biaya bangun -10% per Pekerja (maks 30%)";
        }
    }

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
