// Keadaan mode Sandbox. Diatur dari menu utama, tidak pernah ikut disimpan.
public static class Sandbox
{
    public const int UangTakTerbatas = 999999;
    public static bool Aktif;
    public static bool TanpaInvestigator;
    public static bool TakTerbatas; // Semua biaya gratis
    public static bool BisaKalah;   // Game over dinyalakan lagi

    public static bool Gratis => Aktif && TakTerbatas;

    public static void Atur(bool aktif)
    {
        Aktif = aktif;
        TanpaInvestigator = false;
        TakTerbatas = true;
        BisaKalah = false;
    }
}
