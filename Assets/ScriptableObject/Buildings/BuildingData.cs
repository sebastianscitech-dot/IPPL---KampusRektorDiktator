using UnityEngine;

public enum BuildingType { Kelas, Kantin, RuangDosen, Rumah, Lab, Perpustakaan, RuangBawahTanah, KantorRektor }

[CreateAssetMenu(fileName = "NewBuilding", menuName = "ITK/Building Data")]
public class BuildingData : ScriptableObject
{
    public BuildingType type;
    public string buildingName;
    public int cost;
    public Vector2Int size = new Vector2Int(2, 2);
    [Tooltip("Kelas: mahasiswa. Ruang Dosen (Rumah)/Kantor Rektor: dosen+staf. Ruang Disiplin (RuangDosen): dosen.")]
    public int capacity;
    public int auraPerDay;
    public Color warna = Color.white;
    public string keterangan;
}
