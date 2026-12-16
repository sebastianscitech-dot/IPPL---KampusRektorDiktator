using UnityEditor;
using UnityEditor.SceneManagement;

// Tombol Play di editor selalu mulai dari menu utama.
// Matikan lewat menu Game > Play dari Menu Utama kalau mau mengetes satu scene saja.
[InitializeOnLoad]
public static class MulaiDariMenu
{
    private const string Nama = "Game/Play dari Menu Utama";
    private const string Kunci = "KRD.PlayDariMenu";

    static MulaiDariMenu() => Terapkan();

    [MenuItem(Nama)]
    private static void Ganti()
    {
        EditorPrefs.SetBool(Kunci, !EditorPrefs.GetBool(Kunci, true));
        Terapkan();
    }

    private static void Terapkan()
    {
        bool aktif = EditorPrefs.GetBool(Kunci, true);
        EditorSceneManager.playModeStartScene = aktif
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity") : null;
        EditorApplication.delayCall += () => Menu.SetChecked(Nama, aktif);
    }
}
