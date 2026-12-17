using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Hanya satu tab (Bangun, Kelola, Aksi) yang boleh terbuka; selama itu Next Phase terkunci
public class KunciTab : MonoBehaviour
{
    public static KunciTab Instance { get; private set; }

    public ManagePanelManager manage;
    public ActionPanelManager actions;
    public InteraksiUI interaksi;
    public Button btnBangun, btnKelola, btnAksi, btnNext;

    private static readonly Color Aktif = new Color(1f, 0.8f, 0.3f);

    private static bool Bangun => BuildManager.Instance != null && BuildManager.Instance.isBuildMode;
    private bool Kelola => manage.managePanel.activeSelf;
    private bool Aksi => actions.actionPanel.activeSelf;

    public static bool Bebas => Instance == null
        || !(Bangun || Instance.Kelola || Instance.Aksi || Instance.interaksi.panel.activeSelf);

    public static bool KelolaTerbuka => Instance != null && Instance.Kelola;
    public static bool AksiTerbuka => Instance != null && Instance.Aksi;

    private void Awake() => Instance = this;

    private void LateUpdate()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        bool tertahan = gm.IsEventActive || gm.IsPaused || gm.IsGameOver;
        bool bebas = Bebas;

        Atur(btnBangun, Bangun, !tertahan && (Bangun || bebas));
        Atur(btnKelola, Kelola, !tertahan && (Kelola || bebas));
        Atur(btnAksi, Aksi, !tertahan && (Aksi || bebas));
        btnNext.interactable = !tertahan && bebas;
    }

    private static void Atur(Button tombol, bool terbuka, bool bisa)
    {
        tombol.interactable = bisa;
        tombol.GetComponentInChildren<TMP_Text>(true).color = terbuka ? Aktif : bisa ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }
}
