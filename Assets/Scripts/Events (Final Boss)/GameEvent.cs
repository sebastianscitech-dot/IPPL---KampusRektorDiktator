using UnityEngine;

[CreateAssetMenu(fileName = "NewEvent", menuName = "ITK/Game Event")]
public class GameEvent : ScriptableObject
{
    public string eventTitle;
    [TextArea] public string description;

    // Netral dan Langka bisa muncul kapan saja; Terang/Gelap baru muncul setelah Aura sejauh ambangAura
    public enum Jalur { Netral, Terang, Gelap, Langka }
    public Jalur jalur;
    public float ambangAura = 10f;
    public float baseWeight = 1f;

    [Header("Dampak Event (Impact)")] // TAMBAHAN BARU
    public float auraImpact;    // Contoh: +10 atau -15
    public int moneyImpact;     // Contoh: +50 (untung) atau -30 (rugi)
    public float kecurigaanImpact;

    [Header("Pilihan (kosongkan Pilihan B kalau event tidak punya pilihan)")]
    public string teksPilihanA;  // Dampaknya = field di atas
    public string teksPilihanB;
    public float auraB;
    public int uangB;
    public float kecurigaanB;

    [Header("Efek khusus (hanya Pilihan A)")]
    public int pinjaman;          // Uang pinjaman dari orang tak terpercaya, kembali +20%
    public int korban;            // Mahasiswa yang dikorbankan
    public int mahasiswaMenetap;  // Mahasiswa yang menginap tanpa disuruh selama durasi event
    public float kepatuhanDosen;
    public float kegilaanDosen;
    public bool investigatorDatang;

    [Header("Event beberapa hari (durasi 0 = sekali jadi). Berlaku kalau memilih Pilihan A")]
    public int durasiMin;
    public int durasiMaks;
    public float pengaliUKT = 1f;
    public int biayaPerBangunan;
    public float auraHarian;

    public bool Berdurasi => durasiMaks > 0;
}