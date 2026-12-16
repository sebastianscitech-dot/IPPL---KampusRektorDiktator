using System.Collections.Generic;
using UnityEngine;

// Aksi baik, aksi kotor tambahan, jadwal gaji, dan kedatangan Homeless Guy
public class AksiTambahan : MonoBehaviour
{
    public static AksiTambahan Instance { get; private set; }

    public GameObject homelessPrefab;
    public GameObject makhlukPrefab;

    [Header("Aksi Baik")]
    public int biayaTraktir = 50;
    public int biayaBonus = 60;
    public int biayaMakan = 20;

    [Header("Homeless Guy")]
    public float peluangHomeless = 0.25f;
    public int maksHomeless = 3;

    [Header("Keadaan (ikut disimpan)")]
    public int intervalGaji = 1; // 1, 3, atau 7 hari
    public int gajiTertunda;
    public int hariTraktir;
    public int hariDana, hariJual, hariSumbang;
    public int utang, jatuhTempo;
    public List<LecturerData> dosenMati = new List<LecturerData>();

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private static int Hari => GameManager.Instance.CurrentDay;
    private static DirtyActionManager Kotor => DirtyActionManager.Instance;
    private static bool Bayar(int biaya) => ResourceManager.Instance.SpendMoney(biaya);
    private static int Uang => ResourceManager.Instance.Money;

    private static void Catat(string teks)
    {
        if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat(teks);
    }

    // ---------- Aksi baik ----------
    public bool BisaTraktir => hariTraktir != Hari && Uang >= biayaTraktir;

