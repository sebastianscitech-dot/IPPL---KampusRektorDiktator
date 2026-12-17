using UnityEngine;
using System.Collections.Generic;

public class WorldDirectorAI : MonoBehaviour
{
    public static WorldDirectorAI Instance { get; private set; }

    [Header("Event Pool")]
    [SerializeField] private List<GameEvent> allEvents = new List<GameEvent>();

    [Header("Investigator Settings")]
    public GameObject investigatorPrefab;
    public bool spawnInvestigatorNextEvent = false;

    public int investigatorSpawnBonus = 0;

    [Header("Kecurigaan")]
    [Tooltip("Naik karena aksi kotor. Mencapai ambang = Investigator datang (tidak saat Aura Terang).")]
    public float kecurigaan = 0f;
    public float ambangKecurigaan = 10f;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public IReadOnlyList<GameEvent> SemuaEvent => allEvents;

    public GameEvent PickRandomEvent(GameEvent kecuali = null)
    {
        float aura = AuraManager.Instance.Aura;
        float total = 0f;
        var bobot = new List<float>();

        foreach (var evt in allEvents)
        {
            float b = evt != kecuali && Bisa(evt) ? Aturan.BobotEvent(evt.jalur, evt.ambangAura, evt.baseWeight, aura) : 0f;
            bobot.Add(b);
            total += b;
        }

        // Pilih pakai Roulette Wheel
        float titik = Random.Range(0f, total);
        for (int i = 0; i < allEvents.Count; i++)
        {
            if (titik < bobot[i]) return allEvents[i];
            titik -= bobot[i];
        }
        return null;
    }

    // Event hanya dipilih kalau orang yang terkena memang ada
    private static bool Bisa(GameEvent evt)
    {
        if (evt.Berdurasi && EventBerlangsung.Instance != null && EventBerlangsung.Instance.Ada(evt.eventTitle)) return false;
        if ((evt.kepatuhanDosen != 0f || evt.kegilaanDosen != 0f) && GameManager.Instance.lecturerCount <= 0) return false;
        int perlu = Mathf.Max(evt.korban, evt.mahasiswaMenetap > 0 ? 1 : 0);
        return perlu == 0 || StudentAI.TanpaBintang().Length >= perlu;
    }

    public void TambahKecurigaan(float jumlah)
    {
        kecurigaan += jumlah;
        TrySpawnNaturalInvestigator();
    }

    // Kedatangan natural. Saat Aura Terang ditunda, kecurigaannya tetap tersimpan.
    public void TrySpawnNaturalInvestigator()
    {
        if (kecurigaan < ambangKecurigaan) return;
        if (AuraManager.Instance != null && AuraManager.Instance.Category == AuraManager.AuraCategory.Terang) return;

        kecurigaan -= ambangKecurigaan;
        SpawnInvestigator();
    }

    public void SpawnInvestigator()
    {
        if (Sandbox.TanpaInvestigator) return;

        if (investigatorPrefab != null)
        {
            int totalToSpawn = 1 + investigatorSpawnBonus; // Total spawn = 1 + bonus penalti

            for (int i = 0; i < totalToSpawn; i++)
            {
                if (MakhlukAI.TakutiSatu()) continue; // Makhluk penjaga mengusirnya
                Vector3 spawnPos = new Vector3(-1.5f + Random.Range(-3f, 3f), -12f - (i * 1.5f), 0f); // Datang dari selatan
                Instantiate(investigatorPrefab, spawnPos, Quaternion.identity).GetComponent<InvestigatorAI>().MunculPelan();
            }

            Debug.LogWarning($"INVESTIGATOR DATANG! Total: {totalToSpawn} (Bonus: {investigatorSpawnBonus})");
        }
    }
}