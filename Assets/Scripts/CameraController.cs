using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float dragSpeed = 1f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 2f;
    [SerializeField] private float maxZoom = 20f;

    private Camera cam;
    private Vector3 previousMousePosition;
    private bool isPanning;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        HandleMovement();
        HandleZoom();
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null || Mouse.current == null)
            return false;

        PointerEventData eventData = new(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            if (result.gameObject.GetComponentInParent<Slider>() != null ||
                result.gameObject.GetComponentInParent<Scrollbar>() != null ||
                result.gameObject.GetComponentInParent<TMP_InputField>() != null)
                return true;
        }

        return false;
    }

    private void HandleMovement()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsPointerOverUI())
            {
                isPanning = false;
                return;
            }

            Vector2 mousePosition = Mouse.current.position.ReadValue();
            Vector3 screenPosition = new(mousePosition.x, mousePosition.y, -cam.transform.position.z);
            Vector3 worldPosition = cam.ScreenToWorldPoint(screenPosition);

            isPanning = Physics2D.OverlapPoint(worldPosition) == null;
            previousMousePosition = mousePosition;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            isPanning = false;

        if (!isPanning || !Mouse.current.leftButton.isPressed)
            return;

        if (IsPointerOverUI())
        {
            isPanning = false;
            return;
        }

        Vector2 currentMousePosition = Mouse.current.position.ReadValue();
        Vector2 delta = currentMousePosition - (Vector2)previousMousePosition;

        Vector3 movement = new(delta.x, delta.y, 0f);
        movement *= cam.orthographicSize * 2f / Screen.height;
        transform.position -= movement * dragSpeed;

        previousMousePosition = currentMousePosition;
    }

    private void HandleZoom()
    {
        if (Mouse.current == null || IsPointerOverUI())
            return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        cam.orthographicSize -= scroll * zoomSpeed * 0.01f;
        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
    }
}