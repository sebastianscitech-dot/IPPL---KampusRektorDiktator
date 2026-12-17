using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel pengatur di mode Sandbox, dibuat lewat kode. Bisa digeser, boleh terbuka bersama menu lain,
// dan tidak menghentikan waktu.
public class SandboxUI : MonoBehaviour
{
    private const float Lebar = 760f, TinggiBaris = 48f;
    private static readonly Color WarnaTombol = new Color(0.23f, 0.26f, 0.38f);

    private RectTransform panel;
    private int baris;
    private float x;
    private int eventKe;
    private readonly List<Action> segarkan = new List<Action>();

    private static GameManager Gm => GameManager.Instance;
    private static ResourceManager Uang => ResourceManager.Instance;

    private void Start()
    {
        if (!Sandbox.Aktif) return;
        Invoke(nameof(IsiUang), 0.1f); // Setelah ResourceManager.Start
        Susun();
    }

    private void IsiUang() => Uang.SetData(Sandbox.UangTakTerbatas, Uang.HumanCount);

    private void Update()
    {
        if (panel == null || !panel.gameObject.activeSelf) return;
        foreach (var s in segarkan) s();
    }

    private void Susun()
    {
        Button buka = Tombol(transform, "Sandbox", new Vector2(100f, -10f), new Vector2(180f, 78f));
        buka.onClick.AddListener(() => panel.gameObject.SetActive(!panel.gameObject.activeSelf));
        buka.transform.SetSiblingIndex(1);

        panel = Kotak(transform, "PanelSandbox", new Vector2(590f, -10f), new Vector2(Lebar, 12f * TinggiBaris + 62f), new Color(0.07f, 0.08f, 0.12f, 0.96f));
        panel.SetSiblingIndex(2); // Di bawah popup event dan laporan

        RectTransform judul = Kotak(panel, "Judul", Vector2.zero, new Vector2(Lebar, 46f), new Color(0.15f, 0.17f, 0.26f));
        Teks(judul, "SANDBOX (tarik di sini untuk menggeser)", 22f, new Vector2(Lebar, 46f));
        judul.gameObject.AddComponent<PenggeserPanel>().sasaran = panel;
        Tombol(judul, "X", new Vector2(Lebar - 46f, -4f), new Vector2(40f, 38f)).onClick.AddListener(() => panel.gameObject.SetActive(false));

        Baris("Uang");
        TMP_InputField uang = Isian(130f, "1000");
        Aksi("Set", 70f, () => AturUang(Angka(uang)));
        Aksi("-100", 80f, () => AturUang(Uang.Money - 100));
        Aksi("+100", 80f, () => AturUang(Uang.Money + 100));
        Berubah(Aksi("", 180f, () => { Sandbox.TakTerbatas = !Sandbox.TakTerbatas; if (Sandbox.TakTerbatas) IsiUang(); }),
            () => Sandbox.TakTerbatas ? "Tak terbatas: ya" : "Tak terbatas: tidak");

        Baris("Mahasiswa");
        TMP_InputField jumlah = Isian(130f, "10");
        Aksi("Tambah", 130f, () => TambahMahasiswa(Angka(jumlah)));
        Aksi("Kurang", 130f, () => KurangMahasiswa(Angka(jumlah)));

        Baris("Dosen");
        Aksi("Tambah acak", 200f, TambahDosen);
        Aksi("Kurang satu", 200f, KurangDosen);

        Baris("Staf");
        Aksi("Tambah acak", 200f, TambahStaf);
        Aksi("Kurang satu", 200f, KurangStaf);

        Baris("Homeless");
        Aksi("Tambah", 200f, () => Instantiate(AksiTambahan.Instance.homelessPrefab, TitikAcak(), Quaternion.identity));
        Aksi("Kurang satu", 200f, () => Buang(FindAnyObjectByType<HomelessAI>(FindObjectsInactive.Exclude)));

        Baris("Aura");
        TMP_InputField aura = Isian(130f, "0");
        Aksi("Set", 70f, () => AturAura(Angka(aura)));
        Aksi("-10", 80f, () => AuraManager.Instance.AddAura(-10f));
        Aksi("+10", 80f, () => AuraManager.Instance.AddAura(10f));

        Baris("Event");
        Aksi("<", 50f, () => eventKe--);
        Button nama = Aksi("", 370f, null);
        Berubah(nama, () => { GameEvent e = Terpilih(); return e == null ? "-" : $"{e.eventTitle} ({e.jalur})"; });
        Aksi(">", 50f, () => eventKe++);
        Aksi("Picu", 90f, () => Gm.PicuEvent(Terpilih()));

        Baris("");
        Aksi("Picu event acak", 250f, () => Gm.PicuEvent());

        Baris("Investigator");
        Berubah(Aksi("", 180f, ToggleInvestigator), () => Sandbox.TanpaInvestigator ? "Status: MATI" : "Status: nyala");
        Aksi("Spawn", 120f, () => { Sandbox.TanpaInvestigator = false; WorldDirectorAI.Instance.SpawnInvestigator(); });
        Aksi("Hapus satu", 150f, () => Buang(FindAnyObjectByType<InvestigatorAI>(FindObjectsInactive.Exclude)));

        Baris("Hari");
        TMP_InputField hari = Isian(130f, "1");
        Aksi("Set hari", 130f, () => Gm.SetHari(Angka(hari)));

        Baris("Fase");
        foreach (GameManager.GamePhase f in Enum.GetValues(typeof(GameManager.GamePhase)))
        {
            GameManager.GamePhase fase = f;
            Aksi(fase == GameManager.GamePhase.Starting ? "Persiapan" : fase.ToString(), 140f, () => Gm.LompatKe(fase));
        }

        Baris("Game over");
        Berubah(Aksi("", 250f, () => Sandbox.BisaKalah = !Sandbox.BisaKalah), () => Sandbox.BisaKalah ? "Aktif (bisa kalah)" : "Dimatikan");

        panel.gameObject.SetActive(false);
    }

