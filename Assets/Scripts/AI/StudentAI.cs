using UnityEngine;

public class StudentAI : HumanAI
{
    protected override Vector2 PilihTujuan(GameManager.GamePhase fase)
    {
        switch (fase)
        {
            case GameManager.GamePhase.Pagi:
            case GameManager.GamePhase.Siang:
                // Kebanyakan kuliah, sebagian nongkrong
                return Random.value < 0.8f
                    ? DiGedung(BuildingType.Kelas)
                    : DiGedung(BuildingType.Kantin, BuildingType.Perpustakaan, BuildingType.Kelas);
            case GameManager.GamePhase.Malam:
                return Random.value < 0.5f ? DiGedung(BuildingType.Kantin) : Sekitar();
            default:
                return Sekitar();
        }
    }
}
