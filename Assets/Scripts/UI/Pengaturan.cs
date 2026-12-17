using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Jendela Pengaturan dan Kredit, serta tombol untuk membukanya di menu utama dan menu jeda
public static class Pengaturan
{
    private const string KunciVolume = "Volume";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Pasang()
    {
        AudioListener.volume = Volume;
        SceneManager.sceneLoaded -= SceneDimuat;
        SceneManager.sceneLoaded += SceneDimuat;
    }

    public static float Volume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(KunciVolume, 1f));
        set
        {
            PlayerPrefs.SetFloat(KunciVolume, Mathf.Clamp01(value));
            AudioListener.volume = Volume;
        }
    }

    private static void SceneDimuat(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu") TombolMenu();
        else TombolJeda();
    }

    private static void TombolMenu()
    {
        var kanvas = new GameObject("TombolPengaturan", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas c = kanvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 50;
        CanvasScaler skala = kanvas.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        Pojok(PilihSlot.Tombol(kanvas.transform, "Pengaturan", Vector2.zero, new Vector2(230f, 70f)), 0f).onClick.AddListener(Tampil);
        Pojok(PilihSlot.Tombol(kanvas.transform, "Kredit", Vector2.zero, new Vector2(230f, 70f)), 1f).onClick.AddListener(Kredit);
    }

    // x = 0 pojok kiri bawah, x = 1 pojok kanan bawah
    private static Button Pojok(Button b, float x)
    {
        var r = (RectTransform)b.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(x, 0f);
        r.anchoredPosition = new Vector2(x > 0f ? -20f : 20f, 20f);
        return b;
    }

    // Tombol di menu jeda disalin dari tombol Bantuan supaya gayanya sama
    private static void TombolJeda()
    {
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (b.name.Trim() != "BtnBantuan") continue;
            Button baru = Object.Instantiate(b, b.transform.parent);
            baru.name = "BtnPengaturan";
            baru.onClick = new Button.ButtonClickedEvent();
            baru.onClick.AddListener(Tampil);
            baru.GetComponentInChildren<TMP_Text>(true).text = "Pengaturan";
            ((RectTransform)baru.transform).anchoredPosition += new Vector2(0f, -70f);
            return;
        }
    }

    public static void Tampil()
    {
        RectTransform kotak = Konfirmasi.Buka(440f);
        PilihSlot.Teks(kotak, "Pengaturan", 34f).rectTransform.anchoredPosition = new Vector2(0f, 170f);

        TextMeshProUGUI label = PilihSlot.Teks(kotak, "", 28f);
        label.rectTransform.anchoredPosition = new Vector2(0f, 90f);
        void Tulis() => label.text = $"Volume suara: {Mathf.RoundToInt(Volume * 100f)}%";
        Tulis();

        GameObject geser = DefaultControls.CreateSlider(new DefaultControls.Resources());
        var r = (RectTransform)geser.transform;
        r.SetParent(kotak, false);
        r.anchoredPosition = new Vector2(0f, 35f);
        r.sizeDelta = new Vector2(520f, 36f);
        Slider slider = geser.GetComponent<Slider>();
        slider.SetValueWithoutNotify(Volume);
        slider.onValueChanged.AddListener(v =>
        {
            Volume = v;
            Tulis();
        });
        geser.transform.Find("Background").GetComponent<Image>().color = new Color(0.23f, 0.26f, 0.38f);
        slider.fillRect.GetComponent<Image>().color = new Color(1f, 0.8f, 0.3f);

        string Layar() => Screen.fullScreen ? "Layar: penuh" : "Layar: jendela 1280 x 720";
        Button layar = PilihSlot.Tombol(kotak, Layar(), new Vector2(0f, -55f), new Vector2(520f, 64f));
        layar.onClick.AddListener(() =>
        {
            bool penuh = !Screen.fullScreen;
            if (penuh) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            layar.GetComponentInChildren<TMP_Text>().text = penuh ? "Layar: penuh" : "Layar: jendela 1280 x 720";
        });

        PilihSlot.Tombol(kotak, "Tutup", new Vector2(0f, -165f), new Vector2(240f, 60f)).onClick.AddListener(() =>
        {
            PlayerPrefs.Save();
            Konfirmasi.Tutup();
        });
    }

    public static void Kredit()
    {
        RectTransform kotak = Konfirmasi.Buka(560f);
        PilihSlot.Teks(kotak, "Kredit", 34f).rectTransform.anchoredPosition = new Vector2(0f, 235f);
        TextMeshProUGUI isi = PilihSlot.Teks(kotak,
            "Bikin Kampus, Rektornya Diktator\nTugas mata kuliah IPPL\n\n" +
            "Mesin: Unity\n" +
            "Teks: TextMesh Pro dengan font Liberation Sans\n(SIL Open Font License)\n" +
            "Gambar: bentuk dasar Unity dan gambar buatan kode\n" +
            "Suara: belum ada\n" +
            "Akun dan pembayaran uji coba: Supabase, Midtrans Sandbox", 26f);
        isi.rectTransform.anchoredPosition = new Vector2(0f, 5f);
        isi.rectTransform.sizeDelta = new Vector2(720f, 380f);
        PilihSlot.Tombol(kotak, "Tutup", new Vector2(0f, -230f), new Vector2(240f, 60f)).onClick.AddListener(Konfirmasi.Tutup);
    }
}
