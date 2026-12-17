using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Target")]
    public Transform rektorTarget;

    [Header("Follow Settings")]
    [SerializeField] private float smoothTime = 0.15f;
    private Vector3 cameraVelocity = Vector3.zero;

    [Header("Freecam Settings")]
    [SerializeField] private float freecamSpeed = 10f;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 3f;
    [SerializeField] private float maxZoom = 15f;

    [SerializeField] private float zoomGerak = 1.5f; // Mundur sedikit selagi Rektor berlari

    private Camera cam;
    private float zoomDasar, tambahan, kecepatanZoom;
    private Rigidbody2D rbRektor;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        zoomDasar = cam.orthographicSize;
    }

    private void Update()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (scroll != 0)
        {
            zoomDasar = Mathf.Clamp(zoomDasar - scroll * zoomSpeed * 0.1f, minZoom, maxZoom);
        }
    }

    // Pandangan berhenti di tepi peta; sisi bawah diberi kelonggaran karena tertutup HUD
    private void BatasiKePeta()
    {
        Rect k = PetaKampus.Kotak;
        float t = cam.orthographicSize, l = t * cam.aspect;
        Vector3 p = transform.position;
        p.x = Jepit(p.x, k.xMin - 1f + l, k.xMax + 1f - l);
        p.y = Jepit(p.y, k.yMin - t * 0.45f + t, k.yMax + 1f - t);
        transform.position = p;
    }

    private static float Jepit(float x, float min, float maks) => min > maks ? (min + maks) * 0.5f : Mathf.Clamp(x, min, maks);

    private void LateUpdate()
    {
        bool isBuildMode = BuildManager.Instance != null && BuildManager.Instance.isBuildMode;

        if (isBuildMode)
        {
            Vector2 moveInput = Vector2.zero;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1;

            Vector3 moveDir = new Vector3(moveInput.x, moveInput.y, 0).normalized;
            Vector3 p = transform.position + moveDir * freecamSpeed * Time.deltaTime;
            transform.position = p;
        }
        else
        {
            if (rektorTarget != null)
            {
                Vector3 targetPos = new Vector3(rektorTarget.position.x, rektorTarget.position.y, -10f);
                transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref cameraVelocity, smoothTime);
            }
        }

        if (rbRektor == null && rektorTarget != null) rbRektor = rektorTarget.GetComponent<Rigidbody2D>();
        bool lari = !isBuildMode && rbRektor != null && rbRektor.linearVelocity.magnitude > 4f;
        tambahan = Mathf.SmoothDamp(tambahan, lari ? zoomGerak : 0f, ref kecepatanZoom, 0.4f);
        cam.orthographicSize = zoomDasar + tambahan;

        BatasiKePeta();
    }
}