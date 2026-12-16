using System.Collections.Generic;
using UnityEngine;

// Makhluk mistis penjaga: menakuti satu Investigator lalu menghilang
public class MakhlukAI : HumanAI
{
    public static readonly List<MakhlukAI> Semua = new List<MakhlukAI>();
    private void OnEnable() => Semua.Add(this);
    private void OnDisable() => Semua.Remove(this);

    protected override Vector2 PilihTujuan(GameManager.GamePhase fase) =>
        Building.Semua.Count > 0 ? DiDalam(Building.Semua[Random.Range(0, Building.Semua.Count)]) : Sekitar();

    public static bool TakutiSatu()
    {
        if (Semua.Count == 0) return false;
        MakhlukAI m = Semua[0];
        m.gameObject.SetActive(false);
        Destroy(m.gameObject);
        return true;
    }
}
