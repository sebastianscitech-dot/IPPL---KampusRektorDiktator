using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Keterangan singkat untuk semua tombol, muncul di dekat kursor.
// Satu pemasang untuk seluruh game, jadi tombol baru (termasuk buatan kode) ikut kebagian.
public class Tooltip : MonoBehaviour
{
    private const float Jeda = 0.35f;

    // Awal tulisan tombol atau nama objeknya -> keterangan. Yang lebih khusus ditaruh duluan.
    private static readonly string[,] daftar =
    {
        { "Pecat", "Keluarkan dari kampus. Tidak bisa dibatalkan." },
        { "Skors", "Mahasiswa pergi beberapa hari dan tidak membayar UKT." },
        { "Bonus", "Beri uang tambahan: kepatuhan atau loyalitas naik." },
        { "Paksa Menginap", "Tetap di kampus malam ini. Ia tidak senang." },
        { "Ganti Profesi", "Ubah tugas staf: Admin, Satpam, atau Pekerja." },
        { "Hapus Memori", "Aksi kotor. Loyalitas penuh kalau berhasil." },
        { "Kurung", "Aksi kotor. Dapat uang, kepatuhan turun." },
        { "Habisi", "Aksi kotor. Dosen mati dan bisa di-clone." },
        { "Bujuk", "Bayar supaya dosen berhenti mogok." },
        { "Korbankan", "Aksi kotor. Hanya saat Aura Gelap." },
        { "Jadikan Makhluk", "Aksi kotor. Makhluk penjaga mengusir Investigator." },
        { "Beri Bintang", "Lindungi dari pilihan acak." },
        { "Hapus Bintang", "Mahasiswa ini bisa terpilih acak lagi." },
        { "Beri Makan", "Biaya kecil, Aura naik." },
        { "Usir", "Suruh pergi dari kampus." },
        { "Suap", "Bayar Investigator supaya pergi." },
        { "Kubur Bukti", "Turunkan Eksposur dengan uang dan mahasiswa." },
        { "Dana Penelitian", "Uang dari dosen yang aktif, tiap 3 hari." },
        { "Jual Barang", "Uang cepat, Aura turun sedikit." },
        { "Pinjam", "Uang sekarang, harus dikembalikan lebih banyak." },
        { "Bayar Utang", "Lunasi pinjaman." },
        { "Bayar", "Lunasi uang suapan." },
        { "Ambil", "Uang suapan: harus kembali lebih banyak, Aura turun." },
        { "Sumbangan", "Pungut uang dari mahasiswa. Orang jadi kesal." },
        { "Traktir", "Aura naik, dosen lebih waras." },
        { "Keuangan", "Sumber uang lain." },
        { "Kelola Kampus", "Rekrut dan atur dosen serta staf." },
        { "Clone Dosen", "Hidupkan lagi dosen yang mati." },
        { "Gaji:", "Ganti jadwal bayar gaji: tiap 1, 3, atau 7 hari." },
        { "Upgrade", "Naikkan level gedung." },
        { "Hancurkan", "Robohkan gedung, sebagian uang kembali." },
        { "Pindah", "Pindahkan gedung ke tempat lain." },
        { "Beli Iklan", "Pilih paket iklan: mahasiswa datang lebih banyak." },
        { "BtnResume", "Kembali bermain." },
        { "BtnSave", "Simpan permainan ke salah satu slot." },
        { "BtnLoad", "Muat permainan dari slot." },
        { "BtnQuit", "Tutup game." },
        { "BtnKeluar", "Tutup game." },
        { "BtnMenuUtama", "Kembali ke menu utama." },
        { "BtnBantuan", "Buka tutorial lagi." },
        { "BtnPengaturan", "Volume suara dan ukuran layar." },
        { "Pengaturan", "Volume suara dan ukuran layar." },
        { "Kredit", "Alat dan aset yang dipakai." },
        { "Akun", "Masuk atau daftar untuk Mode Sandbox." },
        { "BtnMulai", "Mulai permainan baru." },
        { "BtnLanjutkan", "Muat permainan tersimpan." },
        { "BtnSandbox", "Mode bebas. Perlu dibeli." },
        { "BtnMainLagi", "Mulai lagi dari awal." },
        { "BtnBuild", "Mode bangun (B)." },
        { "BtnBangun", "Pilih, lalu klik peta untuk membangun." },
        { "BtnManage", "Rekrut dan kelola (Tab)." },
        { "BtnTabHireDosen", "Lihat pelamar dosen." },
        { "BtnTabHireStaff", "Lihat pelamar staf." },
        { "BtnTabManageDosen", "Lihat dosen yang bekerja." },
        { "BtnTabManageStaff", "Lihat staf yang bekerja." },
        { "BtnHire", "Rekrut pelamar yang dipilih." },
        { "BtnFire", "Pecat yang dipilih. Tidak bisa dibatalkan." },
        { "BtnAppease", "Bujuk dosen yang mogok." },
        { "BtnKurung", "Aksi kotor. Dapat uang, kepatuhan turun." },
        { "BtnOpenActions", "Panel aksi (Q)." },
        { "BtnNextPhase", "Lanjut ke fase berikutnya." },
        { "BtnAkhiriHari", "Tutup laporan dan mulai hari baru." },
        { "BtnKeliling", "Tutup laporan dan jalan-jalan dulu." },
        { "BtnLewati", "Lewati tutorial." },
        { "BtnLanjut", "Halaman berikutnya." },
        { "Kembali", "Ke menu sebelumnya." },
        { "Batal", "Tidak jadi." },
        { "Tutup", "Tutup jendela ini." },
        { "Slot", "Pilih slot ini." },
        { "II", "Jeda (Esc)." },
    };

