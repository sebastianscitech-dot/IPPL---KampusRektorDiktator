using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro; // Untuk Input Field

public class AuthManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField inputNama;

    public Button btnLanjutkan;

    private void Start()
    {
        inputNama.text = PlayerPrefs.GetString("RektorName", "");
        if (btnLanjutkan != null) btnLanjutkan.interactable = SaveSystem.AdaSave;

        AkunUI.PasangTombol();
        if (Akun.SudahMasuk && Akun.Terpasang) Akun.CekHak((punya, pesan) => { });

        // Tawaran Sandbox muncul sekali setiap game dibuka, selama belum dibeli
        if (!sudahDitawari && !Akun.PunyaSandbox) AkunUI.Tampil(MulaiSandbox);
        sudahDitawari = true;
    }

    private static bool sudahDitawari;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTawaran() => sudahDitawari = false;

    public void Lanjutkan() => PilihSlot.Tampil("Lanjutkan dari slot mana?", PilihSlot.Mode.Muat, slot =>
    {
        SaveSystem.Slot = slot;
        Sandbox.Atur(false);
        SaveSystem.muatSaatMulai = true;
        SceneManager.LoadScene("Gameplay");
    });

    public void Keluar() => Konfirmasi.Tampil("Keluar dari game?", "Keluar", Tutup);

    private static void Tutup()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void MulaiSandbox()
    {
        // Sandbox harus dibeli. Di Unity Editor tetap terbuka selama server belum dipasang, untuk pengembangan.
        if (!Akun.PunyaSandbox && !(Application.isEditor && !Akun.Terpasang))
        {
            AkunUI.Tampil(MulaiSandbox);
            return;
        }

        Sandbox.Atur(true);
        SaveSystem.muatSaatMulai = false;
        SceneManager.LoadScene("Gameplay");
    }

    // Tombol Mulai Baru: pilih slot dulu
    public void Login() => PilihSlot.Tampil("Mulai baru di slot mana?", PilihSlot.Mode.Baru, slot =>
    {
        SaveSystem.Slot = slot;
        Sandbox.Atur(false);
        SaveSystem.muatSaatMulai = false;

        // Ambil teks dari input field
        string namaRektor = inputNama.text;

        // Kalau kosong, kasih nama default
        if (string.IsNullOrEmpty(namaRektor))
        {
            namaRektor = "Rektor Abadi";
        }

        // Simpan nama ke PlayerPrefs (memori lokal Unity)
        PlayerPrefs.SetString("RektorName", namaRektor);
        PlayerPrefs.Save();

        Debug.Log($"Login Sukses sebagai: {namaRektor}");

        // Pindah ke Scene Gameplay
        SceneManager.LoadScene("Gameplay");
    });
}