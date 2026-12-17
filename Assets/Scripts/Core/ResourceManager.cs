using UnityEngine;
using System;

public class ResourceManager : MonoBehaviour
{
    public void SetData(int savedMoney, int savedHuman)
    {
        Money = savedMoney;
        HumanCount = savedHuman;
        OnResourceChanged?.Invoke();
    }
    public static ResourceManager Instance { get; private set; }

    [SerializeField] private int startingMoney = 100;
    [SerializeField] private int startingHuman = 0;

    public int Money { get; private set; }
    public int HumanCount { get; private set; }

    public event Action OnResourceChanged;

    // Akumulasi untuk laporan harian
    public int TotalMasuk { get; private set; }
    public int TotalKeluar { get; private set; }
    public int TotalGaji { get; private set; }

    public void BayarGaji(int jumlah)
    {
        if (Sandbox.Gratis) return;
        TotalGaji += jumlah;
        ForceSpendMoney(jumlah);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {
        Money = startingMoney;
        HumanCount = startingHuman;
        OnResourceChanged?.Invoke();
    }

    private int hutangSuap;
    public int HutangSuap // Sisa yang harus dikembalikan ke penyuap
    {
        get => hutangSuap;
        set { hutangSuap = value; OnResourceChanged?.Invoke(); }
    }
    public int HariSuap { get; set; } // Hari terakhir mengambil uang suapan (0 = belum pernah)

    // pendapatan = false untuk uang yang tidak dipotong penyuap (pinjaman, pengembalian, suapan itu sendiri)
    public void AddMoney(int amount, bool pendapatan = true)
    {
        if (pendapatan && amount > 0 && HutangSuap > 0)
        {
            int potong = Aturan.PotonganSuap(amount, HutangSuap);
            HutangSuap -= potong;
            amount -= potong;
        }
        Money += amount;
        TotalMasuk += amount;
        OnResourceChanged?.Invoke();
    }

    public void RemoveHuman(int amount)
    {
        HumanCount = Mathf.Max(0, HumanCount - amount);
        OnResourceChanged?.Invoke();
    }
    public bool SpendMoney(int amount)
    {
        if (Sandbox.Gratis) return true;

        if (Money >= amount && amount >= 0) // Biaya gak minus
        {
            Money -= amount;
            TotalKeluar += amount;
            if (Money < 0) Money = 0;
            OnResourceChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void ForceSpendMoney(int amount)
    {
        if (Sandbox.Gratis) return;

        Money -= amount;
        TotalKeluar += amount;
        OnResourceChanged?.Invoke();
    }

    public void AddHuman(int amount)
    {
        HumanCount += amount;
        OnResourceChanged?.Invoke();
    }
}