using System;
using System.Collections.Generic;
using UnityEngine;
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
            if (target == null || Jarak(target) > jangkauan + 2f) Tutup();
            else Gambar();
        }

        Component dekat = panel.activeSelf ? null : CariTerdekat();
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
        if (tutorial != null && tutorial.Terbuka) tutorial.Tutup();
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

        foreach (var h in FindObjectsByType<HumanAI>(FindObjectsInactive.Exclude)) Pilih(h, ref hasil, ref terdekat);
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
            case StudentAI _: return "Mahasiswa";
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
        menuKeuangan = false;
        panel.SetActive(true);
        Gambar();
    }

    public void Tutup()
    {
        target = null;
        panel.SetActive(false);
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
                textInfo.text = $"Dosen {d.sifat}: {Aturan.Keterangan(d.sifat)}\nNyawa: {d.nyawa:F0}   Kepatuhan: {d.compliance:F0}\nKegilaan: {d.kegilaan:F0}   Aura mengajar: {Aturan.AuraMengajar(d.auraPerDay, d.kegilaan, d.sifat):+0.0;-0.0}\n" + (d.isStriking ? "Sedang MOGOK" : "Bekerja") + Menginap(d);
                int bujuk = manageUI.appeaseCost;
                Tambah($"Bujuk ({bujuk})", d.isStriking && uang >= bujuk, () =>
                {
                    if (ResourceManager.Instance.SpendMoney(bujuk)) d.Appease(50f);
                });
                Tambah($"Bonus ({extra.biayaBonus})", extra.BisaBonus(d), () => extra.BeriBonus(d));
                Tambah("Paksa Menginap", extra.BisaMenginap(d), () => extra.PaksaMenginap(d));
                Tambah($"Kurung (+{dirty.uangKurungDosen})", dirty.BisaKurung(d), () => dirty.KurungDosen(d));
                Tambah("Habisi", kotor, () => { extra.Habisi(d); Tutup(); });
                break;

            case StaffAI s:
                textInfo.text = $"Staf {s.staffType}\nGaji: {s.salary}   Loyalitas: {s.loyalitas:F0}\n" + (s.Membangkang ? "MEMBANGKANG (efek hilang)" : s.Tugas) + Menginap(s);
                Tambah($"Bonus ({extra.biayaBonus})", extra.BisaBonus(s), () => extra.BeriBonus(s));
                Tambah("Ganti Profesi", true, () => extra.GantiProfesi(s));
                Tambah("Paksa Menginap", extra.BisaMenginap(s), () => extra.PaksaMenginap(s));
                Tambah("Hapus Memori", kotor, () => extra.HapusMemori(s));
                Tambah("Pecat", true, () =>
                {
                    Destroy(s.gameObject);
                    GameManager.Instance.staffCount--;
                    Tutup();
                });
                break;

            case StudentAI m:
                textInfo.text = "Mahasiswa\nMembayar UKT tiap hari.\nAksi kotor hanya saat Siang atau Malam.";
                Tambah($"Korbankan (+{dirty.uangKorban})", kotor, () => { dirty.Korbankan(m); Tutup(); });
                Tambah("Jadikan Makhluk", kotor, () => { extra.JadikanMakhluk(m); Tutup(); });
                break;

            case HomelessAI h:
                textInfo.text = "Menjadikan kampus rumahnya.";
                Tambah($"Beri Makan ({extra.biayaMakan})", extra.BisaMakan(h), () => extra.BeriMakan(h));
                Tambah("Usir", true, () => { extra.Usir(h); Tutup(); });
                Tambah("Korbankan (+60)", kotor, () => { extra.KorbankanHomeless(h); Tutup(); });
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
                textInfo.text = $"Level {b.level}\n{b.data.keterangan}" + (b.Kapasitas > 0 ? $"\nKapasitas: {b.Kapasitas}" : "");
                if (b.data.type == BuildingType.RuangBawahTanah)
                {
                    Tambah("Kubur Bukti", uang >= dirty.moneyCost && ResourceManager.Instance.HumanCount >= dirty.humanCost, dirty.BuryEvidence);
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
                    Tambah($"Traktir ({extra.biayaTraktir})", extra.BisaTraktir, extra.Traktir);
                    Tambah($"Gaji: tiap {extra.intervalGaji} hari", true, extra.GantiJadwalGaji);
                    Tambah($"Clone Dosen ({extra.dosenMati.Count})", extra.BisaClone, extra.CloneDosen);
                    Tambah("Keuangan", true, () => menuKeuangan = true);
                }
                break;
        }

        for (int i = aksiTombol.Count; i < tombol.Length; i++) tombol[i].gameObject.SetActive(false);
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
        if (index < aksiTombol.Count && tombol[index].interactable) aksiTombol[index]?.Invoke();
    }
}
