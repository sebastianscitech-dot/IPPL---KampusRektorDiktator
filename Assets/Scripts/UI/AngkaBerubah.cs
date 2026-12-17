using TMPro;
using UnityEngine;

// Teks merah +x / -x di samping angka HUD; perubahan baru menggantikan yang lama
public class AngkaBerubah : MonoBehaviour
{
    private const float Lama = 2.5f;

    private TMP_Text induk, teks;
    private float waktu = Lama;

    public static AngkaBerubah Pasang(TMP_Text induk)
    {
        var t = new GameObject("AngkaBerubah", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.gameObject.layer = induk.gameObject.layer;
        t.rectTransform.SetParent(induk.rectTransform, false);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0f, 0.5f);
        t.rectTransform.sizeDelta = new Vector2(160f, 50f);
        t.fontSize = induk.fontSize * 0.85f;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.color = new Color(1f, 0.3f, 0.3f);
        t.raycastTarget = false;
        t.alpha = 0f;

        var a = t.gameObject.AddComponent<AngkaBerubah>();
        a.induk = induk;
        a.teks = t;
        return a;
    }

    public void Tampil(string isi)
    {
        teks.text = isi;
        teks.rectTransform.anchoredPosition = new Vector2(induk.preferredWidth + 16f, 0f);
        waktu = 0f;
    }

    private void Update()
    {
        waktu += Time.unscaledDeltaTime;
        teks.alpha = Mathf.Clamp01(Mathf.Min(waktu / 0.25f, (Lama - waktu) / 0.8f));
    }
}
