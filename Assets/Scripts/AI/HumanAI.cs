using System.Collections.Generic;
using UnityEngine;

// Induk semua penghuni kampus: pilih tujuan, jalan ke sana, tunggu, ulangi
public abstract class HumanAI : MonoBehaviour
{
    [SerializeField] protected float moveSpeed = 2f;

    [HideInInspector] public int hariMenginap; // Dipaksa menginap pada hari ini
    [HideInInspector] public int hariBonus;    // Terakhir diberi bonus
    [HideInInspector] public int menginapSampai; // Menginap sendiri (karena event) sampai malam hari ini

    private List<Vector2> jalur;
    private int langkah;
    private float tunggu;
    private GameManager.GamePhase faseTerakhir;
    private Rigidbody2D rb;

    private SpriteRenderer gambar;
    private float alfa = 1f;
    public bool DiLuar => alfa <= 0f; // Sudah meninggalkan kampus

    // Menginap (dipaksa atau karena event): tetap di kampus malam itu sampai Persiapan berikutnya
    public bool Menetap
    {
        get
        {
            GameManager gm = GameManager.Instance;
            int malam = gm.CurrentPhase == GameManager.GamePhase.Starting ? gm.CurrentDay - 1 : gm.CurrentDay;
            return (hariMenginap > 0 && hariMenginap == malam) || (menginapSampai > 0 && malam <= menginapSampai)
                || (hariMenginap > 0 && hariMenginap == gm.CurrentDay);
        }
    }

    protected virtual bool Pulang(GameManager.GamePhase fase) =>
        (fase == GameManager.GamePhase.Starting || fase == GameManager.GamePhase.Malam) && !Menetap;

    // Orang baru: muncul pelan-pelan sambil masuk dari selatan
    public void DatangDariSelatan()
    {
        transform.position = new Vector3(-1.5f + Random.Range(-2f, 2f), -11f, transform.position.z); // Dari jalan masuk selatan
        alfa = 0f;
    }

    protected float Alfa => alfa;

    protected virtual void LateUpdate()
    {
        if (gambar == null) return;
        Color warna = gambar.color;
        warna.a = alfa;
        gambar.color = warna;
        gambar.enabled = alfa > 0f;
    }

    protected virtual void Awake()
    {
        gambar = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        tunggu = Random.Range(0f, 1.5f); // Supaya tidak memutuskan serentak
    }

    protected virtual bool Diam => false;
    protected abstract Vector2 PilihTujuan(GameManager.GamePhase fase);

    // Antrean pathfinding: paling banyak sekian orang menghitung rute per frame
    private const int JalurPerFrame = 4;
    private static int frameAntrean, terpakai;

    private static bool AmbilGiliran()
    {
        if (frameAntrean != Time.frameCount)
        {
            frameAntrean = Time.frameCount;
            terpakai = 0;
        }
        return terpakai++ < JalurPerFrame;
    }

    protected virtual void Update()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsEventActive || gm.IsGameOver) return;
        if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode) return;

        // Malam dan Persiapan: jalan ke selatan lalu menghilang
        if (Pulang(gm.CurrentPhase))
        {
            if (alfa > 0f) transform.position += Vector3.down * (moveSpeed * 1.5f * Time.deltaTime);
            alfa = Mathf.MoveTowards(alfa, 0f, Time.deltaTime / 4f);
            jalur = null;
            faseTerakhir = gm.CurrentPhase;
            tunggu = 0f;
            return;
        }
        alfa = Mathf.MoveTowards(alfa, 1f, Time.deltaTime / 2.5f);
        if (Diam) return;

        // Ganti fase = ganti kegiatan
        if (gm.CurrentPhase != faseTerakhir)
        {
            faseTerakhir = gm.CurrentPhase;
            jalur = null;
            tunggu = Random.Range(0f, 1f);
        }

        if (jalur == null)
        {
            tunggu -= Time.deltaTime;
            if (tunggu > 0f || !AmbilGiliran()) return;
            jalur = Pathfinder.Cari(transform.position, PilihTujuan(gm.CurrentPhase));
            langkah = 0;
        }

        Vector2 posisi = Vector2.MoveTowards(transform.position, jalur[langkah], moveSpeed * (PetaKampus.AdaJalan(transform.position) ? 1.5f : 1f) * Time.deltaTime);
        transform.position = new Vector3(posisi.x, posisi.y, transform.position.z);

        if ((posisi - jalur[langkah]).sqrMagnitude < 0.01f && ++langkah >= jalur.Count)
        {
            jalur = null;
            tunggu = Random.Range(2f, 5f);
        }
    }

    // Titik acak di dalam salah satu gedung bertipe itu (urutan tipe = prioritas)
    protected Vector2 DiGedung(params BuildingType[] tipe)
    {
        foreach (var t in tipe)
        {
            var cocok = Building.Semua.FindAll(b => b.data != null && b.data.type == t);
            if (cocok.Count > 0) return DiDalam(cocok[Random.Range(0, cocok.Count)]);
        }
        return Sekitar();
    }

    protected static Vector2 DiDalam(Building b) =>
        (Vector2)b.transform.position + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.7f, 0.7f));

    protected Vector2 Sekitar()
    {
        Vector2 p = (Vector2)transform.position + new Vector2(Random.Range(-3f, 3f), Random.Range(-3f, 3f));
        return PetaKampus.BisaLewat(p) ? p : (Vector2)transform.position;
    }
}
