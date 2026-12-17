using TMPro;
using UnityEngine;

// Tutorial singkat: muncul sekali, bisa dibuka lagi dari menu Pause
public class TutorialUI : MonoBehaviour
{
    public const string Kunci = "TutorialSelesai";

    public GameObject panel;
    public TMP_Text textJudul;
    public TMP_Text textIsi;
    public TMP_Text textTombol;

    private static readonly string[,] halaman =
    {
        { "Selamat datang, Rektor", "Kamu Rektor abadi. Bangun kampusmu dan jangan sampai jatuh.\n\nKalah kalau Eksposur 100%, utang tidak terbayar 3 hari, atau kampus kosong." },
        { "Satu hari, empat fase", "Persiapan: bangun gedung, tanpa batas waktu. Tekan NEXT PHASE untuk mulai.\nPagi: mahasiswa dan pelamar datang.\nSiang: UKT masuk, dosen mengajar, ada event.\nMalam: gaji dibayar, laporan harian.\n\nSesudahnya waktu berjalan sendiri, dan berhenti selagi ada panel terbuka atau mode bangun." },
        { "Kontrol", "WASD / panah: bergerak\nE: berinteraksi dengan orang atau gedung terdekat\nB: mode bangun\nTAB: rekrut dan kelola\nQ: aksi\nEsc: tutup panel atau jeda" },
        { "Uang dan Manusia", "Mahasiswa butuh bangku di Kelas. Dosen dan staf butuh Ruang Dosen (atau Kantor Rektor).\n\nKantor Rektor punya jadwal gaji dan sumber uang lain." },
        { "Aura dan Eksposur", "Aksi kotor memberi banyak keuntungan, tapi Aura jadi gelap dan Kecurigaan naik. Investigator akan datang dan menaikkan Eksposur.\n\nSuap, usir, atau kubur buktinya." },
    };

    private int nomor;

    private void Start()
    {
        panel.SetActive(false);
        if (!Sandbox.Aktif && PlayerPrefs.GetInt(Kunci, 0) == 0) Buka();
    }

    public bool Terbuka => panel.activeSelf;

    public void Buka()
    {
        nomor = 0;
        panel.SetActive(true);
        Gambar();
    }

    public void Lanjut()
    {
        if (++nomor >= halaman.GetLength(0)) Tutup();
        else Gambar();
    }

    public void Tutup()
    {
        panel.SetActive(false);
        PlayerPrefs.SetInt(Kunci, 1);
        PlayerPrefs.Save();
    }

    private void Gambar()
    {
        int total = halaman.GetLength(0);
        textJudul.text = $"{halaman[nomor, 0]}  ({nomor + 1}/{total})";
        textIsi.text = halaman[nomor, 1];
        textTombol.text = nomor == total - 1 ? "Mulai" : "Lanjut";
    }
}
