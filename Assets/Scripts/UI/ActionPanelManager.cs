using UnityEngine;
using UnityEngine.InputSystem;

public class ActionPanelManager : MonoBehaviour
{
    public GameObject actionPanel; // Tempat naruh Panel UI-nya
    private bool isPanelOpen = false;

    private void Start()
    {
        if (actionPanel != null) actionPanel.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.Instance != null &&
                   (GameManager.Instance.IsEventActive || GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver))
            return;

        // Baca input Q
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame && !Konfirmasi.Terbuka)
        {
            TogglePanel();
        }
    }

    public void TogglePanel()
    {
        if (actionPanel == null) return;
        bool buka = !actionPanel.activeSelf;
        if (buka)
        {
            GameManager gm = GameManager.Instance;
            if (!KunciTab.Bebas || (gm != null && (gm.IsEventActive || gm.IsPaused || gm.IsGameOver))) return;
        }
        isPanelOpen = buka;
        actionPanel.SetActive(buka);
    }

    public void ClosePanel()
    {
        if (actionPanel != null)
        {
            isPanelOpen = false;
            actionPanel.SetActive(false);
        }
    }
}