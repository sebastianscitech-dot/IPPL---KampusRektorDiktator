using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Jendela akun dan penawaran Sandbox di menu utama, dibuat lewat kode
public static class AkunUI
{
    private static GameObject jendela;
    private static TextMeshProUGUI status;

    public static bool Terbuka => jendela != null;
    private static string Rupiah => "Rp" + Akun.HargaSandbox.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));

    public static void Tutup()
    {
        if (jendela != null) UnityEngine.Object.Destroy(jendela);
        jendela = null;
    }

    // Tombol kecil di pojok kanan atas menu
    public static void PasangTombol()
    {
        var kanvas = Kanvas("TombolAkun", 50);
        Button b = Tombol(kanvas.transform, "Akun", Vector2.zero, new Vector2(200f, 70f));
        var r = (RectTransform)b.transform;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
        r.anchoredPosition = new Vector2(-20f, -20f);
        b.onClick.AddListener(() => Tampil(null));
    }

    // sesudahBeli dijalankan kalau pemain ternyata sudah punya Sandbox
    public static void Tampil(Action sesudahBeli, bool lupaSandi = false)
    {
        Tutup();
        jendela = Kanvas("JendelaAkun", 110);

        RectTransform latar = Kotak(jendela.transform, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.8f));
        latar.anchorMin = Vector2.zero;
        latar.anchorMax = Vector2.one;
        RectTransform kotak = Kotak(latar, Vector2.zero, new Vector2(820f, 620f), new Color(0.09f, 0.1f, 0.15f, 1f));

        Teks(kotak, "MODE SANDBOX", 38f, new Vector2(0f, 260f), 50f).color = new Color(1f, 0.8f, 0.3f);
        Teks(kotak, "Uang tak terbatas, panggil siapa saja, atur aura dan event, matikan Investigator.\nSekali beli: " + Rupiah,
            24f, new Vector2(0f, 190f), 90f);
        status = Teks(kotak, "", 22f, new Vector2(0f, -215f), 70f);

        if (!Akun.Terpasang) Teks(kotak, "Server akun belum dipasang (lihat server/README.md).", 24f, new Vector2(0f, 40f), 80f);
        else if (!Akun.SudahMasuk && lupaSandi) LupaSandi(kotak, sesudahBeli);
        else if (!Akun.SudahMasuk) Masukan(kotak, sesudahBeli);
        else SudahMasuk(kotak, sesudahBeli);

        Tombol(kotak, "Tutup", new Vector2(0f, -275f), new Vector2(240f, 52f)).onClick.AddListener(Tutup);
    }

    private static void Masukan(RectTransform kotak, Action sesudahBeli)
    {
        TMP_InputField email = Isian(kotak, "Email", new Vector2(0f, 90f), TMP_InputField.ContentType.EmailAddress);
        TMP_InputField sandi = Isian(kotak, "Kata sandi (minimal 6 huruf)", new Vector2(0f, 20f), TMP_InputField.ContentType.Password);

        void Proses(bool daftar)
        {
            if (!email.text.Contains("@") || sandi.text.Length < 6) { Lapor("Isi email dan kata sandi (minimal 6 huruf)"); return; }
            Lapor("Menghubungi server...");
            Action<bool, string> selesai = (ok, pesan) =>
            {
                if (jendela == null) return;
                if (ok) Tampil(sesudahBeli);
                Lapor(pesan);
            };
            if (daftar) Akun.Daftar(email.text.Trim(), sandi.text, selesai);
            else Akun.Masuk(email.text.Trim(), sandi.text, selesai);
        }

        Tombol(kotak, "Masuk", new Vector2(-155f, -70f), new Vector2(290f, 64f)).onClick.AddListener(() => Proses(false));
        Tombol(kotak, "Daftar akun baru", new Vector2(155f, -70f), new Vector2(290f, 64f)).onClick.AddListener(() => Proses(true));
        Tombol(kotak, "Lupa kata sandi?", new Vector2(0f, -145f), new Vector2(280f, 46f)).onClick.AddListener(() => Tampil(sesudahBeli, true));
    }

    private static void LupaSandi(RectTransform kotak, Action sesudahBeli)
    {
        TMP_InputField email = Isian(kotak, "Email akun", new Vector2(0f, 100f), TMP_InputField.ContentType.EmailAddress);
        TMP_InputField kode = Isian(kotak, "Kode dari email", new Vector2(0f, 35f), TMP_InputField.ContentType.IntegerNumber);
        TMP_InputField sandi = Isian(kotak, "Kata sandi baru (minimal 6 huruf)", new Vector2(0f, -30f), TMP_InputField.ContentType.Password);

        Tombol(kotak, "1. Kirim kode", new Vector2(-155f, -95f), new Vector2(290f, 56f)).onClick.AddListener(() =>
        {
            if (!email.text.Contains("@")) { Lapor("Isi email akun dulu"); return; }
            Lapor("Mengirim kode...");
            Akun.MintaKode(email.text.Trim(), (ok, pesan) => Lapor(pesan));
        });
        Tombol(kotak, "2. Ganti sandi", new Vector2(155f, -95f), new Vector2(290f, 56f)).onClick.AddListener(() =>
        {
            if (!email.text.Contains("@") || kode.text.Length < 6 || sandi.text.Length < 6) { Lapor("Isi email, kode, dan kata sandi baru (minimal 6 huruf)"); return; }
            Lapor("Menghubungi server...");
            Akun.GantiSandi(email.text.Trim(), kode.text.Trim(), sandi.text, (ok, pesan) =>
            {
                if (jendela == null) return;
                if (ok) Tampil(sesudahBeli);
                Lapor(pesan);
            });
        });
        Tombol(kotak, "Kembali", new Vector2(0f, -155f), new Vector2(240f, 46f)).onClick.AddListener(() => Tampil(sesudahBeli));
    }

    private static void SudahMasuk(RectTransform kotak, Action sesudahBeli)
    {
        Teks(kotak, $"Masuk sebagai {Akun.Email}", 24f, new Vector2(0f, 100f), 40f);

        if (Akun.PunyaSandbox)
        {
            Teks(kotak, "Sandbox sudah terbuka di akun ini.", 26f, new Vector2(0f, 40f), 40f);
            if (sesudahBeli != null)
                Tombol(kotak, "Main Sandbox", new Vector2(0f, -40f), new Vector2(360f, 68f)).onClick.AddListener(() => { Tutup(); sesudahBeli(); });
        }
        else
        {
            Tombol(kotak, "Beli " + Rupiah, new Vector2(0f, 30f), new Vector2(440f, 68f)).onClick.AddListener(() =>
            {
                Lapor("Membuat halaman pembayaran...");
                Akun.Beli(Lapor);
            });
            Tombol(kotak, "Saya sudah bayar", new Vector2(0f, -50f), new Vector2(440f, 60f)).onClick.AddListener(() =>
            {
                Lapor("Memeriksa...");
                Akun.CekHak((punya, pesan) =>
                {
                    if (jendela == null) return;
                    if (punya) Tampil(sesudahBeli);
                    Lapor(pesan);
                });
            });
        }

        Tombol(kotak, "Keluar akun", new Vector2(0f, -135f), new Vector2(240f, 50f)).onClick.AddListener(() => { Akun.Keluar(); Tampil(sesudahBeli); });
    }

    private static void Lapor(string pesan)
    {
        if (jendela != null && status != null) status.text = pesan;
    }

    // ---------- Pembuat UI ----------
    private static GameObject Kanvas(string nama, int urutan)
    {
        var g = new GameObject(nama, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = g.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = urutan;
        var s = g.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920f, 1080f);
        s.matchWidthOrHeight = 0.5f;
        return g;
    }

    private static RectTransform Kotak(Transform induk, Vector2 posisi, Vector2 ukuran, Color warna)
    {
        var r = new GameObject("Kotak", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        r.SetParent(induk, false);
        r.anchoredPosition = posisi;
        r.sizeDelta = ukuran;
        r.GetComponent<Image>().color = warna;
        return r;
    }

    private static TextMeshProUGUI Teks(Transform induk, string isi, float ukuran, Vector2 posisi, float tinggi)
    {
        var t = new GameObject("Teks", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(induk, false);
        t.rectTransform.anchoredPosition = posisi;
        t.rectTransform.sizeDelta = new Vector2(760f, tinggi);
        t.text = isi;
        t.fontSize = ukuran;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    private static Button Tombol(Transform induk, string label, Vector2 posisi, Vector2 ukuran)
    {
        RectTransform r = Kotak(induk, posisi, ukuran, new Color(0.23f, 0.26f, 0.38f));
        Button b = r.gameObject.AddComponent<Button>();
        Teks(r, label, 26f, Vector2.zero, ukuran.y).rectTransform.sizeDelta = ukuran;
        return b;
    }

    private static TMP_InputField Isian(Transform induk, string petunjuk, Vector2 posisi, TMP_InputField.ContentType jenis)
    {
        RectTransform kotak = Kotak(induk, posisi, new Vector2(600f, 58f), new Color(0.92f, 0.92f, 0.94f));
        var area = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        area.SetParent(kotak, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.sizeDelta = new Vector2(-24f, -8f);

        TextMeshProUGUI Lapisan(string isi, Color warna)
        {
            TextMeshProUGUI t = Teks(area, isi, 24f, Vector2.zero, 0f);
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.sizeDelta = Vector2.zero;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.color = warna;
            return t;
        }

        TextMeshProUGUI bayang = Lapisan(petunjuk, new Color(0f, 0f, 0f, 0.45f));
        TextMeshProUGUI teks = Lapisan("", Color.black);

        kotak.gameObject.SetActive(false); // TMP_InputField butuh komponennya lengkap sebelum aktif
        var f = kotak.gameObject.AddComponent<TMP_InputField>();
        f.textViewport = area;
        f.textComponent = teks;
        f.placeholder = bayang;
        f.contentType = jenis;
        kotak.gameObject.SetActive(true);
        return f;
    }
}
