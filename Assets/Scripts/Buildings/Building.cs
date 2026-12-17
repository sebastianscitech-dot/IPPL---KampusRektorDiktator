using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Satu kelas untuk semua gedung; bedanya ada di BuildingData
public class Building : MonoBehaviour
{
    public const int LevelMaks = 3;
    public static readonly List<Building> Semua = new List<Building>();

    public BuildingData data;
    public int level = 1;
    public bool awal; // Gedung bawaan sejak game dimulai
    public bool konstruksi; // Dibangun saat Persiapan, jadi saat Pagi

    public static void SelesaikanKonstruksi()
    {
        foreach (var b in Semua)
        {
            if (!b.konstruksi) continue;
            b.konstruksi = false;
            b.Terapkan();
        }
    }

    private TextMeshPro label;

    private void OnEnable() => Semua.Add(this);
    private void OnDisable() => Semua.Remove(this);
    private void Start() => Terapkan();

    public int Kapasitas => data != null && !konstruksi ? data.capacity * level : 0;
    public int AuraHarian => data != null && !konstruksi ? data.auraPerDay * level : 0;
    public int BiayaUpgrade => data.cost * level;

    public static int TotalKapasitas(BuildingType tipe)
    {
        int total = 0;
        foreach (var b in Semua)
            if (b.data != null && b.data.type == tipe) total += b.Kapasitas;
        return total;
    }

    // Tempat tinggal dosen + staf
    public static int KapasitasHunian => TotalKapasitas(BuildingType.Rumah) + TotalKapasitas(BuildingType.KantorRektor);

    // Tapak gedung, sedikit dikecilkan supaya sela di antara gedung enak dilewati
    public static bool Menutupi(Vector2 p)
    {
        foreach (var b in Semua)
        {
            if (b.data == null) continue;
            Vector2 q = b.transform.position;
            if (Mathf.Abs(p.x - q.x) < b.data.size.x * 0.5f - 0.15f && Mathf.Abs(p.y - q.y) < b.data.size.y * 0.5f - 0.15f) return true;
        }
        return false;
    }

    public static bool Ada(BuildingType tipe) => Semua.Exists(b => b.data != null && b.data.type == tipe);

    public static bool Kosong(Vector2 posisi, Vector2Int ukuran, Building abaikan = null)
    {
        if (ukuran != Vector2Int.one && !PetaKampus.BisaDibangun(posisi, ukuran)) return false;
        foreach (var b in Semua)
        {
            if (b == abaikan || b.data == null) continue;
            Vector2 p = b.transform.position;
            if (Mathf.Abs(p.x - posisi.x) < (ukuran.x + b.data.size.x) * 0.5f &&
                Mathf.Abs(p.y - posisi.y) < (ukuran.y + b.data.size.y) * 0.5f) return false;
        }
        return true;
    }

    public void Terapkan()
    {
        if (data == null) return;

        name = data.buildingName;
        transform.localScale = new Vector3(data.size.x, data.size.y, 1f);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color warna = data.warna;
            if (konstruksi) warna.a = 0.35f;
            sr.color = warna;
            sr.sortingOrder = -5; // NPC digambar di atas gedung
        }

        if (label == null)
        {
            label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 2.5f;
            label.sortingOrder = -4;
        }
        label.transform.localScale = new Vector3(1f / data.size.x, 1f / data.size.y, 1f);
        label.rectTransform.sizeDelta = data.size;
        label.text = level > 1 ? $"{data.buildingName}\nLv {level}" : data.buildingName;
        if (konstruksi) label.text += "\n(dibangun)";
    }

    // Efek harian, dipanggil GameManager tiap Pagi
    public static void EfekHarian()
    {
        int aura = 0;
        foreach (var b in Semua) aura += b.AuraHarian;
        if (aura != 0 && AuraManager.Instance != null) AuraManager.Instance.AddAura(aura);

        // Ruang Dosen: dosen yang kebagian tempat jadi sedikit lebih patuh
        int jatah = TotalKapasitas(BuildingType.RuangDosen);
        foreach (var d in FindObjectsByType<LecturerAI>(FindObjectsInactive.Exclude))
        {
            if (jatah-- <= 0) break;
            if (d.compliance < 100f) d.compliance = Mathf.Min(100f, d.compliance + 5f);
        }
    }
}
