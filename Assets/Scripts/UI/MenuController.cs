using UnityEngine;
using UnityEngine.SceneManagement;

// Tombol di layar Game Over dan menu Pause
public class MenuController : MonoBehaviour
{
    public void MainLagi() => Pindah("Gameplay");

    public void MenuUtama()
    {
        if (SedangBermain) Konfirmasi.Tampil("Kembali ke menu utama?\nKemajuan yang belum disimpan akan hilang.", "Ke Menu", () => Pindah("MainMenu"));
        else Pindah("MainMenu");
    }

    private static bool SedangBermain => GameManager.Instance != null && !GameManager.Instance.IsGameOver;

    public void Keluar() => Konfirmasi.Tampil(
        SedangBermain ? "Keluar dari game?\nKemajuan yang belum disimpan akan hilang." : "Keluar dari game?", "Keluar", Tutup);

    private static void Tutup()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Pindah(string scene)
    {
        Time.timeScale = 1f; // Game over / pause menghentikan waktu
        SceneManager.LoadScene(scene);
    }
}
