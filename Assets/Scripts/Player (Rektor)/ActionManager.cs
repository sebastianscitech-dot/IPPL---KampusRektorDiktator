using UnityEngine;

public class ActionManager : MonoBehaviour
{
    public static ActionManager Instance { get; private set; }
    public int jumlahSuapInv = 0;
    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    // 1. BELI IKLAN
    public void BuyAdsAction()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        RectTransform kotak = Konfirmasi.Buka(460f);
        PilihSlot.Teks(kotak, "Pilih paket iklan", 34f).rectTransform.anchoredPosition = new Vector2(0f, 180f);
        for (int i = 0; i < Aturan.NamaPaket.Length; i++)
        {
            int paket = i;
            int harga = GameManager.Harga(Aturan.HargaPaket(gm.adsCost, gm.totalAds, paket, out _));
            var tombol = PilihSlot.Tombol(kotak, $"{Aturan.NamaPaket[i]}: +{Aturan.TambahPaket[i]} mahasiswa per hari ({harga})",
                new Vector2(0f, 90f - i * 80f), new Vector2(680f, 68f));
            tombol.interactable = Sandbox.Gratis || ResourceManager.Instance.Money >= harga;
            tombol.onClick.AddListener(() =>
            {
                Konfirmasi.Tutup();
                gm.BuyAds(paket);
            });
        }
        PilihSlot.Tombol(kotak, "Batal", new Vector2(0f, -175f), new Vector2(240f, 60f)).onClick.AddListener(Konfirmasi.Tutup);
    }

    // 4A. USIR INVESTIGATOR (BAYAR)
    public int GetBribeCost()
    {
        // Rumus dari kamu: 150 * (jumlahSuapInv * 0.5)
        float calculatedCost = 150f * (jumlahSuapInv * 0.5f);

        // Bulatkan ke atas (Ceil) dan pastikan minimal 150
        int finalCost = Mathf.CeilToInt(calculatedCost);
        return GameManager.Harga(Mathf.Max(150, finalCost));
    }

    public void RemoveInvestigatorPayAction()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        int bribeCost = GetBribeCost(); // Panggil harga dinamis
        InvestigatorAI[] investigators = FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude);

        if (investigators.Length > 0)
        {
            if (ResourceManager.Instance.SpendMoney(bribeCost))
            {
                Destroy(investigators[0].gameObject);
                jumlahSuapInv += 1; // Tambah jumlah suap berhasil
                Debug.Log($"<color=green>Investigator disuap sebesar {bribeCost}!</color>");
            }
            else
            {
                Debug.LogWarning($"Uang tidak cukup! Butuh {bribeCost} untuk menyuap.");
            }
        }
        else
        {
            Debug.LogWarning("Tidak ada Investigator untuk disuap.");
        }
    }

    // 4B. USIR INVESTIGATOR (GRATIS)
    public void RemoveInvestigatorFreeAction()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        InvestigatorAI[] investigators = FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude);

        if (investigators.Length > 0)
        {
            Destroy(investigators[0].gameObject);

            // 50% chance nambah penalti permanen
            if (Random.value <= 0.5f)
            {
                WorldDirectorAI.Instance.investigatorSpawnBonus++;
                Debug.LogError("<color=red>INVESTIGATOR MARAH!</color> Kamu mengusirnya dengan kasar. Investigator berikutnya bertambah 1 secara permanen!");
            }
            else
            {
                Debug.Log("<color=green>Investigator pergi tanpa masalah.</color> Kamu beruntung.");
            }
        }
        else
        {
            Debug.LogWarning("Tidak ada Investigator untuk diusir.");
        }
    }
}