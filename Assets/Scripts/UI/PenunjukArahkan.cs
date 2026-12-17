using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Menjalankan sesuatu saat mouse masuk atau keluar dari elemen UI
public class PenunjukArahkan : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action saatMasuk, saatKeluar;
    public void OnPointerEnter(PointerEventData eventData) => saatMasuk?.Invoke();
    public void OnPointerExit(PointerEventData eventData) => saatKeluar?.Invoke();
}