    public void Traktir()
    {
        if (!BisaTraktir || !Bayar(biayaTraktir)) return;
        hariTraktir = Hari;
        AuraManager.Instance.AddAura(8f);
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) d.UbahKegilaan(-10f);
        Catat("Rektor mentraktir satu kampus");
    }

    public bool BisaBonus(HumanAI orang) => orang.hariBonus != Hari && Uang >= biayaBonus;

    public void BeriBonus(HumanAI orang)
    {
        if (!BisaBonus(orang) || !Bayar(biayaBonus)) return;
        orang.hariBonus = Hari;
        if (orang is LecturerAI d)
        {
            d.Appease(Mathf.Min(20f, 100f - d.compliance));
            d.UbahKegilaan(-15f);
        }
        if (orang is StaffAI s) s.UbahLoyalitas(25f);
        AuraManager.Instance.AddAura(2f);
    }

    public void BeriMakan(HomelessAI h)
    {
        if (!BisaMakan(h) || !Bayar(biayaMakan)) return;
        h.hariBonus = Hari;
        AuraManager.Instance.AddAura(4f);
    }

    public bool BisaMakan(HomelessAI h) => h.hariBonus != Hari && Uang >= biayaMakan;

    // ---------- Staf dan dosen ----------
    public void GantiProfesi(StaffAI s)
    {
        s.staffType = (StaffType)(((int)s.staffType + 1) % 3);
        int spasi = s.staffName.IndexOf(' ');
        s.staffName = s.staffType + " " + s.staffName.Substring(spasi + 1);
        s.UbahLoyalitas(-20f); // Dipaksa, jadi tidak senang
    }

    public bool BisaMenginap(HumanAI orang) =>
        orang.hariMenginap != Hari && GameManager.Instance.CurrentPhase != GameManager.GamePhase.Malam;

    public void PaksaMenginap(HumanAI orang)
    {
        if (!BisaMenginap(orang)) return;
        orang.hariMenginap = Hari;
        if (orang is LecturerAI d)
        {
            d.ReduceCompliance(10f);
            d.UbahKegilaan(10f);
        }
        if (orang is StaffAI s) s.UbahLoyalitas(-10f);
    }

    public void GantiJadwalGaji() => intervalGaji = intervalGaji == 1 ? 3 : intervalGaji == 3 ? 7 : 1;

    // ---------- Aksi kotor (Siang/Malam) ----------
    public void HapusMemori(StaffAI s)
    {
        if (!Kotor.BisaAksiKotor()) return;
        bool berhasil = Random.value < 0.7f;
        if (berhasil) s.SetLoyalitas(100f);
        else s.UbahLoyalitas(-30f);
        Kotor.Konsekuensi(3f, berhasil ? 0f : 15f);
        Catat(berhasil ? $"Memori {s.staffName} dihapus" : $"Penghapusan memori {s.staffName} gagal");
    }

    public void JadikanMakhluk(HumanAI korban)
    {
        if (!Kotor.BisaAksiKotor() || makhlukPrefab == null) return;
        if (korban is StudentAI)
        {
            if (ResourceManager.Instance.HumanCount <= 0) return;
            ResourceManager.Instance.RemoveHuman(1);
        }
        Instantiate(makhlukPrefab, korban.transform.position, Quaternion.identity);
        korban.gameObject.SetActive(false);
        Destroy(korban.gameObject);
        Kotor.Konsekuensi(8f, 15f);
        Catat("Seseorang diubah menjadi makhluk penjaga");
    }

    public void KorbankanHomeless(HomelessAI h)
    {
        if (!Kotor.BisaAksiKotor()) return;
        h.gameObject.SetActive(false);
        Destroy(h.gameObject);
        ResourceManager.Instance.AddMoney(60);
        Kotor.Konsekuensi(6f, 10f);
        Catat("Seorang Homeless Guy menghilang");
    }

    public void Usir(HomelessAI h)
    {
        h.gameObject.SetActive(false);
        Destroy(h.gameObject);
        AuraManager.Instance.AddAura(-2f);
    }

    public void Habisi(LecturerAI d)
    {
        if (!Kotor.BisaAksiKotor()) return;
        string nama = d.lecturerName;
        Arsipkan(d);
        Kotor.Konsekuensi(10f, 20f);
        Catat($"{nama} dihabisi");
    }

    // Dosen yang mati diarsipkan supaya bisa di-clone
    private void Arsipkan(LecturerAI d)
    {
        dosenMati.Add(new LecturerData { lecturerName = d.lecturerName, auraPerDay = d.auraPerDay, canWorkNight = d.canWorkNight, sifat = d.sifat });
        d.gameObject.SetActive(false);
        Destroy(d.gameObject);
        GameManager.Instance.lecturerCount--;
    }

    public void DosenMeninggal(LecturerAI d)
    {
        if (!d.gameObject.activeSelf) return;
        Catat($"{d.lecturerName} meninggal kelelahan");
        Arsipkan(d);
        AuraManager.Instance.AddAura(-5f);
        WorldDirectorAI.Instance.TambahKecurigaan(10f);
    }

    public bool BisaClone => dosenMati.Count > 0 && Kotor.BisaAksiKotor() && RecruitmentManager.Instance.AdaTempatTinggal;

    public void CloneDosen()
    {
        if (!BisaClone) return;
        LecturerData asli = dosenMati[dosenMati.Count - 1];
        dosenMati.RemoveAt(dosenMati.Count - 1);

        LecturerAI klon = Instantiate(GameManager.Instance.lecturerPrefab, Vector3.zero, Quaternion.identity).GetComponent<LecturerAI>();
        klon.lecturerName = asli.lecturerName.Replace(" (Klon)", "") + " (Klon)";
        klon.auraPerDay = asli.auraPerDay;
        klon.canWorkNight = asli.canWorkNight;
        klon.compliance = 100f;
        klon.sifat = asli.sifat;
        klon.kegilaan = 30f;
        GameManager.Instance.lecturerCount++;
        Kotor.Konsekuensi(3f, 20f); // Identitas palsu
        Catat($"{klon.lecturerName} lahir");
    }

    // ---------- Sumber uang ----------
    public bool BisaDana => (hariDana == 0 || Hari - hariDana >= 3) && DosenAktif(out _) > 0;
    public bool BisaJual => hariJual != Hari;
    public bool BisaPinjam => utang == 0;
    public bool BisaBayar => utang > 0 && Uang >= utang;
    public bool BisaSumbang => hariSumbang != Hari && ResourceManager.Instance.HumanCount > 0;

    public int DosenAktif(out int peneliti)
    {
        int n = 0;
        peneliti = 0;
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude))
        {
            if (d.isStriking) continue;
            n++;
            if (d.sifat == SifatDosen.Peneliti) peneliti++;
        }
        return n;
    }

    public void DanaPenelitian()
    {
        if (!BisaDana) return;
        hariDana = Hari;
        int dosen = DosenAktif(out int peneliti);
        ResourceManager.Instance.AddMoney(Aturan.DanaPenelitian(dosen, peneliti));
        AuraManager.Instance.AddAura(1f);
        Catat("Dana penelitian cair");
    }

    public void JualBarang()
    {
        if (!BisaJual) return;
        hariJual = Hari;
        ResourceManager.Instance.AddMoney(60);
        AuraManager.Instance.AddAura(-2f);
        Catat("Barang kampus dijual");
    }

    public void Pinjam()
    {
        if (!BisaPinjam) return;
        utang = Aturan.PinjamanKembali;
        jatuhTempo = Hari + Aturan.TenorPinjaman;
        ResourceManager.Instance.AddMoney(Aturan.Pinjaman);
        Catat($"Berutang pada pihak luar, jatuh tempo hari {jatuhTempo}");
    }

    public void BayarPinjaman()
    {
        if (!BisaBayar || !Bayar(utang)) return;
        utang = 0;
        Catat("Pinjaman lunas");
    }

    public void SumbanganSukarela()
    {
        if (!BisaSumbang) return;
        hariSumbang = Hari;
        ResourceManager.Instance.AddMoney(Aturan.Sumbangan(ResourceManager.Instance.HumanCount));
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) d.ReduceCompliance(8f);
        foreach (var s in FindObjectsByType<StaffAI>(FindObjectsInactive.Exclude)) s.UbahLoyalitas(-8f);
        AuraManager.Instance.AddAura(-3f);
        Catat("Sumbangan \"sukarela\" dipungut");
    }

    // ---------- Harian ----------
    public void Pagi()
    {
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude)) d.PulihHarian();
        KedatanganHomeless();
        if (utang > 0 && Hari > jatuhTempo)
        {
            AuraManager.Instance.AddAura(-3f);
            WorldDirectorAI.Instance.TambahKecurigaan(10f);
            Catat("Penagih utang membuat keributan");
        }
    }

    public void KedatanganHomeless()
    {
        if (homelessPrefab == null || Random.value > peluangHomeless) return;
        if (FindObjectsByType<HomelessAI>(FindObjectsInactive.Exclude).Length >= maksHomeless) return;
        Instantiate(homelessPrefab, new Vector3(Random.Range(-8f, 8f), -6f, 0f), Quaternion.identity);
        Catat("Seorang Homeless Guy datang");
    }
}
