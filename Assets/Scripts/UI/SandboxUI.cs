using TMPro;
using UnityEngine;

// Panel pengatur di mode Sandbox
public class SandboxUI : MonoBehaviour
{
    public GameObject tombolBuka;
    public GameObject panel;
    public TMP_Text textInvestigator;

    private void Start()
    {
        tombolBuka.SetActive(Sandbox.Aktif);
        panel.SetActive(false);
        if (Sandbox.Aktif) Invoke(nameof(IsiUang), 0.1f); // Setelah ResourceManager.Start
    }

    private void IsiUang() => ResourceManager.Instance.SetData(Sandbox.UangTakTerbatas, ResourceManager.Instance.HumanCount);

    public void Toggle()
    {
        panel.SetActive(!panel.activeSelf);
        Gambar();
    }

    private void Gambar() => textInvestigator.text = Sandbox.TanpaInvestigator ? "Investigator: MATI" : "Investigator: hidup";

    public void TambahMahasiswa()
    {
        Instantiate(GameManager.Instance.studentPrefab, (Vector3)(Random.insideUnitCircle * 3f), Quaternion.identity);
        ResourceManager.Instance.AddHuman(1);
    }

    public void TambahDosen()
    {
        var rm = RecruitmentManager.Instance;
        rm.PendingLecturers.Add(LecturerData.GenerateRandomLecturer(GameManager.Instance.CurrentDay, false));
        rm.ProcessPendingHires();
    }

    public void TambahStaf()
    {
        var rm = RecruitmentManager.Instance;
        rm.PendingStaff.Add(StaffData.GenerateRandomStaff(GameManager.Instance.CurrentDay));
        rm.ProcessPendingHires();
    }

    public void TambahHomeless() =>
        Instantiate(AksiTambahan.Instance.homelessPrefab, (Vector3)(Random.insideUnitCircle * 3f), Quaternion.identity);

    public void AuraNaik() => AuraManager.Instance.AddAura(10f);
    public void AuraTurun() => AuraManager.Instance.AddAura(-10f);

    public void PicuEvent()
    {
        panel.SetActive(false);
        GameManager.Instance.PicuEvent();
    }

    public void ToggleInvestigator()
    {
        Sandbox.TanpaInvestigator = !Sandbox.TanpaInvestigator;
        if (Sandbox.TanpaInvestigator)
            foreach (var i in FindObjectsByType<InvestigatorAI>(FindObjectsInactive.Exclude)) Destroy(i.gameObject);
        Gambar();
    }
}