    // ---------- Aksi ----------
    private static void AturUang(int nilai)
    {
        Sandbox.TakTerbatas = false; // Supaya angka yang diatur benar-benar terpakai
        Uang.SetData(nilai, Uang.HumanCount);
    }

    private static void AturAura(int nilai) =>
        AuraManager.Instance.AddAura(Mathf.Clamp(nilai, -100, 100) - AuraManager.Instance.Aura);

    private static Vector3 TitikAcak() => (Vector3)(UnityEngine.Random.insideUnitCircle * 3f) + new Vector3(0f, -4f, 0f);

    private static void TambahMahasiswa(int n)
    {
        n = Mathf.Clamp(n, 0, 1000);
        for (int i = 0; i < n; i++) Instantiate(Gm.studentPrefab, TitikAcak(), Quaternion.identity);
        Uang.AddHuman(n);
    }

    private static void KurangMahasiswa(int n)
    {
        var semua = FindObjectsByType<StudentAI>(FindObjectsInactive.Exclude);
        for (int i = 0; i < n && i < semua.Length; i++) semua[i].Hilang();
    }

    private static void TambahDosen()
    {
        var rm = RecruitmentManager.Instance;
        rm.PendingLecturers.Add(LecturerData.GenerateRandomLecturer(Gm.CurrentDay, false));
        rm.ProcessPendingHires();
    }

    private static void TambahStaf()
    {
        var rm = RecruitmentManager.Instance;
        rm.PendingStaff.Add(StaffData.GenerateRandomStaff(Gm.CurrentDay));
        rm.ProcessPendingHires();
    }

    private static void KurangDosen()
    {
        if (Buang(FindAnyObjectByType<LecturerAI>(FindObjectsInactive.Exclude))) Gm.lecturerCount--;
    }

    private static void KurangStaf()
    {
        if (Buang(FindAnyObjectByType<StaffAI>(FindObjectsInactive.Exclude))) Gm.staffCount--;
    }

    private static bool Buang(Component c)
    {
        if (c == null) return false;
        c.gameObject.SetActive(false);
        Destroy(c.gameObject);
        return true;
    }

