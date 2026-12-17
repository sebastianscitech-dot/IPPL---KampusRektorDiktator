using UnityEngine;
using System;

public class ExposureManager : MonoBehaviour
{
    public static ExposureManager Instance { get; private set; }

    [SerializeField] private float currentExposure = 0f;
    [SerializeField] private float ratePerInvestigator = 0.5f;

    public float Exposure => currentExposure;
    public bool Terungkap { get; set; } // Sudah pernah ada Investigator
    private int activeInvestigators = 0;

    public event Action<float> OnExposureChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Update()
    {
        if (GameManager.Instance != null &&
           (GameManager.Instance.IsEventActive || GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver))
            return;

        if (activeInvestigators > 0 && currentExposure < 100f)
        {
            currentExposure += ratePerInvestigator * activeInvestigators * (1f - StaffAI.RedamEksposur) * Time.deltaTime;
            currentExposure = Mathf.Clamp(currentExposure, 0f, 100f);
            OnExposureChanged?.Invoke(currentExposure);
        }
    }

    public void SetData(float savedExposure)
    {
        currentExposure = Mathf.Clamp(savedExposure, 0f, 100f);
        if (currentExposure > 0f) Terungkap = true;
        OnExposureChanged?.Invoke(currentExposure);
    }

    public void RegisterInvestigator()
    {
        activeInvestigators++;
        Terungkap = true;
    }
    public void UnregisterInvestigator() => activeInvestigators = Mathf.Max(0, activeInvestigators - 1);
    public void ReduceExposure(float amount)
    {
        currentExposure = Mathf.Clamp(currentExposure - amount, 0f, 100f);
        OnExposureChanged?.Invoke(currentExposure);
    }
}