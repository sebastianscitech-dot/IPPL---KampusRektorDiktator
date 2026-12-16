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

    public void ShowEvent(GameEvent evt)
    {
        currentEvent = evt; // Simpan datanya
        panelUtama.SetActive(true);
        textJudul.text = evt.eventTitle;
        textDeskripsi.text = evt.description;

        bool adaPilihanB = !string.IsNullOrEmpty(evt.teksPilihanB);
        string labelA = string.IsNullOrEmpty(evt.teksPilihanA) ? "TANGGAPI" : evt.teksPilihanA;
        Atur(btnPilihanA, labelA, evt.moneyImpact, evt.auraImpact, evt.kecurigaanImpact, adaPilihanB ? -240f : 0f);

        if (btnPilihanB != null)
        {
            btnPilihanB.gameObject.SetActive(adaPilihanB);
            if (adaPilihanB) Atur(btnPilihanB, evt.teksPilihanB, evt.uangB, evt.auraB, evt.kecurigaanB, 240f);
        }
    }

    // Tulis akibatnya di tombol, supaya pemain tahu apa yang dipilih
    private void Atur(Button tombol, string label, int uang, float aura, float curiga, float x)
    {
        if (tombol == null) return;

        string akibat = "";
        if (uang != 0) akibat += $"Uang {uang:+0;-0}  ";
        if (aura != 0) akibat += $"Aura {aura:+0;-0}  ";
        if (curiga != 0) akibat += $"Kecurigaan {curiga:+0;-0}";

        tombol.GetComponentInChildren<TMP_Text>().text = $"{label}\n<size=70%>{akibat}</size>";
        RectTransform r = (RectTransform)tombol.transform;
        r.anchoredPosition = new Vector2(x, r.anchoredPosition.y);
    }

    // Tombol pilihan A
    public void ClosePopup()
    {
        if (currentEvent != null) Terapkan(currentEvent.moneyImpact, currentEvent.auraImpact, currentEvent.kecurigaanImpact, currentEvent.teksPilihanA);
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
