using UnityEngine;

public class InvestigatorAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    private const float JarakKetahuan = 3.5f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Transform rektor;
    private bool terdaftar = false;
    private float alfa = 1f;

    private Vector2 tujuan;
    private bool adaTujuan;
    private float sisaSembunyi; // > 0 = sedang bersembunyi di tempatnya

    public bool Bersembunyi => sisaSembunyi > 0f;

    public void MunculPelan() => alfa = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        RektorController r = FindAnyObjectByType<RektorController>();
        if (r != null) rektor = r.transform;

        // Saat muncul, dia langsung mendaftar ke ExposureManager
        if (ExposureManager.Instance != null)
        {
            ExposureManager.Instance.RegisterInvestigator();
            terdaftar = true;
        }
    }

    private bool RektorDekat => rektor != null && Vector2.Distance(rektor.position, transform.position) < JarakKetahuan;

    // Tempat sembunyi: di balik salah satu gedung, sejauh mungkin dari Rektor
    private Vector2 TempatSembunyi()
    {
        Vector2 terbaik = Vector2.zero;
        float nilai = -1f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = new Vector2(Random.Range(-10f, 10f), Random.Range(-6f, 6f));
            if (Building.Semua.Count > 0)
            {
                Building b = Building.Semua[Random.Range(0, Building.Semua.Count)];
                if (b.data != null)
                    p = (Vector2)b.transform.position + new Vector2(Random.Range(-0.4f, 0.4f) * b.data.size.x, b.data.size.y * 0.5f);
            }
            if (!PetaKampus.BisaLewat(p)) continue;

            float jarak = rektor != null ? Vector2.Distance(p, rektor.position) : 0f;
            if (jarak > nilai) { nilai = jarak; terbaik = p; }
        }
        return terbaik;
    }

    private void FixedUpdate()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsEventActive || gm.IsPaused || gm.IsGameOver))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (Bersembunyi)
        {
            rb.linearVelocity = Vector2.zero;
            sisaSembunyi -= Time.fixedDeltaTime;
            if (RektorDekat) { sisaSembunyi = 0f; adaTujuan = false; } // Ketahuan: kabur
            return;
        }

        if (!adaTujuan)
        {
            tujuan = TempatSembunyi();
            adaTujuan = true;
        }

        Vector2 sisa = tujuan - (Vector2)transform.position;
        if (sisa.magnitude < 0.2f)
        {
            rb.linearVelocity = Vector2.zero;
            sisaSembunyi = Random.Range(7f, 12f);
            adaTujuan = false;
            return;
        }
        rb.linearVelocity = sisa.normalized * (moveSpeed * (RektorDekat ? 1.5f : 0.8f));
    }

    private void LateUpdate()
    {
        if (sr == null) return;

        // Saat sembunyi hampir tak terlihat, sesekali mengintip
        float target = !Bersembunyi || RektorDekat ? 1f : sisaSembunyi % 4f < 1f ? 0.65f : 0.2f;
        alfa = Mathf.MoveTowards(alfa, target, Time.deltaTime / (alfa < target ? 1.2f : 0.8f));
        Color warna = sr.color;
        warna.a = alfa;
        sr.color = warna;
        sr.sortingOrder = Bersembunyi ? -6 : 0; // -6 = di balik gedung
    }

    // Fungsi ini dipanggil saat investigator dihapus/diusir
    private void OnDestroy()
    {
        // Hanya yang sempat terdaftar yang boleh mengurangi hitungan
        if (terdaftar && ExposureManager.Instance != null)
        {
            ExposureManager.Instance.UnregisterInvestigator();
        }
    }
}