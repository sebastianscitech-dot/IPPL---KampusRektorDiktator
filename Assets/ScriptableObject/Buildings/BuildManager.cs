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

    public BuildingData Dipilih { get; private set; }   // Jenis yang mau dibangun
    public Building Terpilih { get; private set; }      // Gedung yang sedang diklik
    public bool SedangPindah { get; private set; }
    public string Pesan { get; private set; } = "";

    private SpriteRenderer bayangan;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsEventActive || GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused))
        {
            SembunyikanBayangan();
            return;
        }

        if (Keyboard.current.bKey.wasPressedThisFrame) SetBuildMode(!isBuildMode);

        if (!isBuildMode) return;

        Vector2 pos = PosisiMouse();
        GambarBayangan(pos);

        if (Mouse.current.rightButton.wasPressedThisFrame) Batal();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;
            Klik(pos);
        }
    }

    public void SetBuildMode(bool aktif)
    {
        isBuildMode = aktif;
        Batal();
        if (!aktif) SembunyikanBayangan();
        OnBuildModeToggled?.Invoke(isBuildMode);
        Debug.Log($"Build Mode: {(isBuildMode ? "AKTIF" : "MATI")}");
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

    public void Pilih(int index)
    {
        Dipilih = jenis[index];
        Terpilih = null;
        SedangPindah = false;
        Lapor($"Klik peta untuk membangun {Dipilih.buildingName}");
    }

    public void Batal()
    {
        Dipilih = null;
        Terpilih = null;
        SedangPindah = false;
        Lapor("");
    }

    // Bangun dan upgrade hanya saat fase Starting
    private bool BolehBangun()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.CurrentPhase == GameManager.GamePhase.Starting) return true;
        Lapor("Membangun dan upgrade hanya bisa di fase Starting");
        return false;
    }

    // Pindah dan hancurkan tidak boleh saat Siang
    private bool BolehBongkar()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.CurrentPhase != GameManager.GamePhase.Siang) return true;
        Lapor("Gedung tidak bisa dipindah atau dihancurkan saat Siang");
        return false;
    }

    // Harga sesudah diskon dari Pekerja
    public static int Harga(int dasar) => Mathf.RoundToInt(dasar * (1f - StaffAI.DiskonBangun));

    public bool Bangun(BuildingData data, Vector2 pos)
    {
        if (!BolehBangun()) return false;
        if (!Building.Kosong(pos, data.size)) { Lapor("Tempat itu sudah terisi"); return false; }
        if (!ResourceManager.Instance.SpendMoney(Harga(data.cost))) { Lapor("Uang tidak cukup"); return false; }

        Taruh(data, pos, 1, false);
        Lapor($"{data.buildingName} dibangun");
        return true;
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
        if (Terpilih == null || !BolehBangun()) return;
        if (Terpilih.level >= Building.LevelMaks) { Lapor("Sudah level maksimal"); return; }
        if (!ResourceManager.Instance.SpendMoney(Harga(Terpilih.BiayaUpgrade))) { Lapor("Uang tidak cukup"); return; }

        Terpilih.level++;
        Terpilih.Terapkan();
        Lapor($"{Terpilih.data.buildingName} naik ke level {Terpilih.level}");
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
        if (!Building.Kosong(pos, Terpilih.data.size, Terpilih)) { Lapor("Tempat itu sudah terisi"); return false; }

        Terpilih.transform.position = new Vector3(pos.x, pos.y, 0f);
        SedangPindah = false;
        Lapor("Gedung dipindahkan");
        return true;
    }

    public void Hancurkan()
    {
        if (Terpilih == null || !BolehBongkar()) return;
        if (Terpilih.data.type == BuildingType.KantorRektor) { Lapor("Kantor Rektor tidak bisa dihancurkan"); return; }

        int kembali = Terpilih.data.cost / 2;
        ResourceManager.Instance.AddMoney(kembali);
        Terpilih.gameObject.SetActive(false); // Langsung keluar dari daftar gedung
        Destroy(Terpilih.gameObject);
        Terpilih = null;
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
        if (data == null) { SembunyikanBayangan(); return; }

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
        bayangan.transform.localScale = new Vector3(data.size.x, data.size.y, 1f);
        bool bisa = Building.Kosong(pos, data.size, SedangPindah ? Terpilih : null);
        bayangan.color = bisa ? new Color(0f, 1f, 0f, 0.4f) : new Color(1f, 0f, 0f, 0.4f);
    }

    private void SembunyikanBayangan()
    {
        if (bayangan != null) bayangan.gameObject.SetActive(false);
    }
}
