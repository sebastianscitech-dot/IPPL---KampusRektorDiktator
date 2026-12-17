using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Jendela kecil di atas layar: "yakin?", pengaturan, kredit, pilihan paket.
// Selama terbuka, waktu berhenti dan tombol pintas tidak bekerja.
public static class Konfirmasi
{
    private static GameObject jendela;
    private static float waktuSebelum;
    public static bool Terbuka => jendela != null;

    public static void Tampil(string pesan, string labelYa, Action ya)
    {
        RectTransform kotak = Buka(320f);

        TextMeshProUGUI teks = PilihSlot.Teks(kotak, pesan, 30f);
        teks.rectTransform.anchoredPosition = new Vector2(0f, 45f);
        teks.rectTransform.sizeDelta = new Vector2(700f, 180f);

        PilihSlot.Tombol(kotak, "Batal", new Vector2(-170f, -105f), new Vector2(300f, 64f)).onClick.AddListener(Tutup);
        PilihSlot.Tombol(kotak, labelYa, new Vector2(170f, -105f), new Vector2(300f, 64f)).onClick.AddListener(() =>
        {
            Tutup();
            ya();
        });
    }

    // Jendela kosong selebar 760; isinya diisi pemanggil
    public static RectTransform Buka(float tinggi)
    {
        Tutup();
        waktuSebelum = Time.timeScale;
        Time.timeScale = 0f;

        jendela = new GameObject("Konfirmasi", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = jendela.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        CanvasScaler skala = jendela.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        RectTransform latar = PilihSlot.Kotak(jendela.transform, "Latar", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.75f));
        latar.anchorMin = Vector2.zero;
        latar.anchorMax = Vector2.one;
        return PilihSlot.Kotak(latar, "Kotak", Vector2.zero, new Vector2(760f, tinggi), new Color(0.09f, 0.1f, 0.15f, 1f));
    }

    public static void Tutup()
    {
        if (jendela == null) return;
        UnityEngine.Object.Destroy(jendela);
        jendela = null;
        Time.timeScale = waktuSebelum;
    }
}
