using TMPro;
using UnityEngine;

// Pemberitahuan singkat di atas tombol Kelola: muncul pelan, bergetar sedikit, lalu memudar
public class Notifikasi : MonoBehaviour
{
    private const float Lama = 4f;
    public static Notifikasi Instance { get; private set; }

    public CanvasGroup grup;
    public TMP_Text teks;

    private Vector2 asal;
    private float waktu = Lama;

    private void Awake()
    {
        Instance = this;
        asal = ((RectTransform)transform).anchoredPosition;
        grup.alpha = 0f;
    }

    public static void Kirim(string pesan)
    {
        if (Instance == null) return;
        Instance.teks.text = Instance.waktu < Lama ? Instance.teks.text + "\n" + pesan : pesan;
        Instance.waktu = 0f;
        Instance.transform.SetAsLastSibling();
    }

    private void Update()
    {
        if (waktu >= Lama) { grup.alpha = 0f; return; }
        waktu += Time.unscaledDeltaTime;
        grup.alpha = Mathf.Clamp01(Mathf.Min(waktu / 0.4f, (Lama - waktu) / 1f));
        float getar = waktu < 0.8f ? Mathf.Sin(waktu * 45f) * 8f * (1f - waktu / 0.8f) : 0f;
        ((RectTransform)transform).anchoredPosition = asal + new Vector2(getar, 0f);
    }
}
