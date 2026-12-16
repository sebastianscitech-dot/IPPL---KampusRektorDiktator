using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardSelection : MonoBehaviour, IPointerClickHandler
{
    // Tipe Kartu (Dosen atau Staff)
    public enum CardType { Lecturer, Staff }
    public CardType type;

    // Data Dosen
    public LecturerData lecturerData;
    public LecturerAI activeLecturer;

    // Data Staff (TAMBAHAN)
    public StaffData staffData;
    public StaffAI activeStaff;

    public ManagePanelUI managePanel;

    private Image background;
    public Color normalColor = Color.white;
    public Color selectedColor = Color.yellow;

    private void Awake()
    {
        background = GetComponent<Image>();
        if (background != null) normalColor = background.color;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (type == CardType.Lecturer)
        {
            if (activeLecturer != null) managePanel.SelectActiveLecturer(activeLecturer, this);
            else if (lecturerData != null) managePanel.SelectCandidate(lecturerData, this);
        }
        else if (type == CardType.Staff)
        {
            if (activeStaff != null) managePanel.SelectActiveStaff(activeStaff, this);
            else if (staffData != null) managePanel.SelectStaffCandidate(staffData, this);
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (background != null)
            background.color = isSelected ? selectedColor : normalColor;
    }
}