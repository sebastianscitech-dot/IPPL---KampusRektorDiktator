using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EventPopupUI : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI textJudul;
    public TextMeshProUGUI textDeskripsi;
    public GameObject panelUtama;
    public Button btnPilihanA;
    public Button btnPilihanB;

    private GameEvent currentEvent; // Simpan event yang sedang aktif
    private int lama;               // Durasi event beberapa hari

    public void ShowEvent(GameEvent evt)
    {
        currentEvent = evt; // Simpan datanya
        panelUtama.SetActive(true);
        textJudul.text = evt.eventTitle;
        lama = evt.Berdurasi ? Random.Range(evt.durasiMin, evt.durasiMaks + 1) : 0;
        string jenis = evt.jalur == GameEvent.Jalur.Netral ? "" : $"<size=75%>[Kejadian {evt.jalur}]</size>\n";
        textDeskripsi.text = jenis + (evt.Berdurasi ? $"{evt.description}\n\nBerlangsung {lama} hari." : evt.description);

        bool adaPilihanB = !string.IsNullOrEmpty(evt.teksPilihanB);
        string labelA = string.IsNullOrEmpty(evt.teksPilihanA) ? "TANGGAPI" : evt.teksPilihanA;
        Atur(btnPilihanA, labelA, evt.moneyImpact, evt.auraImpact, evt.kecurigaanImpact, adaPilihanB ? -240f : 0f, Khusus(evt));
        btnPilihanA.interactable = evt.korban <= StudentAI.TanpaBintang().Length || !adaPilihanB;

        if (btnPilihanB != null)
        {
            btnPilihanB.gameObject.SetActive(adaPilihanB);
            if (adaPilihanB) Atur(btnPilihanB, evt.teksPilihanB, evt.uangB, evt.auraB, evt.kecurigaanB, 240f);
        }
    }

    // Tulis akibatnya di tombol, supaya pemain tahu apa yang dipilih
    private void Atur(Button tombol, string label, int uang, float aura, float curiga, float x, string khusus = "")
    {
        if (tombol == null) return;

        string akibat = "";
        if (uang != 0) akibat += $"Uang {uang:+0;-0}  ";
        if (aura != 0) akibat += $"Aura {aura:+0;-0}  ";
        if (curiga != 0) akibat += $"Kecurigaan {curiga:+0;-0}  ";
        akibat += khusus;

        tombol.GetComponentInChildren<TMP_Text>().text = $"{label}\n<size=70%>{akibat}</size>";
        RectTransform r = (RectTransform)tombol.transform;
        r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
    }

    private static string Khusus(GameEvent evt)
    {
        string s = "";
        if (evt.pinjaman > 0) s += $"Uang +{evt.pinjaman} (utang {Aturan.KembaliSuap(evt.pinjaman)})  ";
        if (evt.korban > 0) s += $"Mahasiswa -{evt.korban}  ";
        if (evt.mahasiswaMenetap > 0) s += $"{evt.mahasiswaMenetap} menginap  ";
        if (evt.kepatuhanDosen != 0) s += $"Kepatuhan {evt.kepatuhanDosen:+0;-0}  ";
        if (evt.kegilaanDosen != 0) s += $"Kegilaan {evt.kegilaanDosen:+0;-0}  ";
        if (evt.investigatorDatang) s += "Investigator datang";
        return s;
    }

    private void TerapkanKhusus(GameEvent evt)
    {
        if (evt.pinjaman > 0)
        {
            ResourceManager.Instance.AddMoney(evt.pinjaman, false);
            ResourceManager.Instance.HutangSuap += Aturan.KembaliSuap(evt.pinjaman);
        }

        var mahasiswa = StudentAI.TanpaBintang();
        for (int i = 0; i < evt.korban && i < mahasiswa.Length; i++) mahasiswa[i].Hilang();

        if (evt.mahasiswaMenetap > 0)
            StudentAI.Menginapkan(evt.mahasiswaMenetap, GameManager.Instance.CurrentDay + lama - 1);

        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude))
        {
            if (evt.kepatuhanDosen > 0) d.Appease(evt.kepatuhanDosen);
            else if (evt.kepatuhanDosen < 0) d.ReduceCompliance(-evt.kepatuhanDosen);
            d.UbahKegilaan(evt.kegilaanDosen);
        }

        if (evt.investigatorDatang && WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.SpawnInvestigator();
    }

    // Tombol pilihan A
    public void ClosePopup()
    {
        if (currentEvent != null)
        {
            Terapkan(currentEvent.moneyImpact, currentEvent.auraImpact, currentEvent.kecurigaanImpact, currentEvent.teksPilihanA);
            TerapkanKhusus(currentEvent);
            if (currentEvent.Berdurasi && EventBerlangsung.Instance != null) EventBerlangsung.Instance.Mulai(currentEvent, lama);
        }
        Tutup();
    }

    public void PilihB()
    {
        if (currentEvent != null) Terapkan(currentEvent.uangB, currentEvent.auraB, currentEvent.kecurigaanB, currentEvent.teksPilihanB);
        Tutup();
    }

    private void Terapkan(int uang, float aura, float curiga, string pilihan)
    {
        if (LaporanHarianUI.Instance != null)
            LaporanHarianUI.Instance.Catat(string.IsNullOrEmpty(pilihan) ? currentEvent.eventTitle : $"{currentEvent.eventTitle}: {pilihan}");

        if (AuraManager.Instance != null) AuraManager.Instance.AddAura(aura);
        if (ResourceManager.Instance != null)
        {
            if (uang > 0) ResourceManager.Instance.AddMoney(uang);
            else if (uang < 0) ResourceManager.Instance.ForceSpendMoney(-uang); // Boleh jadi utang, sama seperti gaji
        }
        if (curiga != 0 && WorldDirectorAI.Instance != null) WorldDirectorAI.Instance.TambahKecurigaan(curiga);
    }

    // Menutup tanpa menerapkan apa pun (dipakai saat load / game over)
    public void Tutup()
    {
        currentEvent = null;
        panelUtama.SetActive(false);

        // kunci sampai ditutup
        if (GameManager.Instance != null) GameManager.Instance.EndEvent();
    }
}
