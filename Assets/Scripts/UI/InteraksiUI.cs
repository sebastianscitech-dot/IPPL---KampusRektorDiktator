using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Tombol E (interaksi dengan yang ada di dekat Rektor) dan Esc (tutup panel / pause)
public class InteraksiUI : MonoBehaviour
{
    public Transform rektor;
    public GameObject panel;
    public TextMeshProUGUI textPetunjuk;
    public TextMeshProUGUI textJudul;
    public TextMeshProUGUI textInfo;
    public Button[] tombol; // Diisi sesuai target
    public ManagePanelManager manage;
    public ActionPanelManager actions;
    public ManagePanelUI manageUI;
    [SerializeField] private float jangkauan = 1.5f;

    private Component target;

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (Konfirmasi.Terbuka)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Konfirmasi.Tutup();
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame) TekanEsc();

        GameManager gm = GameManager.Instance;
        bool terhalang = gm == null || gm.IsGameOver || gm.IsPaused || gm.IsEventActive
            || (BuildManager.Instance != null && BuildManager.Instance.isBuildMode);

        if (terhalang)
        {
            textPetunjuk.text = "";
            if (panel.activeSelf) Tutup();
            return;
        }

        // Target hilang atau Rektor menjauh = panel ditutup
        if (panel.activeSelf)
        {
            bool lepas = target == null || (dariKelola ? !manage.managePanel.activeSelf
                : (target is HumanAI h && h.DiLuar) || (!dariKlik && Jarak(target) > jangkauan + 2f));
            if (lepas) Tutup();
            else Gambar();
        }

        // Klik langsung pada orang atau gedung, selama tidak ada tab yang terbuka
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && !manage.managePanel.activeSelf && !actions.actionPanel.activeSelf
            && !EventSystem.current.IsPointerOverGameObject())
            KlikDunia(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));

        Component dekat = panel.activeSelf ? null : CariTerdekat();
        if (!KunciTab.Bebas) dekat = null;
        textPetunjuk.text = dekat != null ? $"[E] {Nama(dekat)}" : "";

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (panel.activeSelf) Tutup();
            else if (dekat != null) Buka(dekat);
        }
    }

    public void TekanEsc()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver) return;

        BuildManager bm = BuildManager.Instance;
        TutorialUI tutorial = FindAnyObjectByType<TutorialUI>();
        if (PilihSlot.Terbuka) PilihSlot.Tutup();
        else if (tutorial != null && tutorial.Terbuka) tutorial.Tutup();
        else if (gm.IsPaused) gm.TogglePause();
        else if (panel.activeSelf) Tutup();
        else if (bm != null && bm.isBuildMode)
        {
            if (bm.Dipilih != null || bm.Terpilih != null) bm.Batal();
            else bm.SetBuildMode(false);
        }
        else if (manage != null && manage.managePanel.activeSelf) manage.ClosePanel();
        else if (actions != null && actions.actionPanel.activeSelf) actions.ClosePanel();
        else gm.TogglePause();
    }

    public Component CariTerdekat()
    {
        Component hasil = null;
        float terdekat = jangkauan;

        foreach (var h in FindObjectsByType<HumanAI>(FindObjectsInactive.Exclude))
            if (!h.DiLuar) Pilih(h, ref hasil, ref terdekat);
        foreach (var i in FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude)) Pilih(i, ref hasil, ref terdekat);
        if (hasil != null) return hasil; // Orang didahulukan daripada gedung

        terdekat = 0.5f;
        foreach (var b in Building.Semua) Pilih(b, ref hasil, ref terdekat);
        return hasil;
    }

    private void Pilih(Component c, ref Component hasil, ref float terdekat)
    {
        float j = Jarak(c);
        if (j <= terdekat) { terdekat = j; hasil = c; }
    }

    // Gedung dihitung dari tepinya, orang dari titik tengahnya
    private float Jarak(Component c)
    {
        Vector2 p = rektor.position, q = c.transform.position;
        if (c is Building b && b.data != null)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - q.x) - b.data.size.x * 0.5f);
            float dy = Mathf.Max(0f, Mathf.Abs(p.y - q.y) - b.data.size.y * 0.5f);
            return new Vector2(dx, dy).magnitude;
        }
        return Vector2.Distance(p, q);
    }

    private static string Nama(Component c)
    {
        switch (c)
        {
            case LecturerAI d: return d.lecturerName;
            case StaffAI s: return s.staffName;
            case StudentAI m: return m.Spesial ? "Mahasiswa Spesial" : "Mahasiswa";
            case InvestigatorAI _: return "Investigator";
            case HomelessAI _: return "Homeless Guy";
            case MakhlukAI _: return "Makhluk Penjaga";
            case Building b: return b.data.buildingName;
            default: return c.name;
        }
    }

    public void Buka(Component c)
    {
        target = c;
        dariKelola = false;
        dariKlik = false;
        menuKeuangan = false;
        panel.SetActive(true);
        Gambar();
    }

    // Dibuka dari kartu di panel Kelola: jarak Rektor tidak diperhitungkan
    public void BukaDariKelola(Component c)
    {
        Buka(c);
        dariKelola = true;
    }

    public void Tutup()
    {
        target = null;
        panel.SetActive(false);
        if (dariKelola && manage.managePanel.activeSelf) manageUI.Invoke("RefreshUI", 0.05f);
        dariKelola = false;
    }

    private bool dariKelola, dariKlik;

    public void KlikDunia(Vector2 titik)
    {
        Component kena = CariDiTitik(titik);
        if (kena == null) return;
        if (panel.activeSelf) Tutup();
        Buka(kena);
        dariKlik = true; // Jarak Rektor tidak diperhitungkan
    }

    // Orang didahulukan daripada gedung
    private Component CariDiTitik(Vector2 p)
    {
        Component hasil = null;
        float terdekat = float.MaxValue;
        var orang = new List<Component>();
        foreach (var h in FindObjectsByType<HumanAI>(FindObjectsInactive.Exclude))
            if (!h.DiLuar) orang.Add(h);
        orang.AddRange(FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude));
        foreach (var c in orang)
        {
            var gambar = c.GetComponent<SpriteRenderer>();
            if (gambar == null) continue;
            Bounds b = gambar.bounds;
            b.Expand(0.25f); // Sosoknya kecil: beri sedikit kelonggaran klik
            if (p.x < b.min.x || p.x > b.max.x || p.y < b.min.y || p.y > b.max.y) continue;
            float j = Vector2.Distance(p, b.center);
            if (j < terdekat) { terdekat = j; hasil = c; }
        }
        if (hasil != null) return hasil;

        foreach (var g in Building.Semua)
        {
            if (g.data == null) continue;
            Vector2 d = (Vector2)g.transform.position - p;
            if (Mathf.Abs(d.x) < g.data.size.x * 0.5f && Mathf.Abs(d.y) < g.data.size.y * 0.5f) return g;
        }
        return null;
    }

    private readonly List<Action> aksiTombol = new List<Action>();
    private bool menuKeuangan;

    private void Gambar()
    {
        textJudul.text = Nama(target);
        aksiTombol.Clear();

        DirtyActionManager dirty = DirtyActionManager.Instance;
        AksiTambahan extra = AksiTambahan.Instance;
        ActionManager aksi = ActionManager.Instance;
        int uang = ResourceManager.Instance.Money;
        bool kotor = dirty.BisaAksiKotor();

        switch (target)
        {
            case LecturerAI d:
                textInfo.text = $"Dosen {d.sifat}: {Aturan.Keterangan(d.sifat)}\nNyawa: {d.nyawa:F0}   Kepatuhan: {d.compliance:F0}   Gaji: {GameManager.Harga(d.gaji)}\nKegilaan: {d.kegilaan:F0}   Aura mengajar: {Aturan.AuraMengajar(d.auraPerDay, d.kegilaan, d.sifat):+0.0;-0.0}\n" + (d.isStriking ? "Sedang MOGOK" : "Bekerja") + Menginap(d);
                int bujuk = GameManager.Harga(manageUI.appeaseCost);
                Tambah($"Bujuk ({bujuk})", d.isStriking && uang >= bujuk, () =>
                {
                    if (ResourceManager.Instance.SpendMoney(bujuk)) d.Appease(50f);
                });
                Tambah($"Bonus ({extra.HargaBonus})", extra.BisaBonus(d), () => extra.BeriBonus(d));
                Tambah("Paksa Menginap", extra.BisaMenginap(d), () => extra.PaksaMenginap(d));
                Tambah($"Kurung (+{dirty.uangKurungDosen})", dirty.BisaKurung(d), () => dirty.KurungDosen(d));
                Tambah("Habisi", kotor, () => { extra.Habisi(d); Tutup(); });
                Tambah("Pecat", true, () => Konfirmasi.Tampil($"Pecat {d.lecturerName}?\nTidak bisa dibatalkan.", "Pecat", () =>
                {
                    if (d == null) return;
                    d.gameObject.SetActive(false);
                    Destroy(d.gameObject);
                    GameManager.Instance.lecturerCount--;
                    Tutup();
                }));
                break;

            case StaffAI s:
                textInfo.text = $"Staf {s.staffType}\nGaji: {GameManager.Harga(s.salary)}   Loyalitas: {s.loyalitas:F0}\n" + (s.Membangkang ? "MEMBANGKANG (efek hilang)" : s.Tugas) + Menginap(s);
                Tambah($"Bonus ({extra.HargaBonus})", extra.BisaBonus(s), () => extra.BeriBonus(s));
                Tambah("Ganti Profesi", true, () => extra.GantiProfesi(s));
                Tambah("Paksa Menginap", extra.BisaMenginap(s), () => extra.PaksaMenginap(s));
                Tambah("Hapus Memori", kotor, () => extra.HapusMemori(s));
                Tambah("Pecat", true, () => Konfirmasi.Tampil($"Pecat {s.staffName}?\nTidak bisa dibatalkan.", "Pecat", () =>
                {
                    if (s == null) return;
                    s.gameObject.SetActive(false);
                    Destroy(s.gameObject);
                    GameManager.Instance.staffCount--;
                    Tutup();
                }));
                break;

            case StudentAI m:
                textInfo.text = "Membayar UKT tiap hari.\nAksi kotor hanya saat Siang atau Malam." + (m.Spesial ? "\nBerbintang: aman dari pilihan acak." : "");
                Tambah(m.Diskors ? "Sedang diskors" : $"Skors ({Aturan.LamaSkors} hari)", !m.Diskors, () => Konfirmasi.Tampil(
                    $"Skors mahasiswa ini {Aturan.LamaSkors} hari?\nIa pergi dari kampus dan tidak membayar UKT.", "Skors", () =>
                    {
                        if (m == null) return;
                        m.Skors();
                        Tutup();
                    }));
                Tambah(m.Spesial ? "Hapus Bintang" : "Beri Bintang", true, () => m.SetSpesial(!m.Spesial));
                Tambah(DirtyActionManager.AuraGelap ? $"Korbankan (+{dirty.uangKorban})" : "Korbankan (butuh Aura Gelap)", dirty.BisaKorban, () => { dirty.Korbankan(m); Tutup(); });
                Tambah("Jadikan Makhluk", kotor, () => { extra.JadikanMakhluk(m); Tutup(); });
                break;

            case HomelessAI h:
                textInfo.text = "Menjadikan kampus rumahnya.";
                Tambah($"Beri Makan ({extra.HargaMakan})", extra.BisaMakan(h), () => extra.BeriMakan(h));
                Tambah("Usir", true, () => { extra.Usir(h); Tutup(); });
                Tambah("Jadikan Makhluk", kotor, () => { extra.JadikanMakhluk(h); Tutup(); });
                break;

            case MakhlukAI _:
                textInfo.text = "Penjaga kampus.\nAkan menakuti satu Investigator lalu menghilang.";
                break;

            case InvestigatorAI _:
                textInfo.text = "Sedang menyelidiki kampus.\nEksposur naik selama dia di sini.";
                Tambah($"Suap ({aksi.GetBribeCost()})", uang >= aksi.GetBribeCost(), () => { aksi.RemoveInvestigatorPayAction(); Tutup(); });
                Tambah("Usir", true, () => { aksi.RemoveInvestigatorFreeAction(); Tutup(); });
                break;

            case Building b:
                textInfo.text = $"Level {b.level}\n{b.data.keterangan}" + (b.Kapasitas > 0 ? $"\nKapasitas: {b.Kapasitas}" : "") + (b.konstruksi ? "\nMasih dibangun, jadi saat Pagi" : "");
                if (b.data.type == BuildingType.RuangBawahTanah)
                {
                    if (ExposureManager.Instance.Terungkap) Tambah("Kubur Bukti", dirty.BisaKubur, dirty.BuryEvidence);
                    Tambah($"Clone Dosen ({extra.dosenMati.Count})", extra.BisaClone, extra.CloneDosen);
                }
                if (b.data.type == BuildingType.KantorRektor && menuKeuangan)
                {
                    textInfo.text = $"Sumber uang\nDana penelitian: tiap 3 hari\nPinjaman {Aturan.Pinjaman}, kembali {Aturan.PinjamanKembali} dalam {Aturan.TenorPinjaman} hari" + (extra.utang > 0 ? $"\nUtang {extra.utang}, jatuh tempo hari {extra.jatuhTempo}" : "");
                    Tambah("Dana Penelitian", extra.BisaDana, extra.DanaPenelitian);
                    Tambah("Jual Barang (+60)", extra.BisaJual, extra.JualBarang);
                    if (extra.utang > 0) Tambah($"Bayar Utang ({extra.utang})", extra.BisaBayar, extra.BayarPinjaman);
                    else Tambah($"Pinjam (+{Aturan.Pinjaman})", extra.BisaPinjam, extra.Pinjam);
                    Tambah("Sumbangan", extra.BisaSumbang, extra.SumbanganSukarela);
                    Tambah("Kembali", true, () => menuKeuangan = false);
                }
                else if (b.data.type == BuildingType.KantorRektor)
                {
                    textInfo.text += $"\nGaji tertunda: {extra.gajiTertunda}";
                    Tambah("Kelola Kampus", true, () => { Tutup(); if (!manage.managePanel.activeSelf) manage.TogglePanel(); });
                    Tambah($"Traktir ({extra.HargaTraktir})", extra.BisaTraktir, extra.Traktir);
                    Tambah($"Gaji: tiap {extra.intervalGaji} hari", true, extra.GantiJadwalGaji);
                    Tambah($"Clone Dosen ({extra.dosenMati.Count})", extra.BisaClone, extra.CloneDosen);
                    Tambah("Keuangan", true, () => menuKeuangan = true);
                }
                if (!(b.data.type == BuildingType.KantorRektor && menuKeuangan)) TambahAksiGedung(b, uang);
                break;
        }

        for (int i = aksiTombol.Count; i < tombol.Length; i++) tombol[i].gameObject.SetActive(false);
    }

    private void TambahAksiGedung(Building b, int uang)
    {
        BuildManager bm = BuildManager.Instance;
        GameManager.GamePhase fase = GameManager.Instance.CurrentPhase;
        int harga = BuildManager.Harga(b.BiayaUpgrade);
        bool maks = b.level >= Building.LevelMaks;
        Tambah(maks ? "Level Maksimal" : $"Upgrade ({harga})", !maks && fase != GameManager.GamePhase.Malam && uang >= harga, () => bm.UpgradeGedung(b));
        if (b.data.type != BuildingType.KantorRektor)
            Tambah("Hancurkan", fase != GameManager.GamePhase.Siang, () => bm.HancurkanGedung(b, Tutup));
    }

    private static string Menginap(HumanAI orang) =>
        orang.hariMenginap == GameManager.Instance.CurrentDay ? "\nMenginap malam ini" : "";

    private void Tambah(string label, bool bisa, Action aksi)
    {
        Button t = tombol[aksiTombol.Count];
        aksiTombol.Add(aksi);
        t.gameObject.SetActive(true);
        t.interactable = bisa;
        t.GetComponentInChildren<TMP_Text>(true).text = label;
    }

    // Disambungkan ke tombol lewat Inspector
    public void Aksi(int index)
    {
        if (index >= aksiTombol.Count || !tombol[index].interactable) return;
        aksiTombol[index]?.Invoke();
        if (manage.managePanel.activeSelf) manageUI.Invoke("RefreshUI", 0.05f);
    }
}
