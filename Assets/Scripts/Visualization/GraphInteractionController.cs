using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class GraphInteractionController : MonoBehaviour
{
    [SerializeField] private Camera cam;

    private VertexView selectedVertex;
    private Vector3 dragOffset;

    private void Awake()
    {
        if (cam == null)
            cam = Camera.main;
    }

    private void Update()
    {
        if (Mouse.current == null || cam == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
            BeginDrag();

        if (selectedVertex != null && Mouse.current.leftButton.isPressed)
            DragVertex();

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            EndDrag();
    }

    private void BeginDrag()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector3 mousePosition = GetMouseWorldPosition();
        Collider2D hit = Physics2D.OverlapPoint(mousePosition);

        if (hit == null)
            return;

        selectedVertex = hit.GetComponentInParent<VertexView>();

        if (selectedVertex == null)
            return;

        dragOffset = selectedVertex.transform.position - mousePosition;
        selectedVertex.SetSelected(true);
    }

    private void DragVertex()
    {
        Vector3 position = GetMouseWorldPosition() + dragOffset;
        Vector3 localPosition = selectedVertex.transform.parent.InverseTransformPoint(position);

        selectedVertex.SetPosition(localPosition);
    }

    private void EndDrag()
    {
        if (selectedVertex != null)
            selectedVertex.SetSelected(false);

        selectedVertex = null;
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Vector3 screenPosition = new(mousePosition.x, mousePosition.y, -cam.transform.position.z);

        Vector3 worldPosition = cam.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f;

        return worldPosition;
    }
}