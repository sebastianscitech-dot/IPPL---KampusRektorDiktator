using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Ringkasan yang muncul tiap Malam
public class LaporanHarianUI : MonoBehaviour
{
    public static LaporanHarianUI Instance { get; private set; }

    public GameObject panel;
    public TextMeshProUGUI textJudul;
    public TextMeshProUGUI textIsi;

    private readonly List<string> kejadian = new List<string>();
    private int masukAwal, keluarAwal, gajiAwal, manusiaAwal;
    private float auraAwal, eksposurAwal;

    private void Awake()
    {
        Instance = this;
    }

    // Dipanggil saat hari baru dimulai dan setelah load
    public void MulaiHari()
    {
        kejadian.Clear();
        if (ResourceManager.Instance != null)
        {
            masukAwal = ResourceManager.Instance.TotalMasuk;
            keluarAwal = ResourceManager.Instance.TotalKeluar;
            gajiAwal = ResourceManager.Instance.TotalGaji;
            manusiaAwal = ResourceManager.Instance.HumanCount;
        }
        if (AuraManager.Instance != null) auraAwal = AuraManager.Instance.Aura;
        if (ExposureManager.Instance != null) eksposurAwal = ExposureManager.Instance.Exposure;
    }

    public void Catat(string teks) => kejadian.Add(teks);

    public void Tampilkan()
    {
        ResourceManager r = ResourceManager.Instance;
        GameManager gm = GameManager.Instance;

        int keluar = r.TotalKeluar - keluarAwal, gaji = r.TotalGaji - gajiAwal;

        textJudul.text = $"Laporan Hari {gm.CurrentDay}";
        textIsi.text =
            $"Pemasukan : {r.TotalMasuk - masukAwal}\n" +
            $"Pengeluaran : {keluar} [{gaji} (gaji) + {keluar - gaji} (sumber lain)]\n" +
            $"Uang sekarang : {r.Money}\n" +
            (r.HutangSuap > 0 ? $"Sisa utang gelap : {r.HutangSuap} (dipotong 20% pendapatan)\n" : "") +
            $"Mahasiswa : {r.HumanCount}/{Building.TotalKapasitas(BuildingType.Kelas)} ({r.HumanCount - manusiaAwal:+0;-0;0})\n" +
            $"Dosen : {gm.lecturerCount}   Staf : {gm.staffCount}\n" +
            $"Aura : {AuraManager.Instance.Aura:F0} ({AuraManager.Instance.Aura - auraAwal:+0;-0;0})\n" +
            (ExposureManager.Instance.Terungkap ? $"Eksposur : {ExposureManager.Instance.Exposure:F1}% ({ExposureManager.Instance.Exposure - eksposurAwal:+0.0;-0.0;0})\n" : "") + "\n" +
            "Kejadian:\n" + (kejadian.Count == 0 ? "Tidak ada aktivitas" : "- " + string.Join("\n- ", kejadian));

        panel.SetActive(true);
    }

    public void Sembunyikan()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void AkhiriHari()
    {
        Sembunyikan();
        GameManager.Instance.EndEvent();
        GameManager.Instance.NextPhase();
    }

    public void KelilingKampus()
    {
        Sembunyikan();
        GameManager.Instance.EndEvent();
    }
}
