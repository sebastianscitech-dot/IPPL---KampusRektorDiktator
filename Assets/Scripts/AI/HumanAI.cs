using System.Collections.Generic;
using UnityEngine;

// Induk semua penghuni kampus: pilih tujuan, jalan ke sana, tunggu, ulangi
public abstract class HumanAI : MonoBehaviour
{
    [SerializeField] protected float moveSpeed = 2f;

    [HideInInspector] public int hariMenginap; // Dipaksa menginap pada hari ini
    [HideInInspector] public int hariBonus;    // Terakhir diberi bonus

    private List<Vector2> jalur;
    private int langkah;
    private float tunggu;
    private GameManager.GamePhase faseTerakhir;
    private Rigidbody2D rb;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        tunggu = Random.Range(0f, 1.5f); // Supaya tidak memutuskan serentak
    }

    protected virtual bool Diam => false;
    protected abstract Vector2 PilihTujuan(GameManager.GamePhase fase);

    protected virtual void Update()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsEventActive || gm.IsGameOver || Diam) return;
        if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode) return;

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
            if (tunggu > 0f) return;
            jalur = Pathfinder.Cari(transform.position, PilihTujuan(gm.CurrentPhase));
            langkah = 0;
        }

        Vector2 posisi = Vector2.MoveTowards(transform.position, jalur[langkah], moveSpeed * Time.deltaTime);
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

    protected Vector2 Sekitar() =>
        (Vector2)transform.position + new Vector2(Random.Range(-3f, 3f), Random.Range(-3f, 3f));
}
