using UnityEngine;
using UnityEngine.SceneManagement;

// Tombol di layar Game Over dan menu Pause
public class MenuController : MonoBehaviour
{
    public void MainLagi() => Pindah("Gameplay");

    public void MenuUtama() => Pindah("MainMenu");

    public void Keluar()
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
