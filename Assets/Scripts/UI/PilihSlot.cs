using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Jendela pilih satu dari tiga slot save, dibuat lewat kode supaya sama di menu dan di game
public static class PilihSlot
{
    public enum Mode { Baru, Muat, Simpan }

    private static GameObject jendela;
    public static bool Terbuka => jendela != null;

    public static void Tutup()
    {
        if (jendela != null) UnityEngine.Object.Destroy(jendela);
        jendela = null;
    }

    public static void Tampil(string judul, Mode mode, Action<int> pilih)
    {
        Tutup();

        jendela = new GameObject("PilihSlot", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = jendela.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler skala = jendela.GetComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        RectTransform latar = Kotak(jendela.transform, "Latar", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.75f));
        latar.anchorMin = Vector2.zero;
        latar.anchorMax = Vector2.one;
        RectTransform kotak = Kotak(latar, "Kotak", Vector2.zero, new Vector2(760f, 520f), new Color(0.09f, 0.1f, 0.15f, 1f));
        Teks(kotak, judul, 34f).rectTransform.anchoredPosition = new Vector2(0f, 205f);

        for (int i = 1; i <= SaveSystem.JumlahSlot; i++)
        {
            int slot = i;
            bool isi = File.Exists(SaveSystem.Lokasi(slot));
            bool perluYakin = isi && (mode == Mode.Baru || (mode == Mode.Simpan && slot != SaveSystem.Slot));
            bool yakin = false;

            Button tombol = Tombol(kotak, $"Slot {slot}: {Ringkasan(slot)}", new Vector2(0f, 110f - (slot - 1) * 100f), new Vector2(680f, 86f));
            tombol.interactable = isi || mode != Mode.Muat;
            tombol.onClick.AddListener(() =>
            {
                if (perluYakin && !yakin)
                {
                    yakin = true;
                    tombol.GetComponentInChildren<TMP_Text>().text = mode == Mode.Baru
                        ? "Klik lagi: save lama tertimpa saat kamu menekan Save"
                        : "Klik lagi untuk menimpa slot ini";
                    return;
                }
                Tutup();
                pilih(slot);
            });
        }

        Tombol(kotak, "Batal", new Vector2(0f, -205f), new Vector2(240f, 60f)).onClick.AddListener(Tutup);
    }

    private static string Ringkasan(int slot)
    {
        string path = SaveSystem.Lokasi(slot);
        if (!File.Exists(path)) return "Kosong";
        SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        return d == null ? "Rusak" : $"Hari {d.currentDay}, Uang {d.money}, Mahasiswa {d.humanCount}";
    }

    private static RectTransform Kotak(Transform induk, string nama, Vector2 posisi, Vector2 ukuran, Color warna)
    {
        var r = new GameObject(nama, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        r.SetParent(induk, false);
        r.anchoredPosition = posisi;
        r.sizeDelta = ukuran;
        r.GetComponent<Image>().color = warna;
        return r;
    }

    private static TextMeshProUGUI Teks(Transform induk, string isi, float ukuran)
    {
        var t = new GameObject("Teks", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(induk, false);
        t.rectTransform.sizeDelta = new Vector2(720f, 60f);
        t.text = isi;
        t.fontSize = ukuran;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    private static Button Tombol(Transform induk, string label, Vector2 posisi, Vector2 ukuran)
    {
        RectTransform r = Kotak(induk, "Tombol", posisi, ukuran, new Color(0.23f, 0.26f, 0.38f));
        Button b = r.gameObject.AddComponent<Button>();
        Teks(r, label, 26f).rectTransform.sizeDelta = ukuran;
        return b;
    }
}