    private void ToggleInvestigator()
    {
        Sandbox.TanpaInvestigator = !Sandbox.TanpaInvestigator;
        if (Sandbox.TanpaInvestigator)
            foreach (var i in FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude)) Buang(i);
    }

    private GameEvent Terpilih()
    {
        var semua = WorldDirectorAI.Instance.SemuaEvent;
        if (semua.Count == 0) return null;
        eventKe = (eventKe % semua.Count + semua.Count) % semua.Count;
        return semua[eventKe];
    }

    // ---------- Pembuat UI ----------
    private static int Angka(TMP_InputField f) => int.TryParse(f.text, out int n) ? n : 0;

    private void Baris(string label)
    {
        x = 16f;
        float y = -54f - baris++ * TinggiBaris;
        TextMeshProUGUI t = Teks(panel, label, 22f, new Vector2(150f, 42f));
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, y);
        t.alignment = TextAlignmentOptions.MidlineLeft;
        x += 150f;
    }

    private Vector2 Tempat(float lebar)
    {
        var p = new Vector2(x, -54f - (baris - 1) * TinggiBaris);
        x += lebar + 8f;
        return p;
    }

    private Button Aksi(string label, float lebar, Action klik)
    {
        Button b = Tombol(panel, label, Tempat(lebar), new Vector2(lebar, 42f));
        if (klik != null) b.onClick.AddListener(() => klik());
        return b;
    }

    private void Berubah(Button b, Func<string> isi)
    {
        TMP_Text t = b.GetComponentInChildren<TMP_Text>();
        segarkan.Add(() => t.text = isi());
    }

    private TMP_InputField Isian(float lebar, string awal)
    {
        RectTransform kotak = Kotak(panel, "Isian", Tempat(lebar), new Vector2(lebar, 42f), new Color(0.9f, 0.9f, 0.92f));
        var area = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        area.SetParent(kotak, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.sizeDelta = new Vector2(-12f, -4f);

        TextMeshProUGUI teks = Teks(area, "", 22f, Vector2.zero);
        teks.rectTransform.anchorMin = Vector2.zero;
        teks.rectTransform.anchorMax = Vector2.one;
        teks.color = Color.black;

        kotak.gameObject.SetActive(false); // TMP_InputField butuh komponennya lengkap sebelum aktif
        var f = kotak.gameObject.AddComponent<TMP_InputField>();
        f.textViewport = area;
        f.textComponent = teks;
        f.contentType = TMP_InputField.ContentType.IntegerNumber;
        kotak.gameObject.SetActive(true);
        f.text = awal;
        return f;
    }

    private static RectTransform Kotak(Transform induk, string nama, Vector2 posisi, Vector2 ukuran, Color warna)
    {
        var r = new GameObject(nama, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        r.gameObject.layer = 5; // UI
        r.SetParent(induk, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = posisi;
        r.sizeDelta = ukuran;
        r.GetComponent<Image>().color = warna;
        return r;
    }

    private static TextMeshProUGUI Teks(Transform induk, string isi, float ukuran, Vector2 besar)
    {
        var t = new GameObject("Teks", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.gameObject.layer = 5;
        t.rectTransform.SetParent(induk, false);
        t.rectTransform.sizeDelta = besar;
        t.text = isi;
        t.fontSize = ukuran;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    private static Button Tombol(Transform induk, string label, Vector2 posisi, Vector2 ukuran)
    {
        RectTransform r = Kotak(induk, "Tombol", posisi, ukuran, WarnaTombol);
        Button b = r.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = Teks(r, label, 22f, ukuran);
        t.enableAutoSizing = true;
        t.fontSizeMin = 14f;
        t.fontSizeMax = 22f;
        t.margin = new Vector4(4f, 0f, 4f, 0f);
        return b;
    }
}

// Menggeser panel dengan menarik judulnya
public class PenggeserPanel : MonoBehaviour, IDragHandler
{
    public RectTransform sasaran;

    public void OnDrag(PointerEventData e) =>
        sasaran.anchoredPosition += e.delta / GetComponentInParent<Canvas>().scaleFactor;
}
