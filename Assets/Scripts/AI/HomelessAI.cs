using UnityEngine;

// Orang yang menjadikan kampus rumahnya: hanya berkeliling
public class HomelessAI : HumanAI
{
    protected override bool Pulang(GameManager.GamePhase fase) => false; // Kampus rumahnya

    protected override Vector2 PilihTujuan(GameManager.GamePhase fase)
    {
        if (Building.Semua.Count > 0 && Random.value < 0.5f)
            return DiDalam(Building.Semua[Random.Range(0, Building.Semua.Count)]);
        return Vector2.ClampMagnitude(Sekitar(), 10f);
    }
}
