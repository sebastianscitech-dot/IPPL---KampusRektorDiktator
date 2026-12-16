// Keadaan mode Sandbox. Diatur dari menu utama, tidak pernah ikut disimpan.
public static class Sandbox
{
    public const int UangTakTerbatas = 999999;
    public static bool Aktif;
    public static bool TanpaInvestigator;

    public static void Atur(bool aktif)
    {
        Aktif = aktif;
        TanpaInvestigator = false;
    }
}
