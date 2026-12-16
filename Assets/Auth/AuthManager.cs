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
        if (btnLanjutkan != null) btnLanjutkan.interactable = System.IO.File.Exists(SaveSystem.LokasiSave);
    }

    public void Lanjutkan()
    {
        Sandbox.Atur(false);
        SaveSystem.muatSaatMulai = true;
        SceneManager.LoadScene("Gameplay");
    }

    public void Keluar()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void MulaiSandbox()
    {
        Sandbox.Atur(true);
        SaveSystem.muatSaatMulai = false;
        SceneManager.LoadScene("Gameplay");
    }

    public void Login()
    {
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
    }
}