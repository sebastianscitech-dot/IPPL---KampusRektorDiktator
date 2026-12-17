using UnityEngine;
using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BuildManager : MonoBehaviour
{
    public static BuildManager Instance { get; private set; }

    public event Action<bool> OnBuildModeToggled;
    public event Action OnBerubah; // UI perlu digambar ulang

    [Header("Data")]
    [SerializeField] public GameObject buildingPrefab;
    public BuildingData[] jenis; // Semua jenis gedung

    [Header("Build Mode")]
    public bool isBuildMode = false;

    [HideInInspector] public int tingkatBuka; // Berapa gedung di Aturan.UrutanBuka yang sudah terbuka

    public BuildingData Dipilih { get; private set; }   // Jenis yang mau dibangun
    public Building Terpilih { get; private set; }      // Gedung yang sedang diklik
    public bool SedangPindah { get; private set; }
    public bool ModeJalan { get; private set; }
    private bool hapusJalan;
    private Vector2Int petakTerakhir;
    public string Pesan { get; private set; } = "";

    private SpriteRenderer bayangan;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public bool Terbuka(BuildingType tipe)
    {
        if (Sandbox.Aktif || tipe == BuildingType.Kelas || tipe == BuildingType.RuangDosen) return true;
        if (tipe == BuildingType.RuangBawahTanah)
            return AuraManager.Instance != null && AuraManager.Instance.Category == AuraManager.AuraCategory.Gelap;
        for (int i = 0; i < tingkatBuka && i < Aturan.UrutanBuka.Length; i++)
            if (Aturan.UrutanBuka[i].tipe == tipe) return true;
        return false;
    }

    public void CekBuka()
    {
        ResourceManager r = ResourceManager.Instance;
        if (r == null || Sandbox.Aktif) return;
        int baru = Aturan.TingkatBuka(tingkatBuka, r.Money, r.HumanCount);
        if (baru == tingkatBuka) return;

        for (int i = tingkatBuka; i < baru; i++)
        {
            string nama = Cari(Aturan.UrutanBuka[i].tipe).buildingName;
            if (LaporanHarianUI.Instance != null) LaporanHarianUI.Instance.Catat($"Gedung baru terbuka: {nama}");
            Notifikasi.Kirim($"Bangunan baru terbuka: {nama}!");
        }
        tingkatBuka = baru;
        OnBerubah?.Invoke();
    }

    private void Update()
    {
        CekBuka();

        if (GameManager.Instance != null && (GameManager.Instance.IsEventActive || GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused))
        {
            SembunyikanBayangan();
            return;
        }

        if (Konfirmasi.Terbuka) return;

        if (Keyboard.current.bKey.wasPressedThisFrame) SetBuildMode(!isBuildMode);

        if (!isBuildMode) return;

        Vector2 pos = PosisiMouse();
        GambarBayangan(pos);

        if (Mouse.current.rightButton.wasPressedThisFrame) Batal();

        if (ModeJalan) { CatJalan(Vector2Int.RoundToInt(pos)); return; }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;
            Klik(pos);
        }
    }

    // Tombol [B] di HUD
    public void ToggleMode()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsEventActive || gm.IsGameOver || gm.IsPaused)) return;
        SetBuildMode(!isBuildMode);
    }

    public void SetBuildMode(bool aktif)
    {
        if (aktif && !isBuildMode && !KunciTab.Bebas) return; // Tab lain masih terbuka
        isBuildMode = aktif;
        TampilkanGrid(aktif);
        Batal();
        if (!aktif) SembunyikanBayangan();
        OnBuildModeToggled?.Invoke(isBuildMode);
        Debug.Log($"Build Mode: {(isBuildMode ? "AKTIF" : "MATI")}");
    }

    private SpriteRenderer grid;

    // Garis petak di seluruh lahan selama mode bangun
    private void TampilkanGrid(bool tampil)
    {
        if (grid == null)
        {
            if (!tampil) return;
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var warna = new Color32[n * n];
            for (int i = 0; i < n; i++) warna[i] = warna[i * n] = new Color32(255, 255, 255, 60);
            t.SetPixels32(warna);
            t.Apply();

            Rect k = PetaKampus.Kotak;
            Vector2 min = new Vector2(Mathf.Floor(k.xMin), Mathf.Floor(k.yMin)), maks = new Vector2(Mathf.Ceil(k.xMax), Mathf.Ceil(k.yMax));
            grid = new GameObject("GridBangun").AddComponent<SpriteRenderer>();
            grid.sprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            grid.drawMode = SpriteDrawMode.Tiled;
            grid.size = maks - min;
            grid.transform.position = (min + maks) * 0.5f;
            grid.sortingOrder = -10; // Di atas tanah, di bawah gedung
        }
        grid.gameObject.SetActive(tampil);
    }

    private Vector2 PosisiMouse()
    {
        Vector3 p = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        return new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)); // Snap ke grid 1x1
    }

    private void Klik(Vector2 pos)
    {
        if (SedangPindah) { PindahKe(pos); return; }

        foreach (var b in Building.Semua)
        {
            if (b.data == null) continue;
            Vector2 d = (Vector2)b.transform.position - pos;
            if (Mathf.Abs(d.x) < b.data.size.x * 0.5f && Mathf.Abs(d.y) < b.data.size.y * 0.5f)
            {
                Terpilih = b;
                Dipilih = null;
                Lapor("");
                return;
            }
        }

        if (Dipilih != null) Bangun(Dipilih, pos);
        else { Terpilih = null; Lapor(""); }
    }

    public void PilihJalan()
    {
        Batal();
        ModeJalan = true;
        Lapor($"Jalan {GameManager.Harga(Aturan.BiayaJalan)} per petak. Klik lalu tarik. Mulai dari jalan buatanmu untuk menghapus.");
    }

    // Tahan klik kiri untuk mengecat jalan; petak di antara dua posisi kursor ikut terisi
    private void CatJalan(Vector2Int petak)
    {
        if (!Mouse.current.leftButton.isPressed || EventSystem.current.IsPointerOverGameObject()) return;
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            hapusJalan = PetaKampus.AdaJalanBangun(petak);
            petakTerakhir = petak;
        }
        Vector2Int dari = petakTerakhir;
        petakTerakhir = petak;
        int langkah = Mathf.Max(1, Mathf.Max(Mathf.Abs(petak.x - dari.x), Mathf.Abs(petak.y - dari.y)));
        for (int i = 0; i <= langkah; i++)
            UbahJalan(Vector2Int.RoundToInt(Vector2.Lerp(dari, petak, i / (float)langkah)), hapusJalan);
    }

    public void UbahJalan(Vector2Int petak, bool hapus)
    {
        if (hapus)
        {
            if (BolehBongkar()) PetaKampus.Instance.HapusJalan(petak);
            return;
        }
        if (!PetaKampus.BisaDibuatJalan(petak) || !BolehBangun()) return;
        if (!ResourceManager.Instance.SpendMoney(GameManager.Harga(Aturan.BiayaJalan))) { Lapor("Uang tidak cukup"); return; }
        PetaKampus.Instance.TambahJalan(petak);
    }

    public void Pilih(int index)
    {
        if (!Terbuka(jenis[index].type)) { Lapor("Gedung ini belum terbuka"); return; }
        ModeJalan = false;
        Dipilih = jenis[index];
        Terpilih = null;
        SedangPindah = false;
        Lapor($"Klik peta untuk membangun {Dipilih.buildingName}");
    }

    public void Batal()
    {
        ModeJalan = false;
        Dipilih = null;
        Terpilih = null;
        SedangPindah = false;
        Lapor("");
    }

    // Malam waktunya istirahat: tidak ada pembangunan
    public bool BolehBangun()
    {
        GameManager gm = GameManager.Instance;
        if (Sandbox.Aktif || gm == null || gm.CurrentPhase != GameManager.GamePhase.Malam) return true;
        Lapor("Tidak bisa membangun atau upgrade saat Malam");
        return false;
    }

    // Pindah dan hancurkan tidak boleh saat Siang
    private bool BolehBongkar()
    {
        GameManager gm = GameManager.Instance;
        if (Sandbox.Aktif || gm == null || gm.CurrentPhase != GameManager.GamePhase.Siang) return true;
        Lapor("Gedung tidak bisa dipindah atau dihancurkan saat Siang");
        return false;
    }

    // Harga sesudah diskon dari Pekerja
    public static int Harga(int dasar) => GameManager.Harga(Mathf.RoundToInt(dasar * (1f - StaffAI.DiskonBangun)));

    public bool Bangun(BuildingData data, Vector2 pos)
    {
        if (!BolehBangun()) return false;
        if (!Building.Kosong(pos, data.size)) { Lapor("Tidak bisa di situ: terisi, jalan, rawa, atau luar lahan"); return false; }
        if (!ResourceManager.Instance.SpendMoney(Harga(data.cost))) { Lapor("Uang tidak cukup"); return false; }

        Building b = Taruh(data, pos, 1, false);
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.CurrentPhase == GameManager.GamePhase.Starting && !Sandbox.Aktif)
        {
            b.konstruksi = true;
            b.Terapkan();
            Lapor($"{data.buildingName} mulai dibangun, jadi saat Pagi");
            return true;
        }

        int denda = gm == null || gm.CurrentPhase == GameManager.GamePhase.Starting ? 0 : Aturan.DendaBangunDekat(MahasiswaDekat(b));
        if (denda > 0) AuraManager.Instance.AddAura(-denda);
        Lapor(denda > 0 ? $"{data.buildingName} dibangun. Mahasiswa terganggu: Aura -{denda}" : $"{data.buildingName} dibangun");
        return true;
    }

    private static int MahasiswaDekat(Building b)
    {
        Vector2 q = b.transform.position;
        int n = 0;
        foreach (var m in FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude))
        {
            Vector2 p = m.transform.position;
            if (m.DiLuar) continue;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - q.x) - b.data.size.x * 0.5f);
            float dy = Mathf.Max(0f, Mathf.Abs(p.y - q.y) - b.data.size.y * 0.5f);
            if (new Vector2(dx, dy).magnitude <= 2f) n++;
        }
        return n;
    }

    // Memunculkan gedung tanpa biaya (dipakai juga oleh SaveSystem)
    public Building Taruh(BuildingData data, Vector2 pos, int level, bool awal)
    {
        Building b = Instantiate(buildingPrefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity).GetComponent<Building>();
        b.data = data;
        b.level = Mathf.Clamp(level, 1, Building.LevelMaks);
        b.awal = awal;
        b.Terapkan();
        return b;
    }

    public BuildingData Cari(BuildingType tipe) => Array.Find(jenis, d => d.type == tipe);

    public void Upgrade()
    {
        if (Terpilih != null) UpgradeGedung(Terpilih);
    }

    public void UpgradeGedung(Building g)
    {
        if (!BolehBangun()) return;
        if (g.level >= Building.LevelMaks) { Lapor("Sudah level maksimal"); return; }
        if (!ResourceManager.Instance.SpendMoney(Harga(g.BiayaUpgrade))) { Lapor("Uang tidak cukup"); return; }

        g.level++;
        g.Terapkan();
        Lapor($"{g.data.buildingName} naik ke level {g.level}");
    }

    public void Pindah()
    {
        if (Terpilih == null || !BolehBongkar()) return;
        SedangPindah = true;
        Lapor("Klik lokasi baru (klik kanan untuk batal)");
    }

    public bool PindahKe(Vector2 pos)
    {
        if (Terpilih == null || !BolehBongkar()) return false;
        if (!Building.Kosong(pos, Terpilih.data.size, Terpilih)) { Lapor("Tidak bisa di situ: terisi, jalan, rawa, atau luar lahan"); return false; }

        Terpilih.transform.position = new Vector3(pos.x, pos.y, 0f);
        SedangPindah = false;
        Lapor("Gedung dipindahkan");
        return true;
    }

    public void Hancurkan()
    {
        if (Terpilih != null) HancurkanGedung(Terpilih);
    }

    public void HancurkanGedung(Building g, Action sesudah = null)
    {
        if (!BolehBongkar()) return;
        if (g.data.type == BuildingType.KantorRektor && !Sandbox.Aktif) { Lapor("Kantor Rektor tidak bisa dihancurkan"); return; }

        int kembali = g.data.cost / 2;
        Konfirmasi.Tampil($"Hancurkan {g.data.buildingName}?\nUang kembali {kembali}.", "Hancurkan", () =>
        {
            if (g == null || !BolehBongkar()) return;
            Robohkan(g, kembali);
            sesudah?.Invoke();
        });
    }

    private void Robohkan(Building g, int kembali)
    {
        ResourceManager.Instance.AddMoney(kembali, false);
        g.gameObject.SetActive(false); // Langsung keluar dari daftar gedung
        Destroy(g.gameObject);
        if (Terpilih == g) Terpilih = null;
        SedangPindah = false;
        Lapor($"Gedung dihancurkan, uang kembali {kembali}");
    }

    private void Lapor(string pesan)
    {
        Pesan = pesan;
        OnBerubah?.Invoke();
    }

    // Kotak transparan: hijau = bisa ditaruh, merah = terisi
    private void GambarBayangan(Vector2 pos)
    {
        BuildingData data = SedangPindah && Terpilih != null ? Terpilih.data : Dipilih;
        if (data == null && !ModeJalan) { SembunyikanBayangan(); return; }

        if (bayangan == null)
        {
            bayangan = new GameObject("BayanganGedung").AddComponent<SpriteRenderer>();
            SpriteRenderer asli = buildingPrefab.GetComponent<SpriteRenderer>();
            bayangan.sprite = asli.sprite;
            bayangan.sharedMaterial = asli.sharedMaterial;
            bayangan.sortingOrder = 10;
        }
        bayangan.gameObject.SetActive(true);
        bayangan.transform.position = pos;
        Vector2Int ukuran = ModeJalan ? Vector2Int.one : data.size;
        bayangan.transform.localScale = new Vector3(ukuran.x, ukuran.y, 1f);
        bool bisa = ModeJalan ? PetaKampus.BisaDibuatJalan(Vector2Int.RoundToInt(pos)) : Building.Kosong(pos, data.size, SedangPindah ? Terpilih : null);
        bayangan.color = bisa ? new Color(0f, 1f, 0f, 0.4f) : new Color(1f, 0f, 0f, 0.4f);
    }

    private void SembunyikanBayangan()
    {
        if (bayangan != null) bayangan.gameObject.SetActive(false);
    }
}