    private GameObject kotak;
    private TextMeshProUGUI teks;
    private Button sumber;
    private float lama;
    private readonly List<RaycastResult> kena = new List<RaycastResult>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Pasang() => DontDestroyOnLoad(new GameObject("Tooltip").AddComponent<Tooltip>().gameObject);

    public static string Keterangan(string label, string nama)
    {
        foreach (string kunci in new[] { label, nama })
            for (int i = 0; i < daftar.GetLength(0); i++)
                if (kunci.StartsWith(daftar[i, 0], System.StringComparison.Ordinal)) return daftar[i, 1];
        return label.Length > 0 ? label : "Tutup.";
    }

    private void Awake()
    {
        var kanvas = gameObject.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 200;
        var skala = gameObject.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        RectTransform r = PilihSlot.Kotak(transform, "Kotak", Vector2.zero, new Vector2(420f, 80f), new Color(0.02f, 0.02f, 0.04f, 0.96f));
        r.GetComponent<Image>().raycastTarget = false;
        teks = PilihSlot.Teks(r, "", 22f);
        teks.rectTransform.sizeDelta = new Vector2(400f, 72f);
        kotak = r.gameObject;
        kotak.SetActive(false);
    }

    private void Update()
    {
        Button b = DiBawahKursor();
        if (b != sumber)
        {
            sumber = b;
            lama = 0f;
            kotak.SetActive(false);
        }
        if (b == null) return;

        lama += Time.unscaledDeltaTime;
        if (lama < Jeda) return;

        TMP_Text tulisan = b.GetComponentInChildren<TMP_Text>();
        teks.text = Keterangan(tulisan != null ? tulisan.text.Trim() : "", b.name.Trim());
        kotak.SetActive(true);

        // Di atas kursor, kecuali sudah dekat tepi atas
        Vector2 m = Mouse.current.position.ReadValue();
        float s = GetComponent<Canvas>().scaleFactor;
        var r = (RectTransform)kotak.transform;
        float x = Mathf.Clamp(m.x, 210f * s, Screen.width - 210f * s);
        float y = m.y + (m.y > Screen.height - 140f * s ? -70f : 70f) * s;
        r.position = new Vector3(x, y, 0f);
    }

    private Button DiBawahKursor()
    {
        if (EventSystem.current == null || Mouse.current == null) return null;
        kena.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() }, kena);
        return kena.Count > 0 ? kena[0].gameObject.GetComponentInParent<Button>() : null;
    }
}
