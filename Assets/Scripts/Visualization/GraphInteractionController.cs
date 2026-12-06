using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class GraphInteractionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cam;
    [SerializeField] private GraphRenderer graphRenderer;
    [SerializeField] private GraphController graphController;

    [Header("Selection")]
    [SerializeField] private float edgeSelectionRadius = 10f;

    private VertexView selectedVertex;
    private EdgeView selectedEdge;

    private bool isDragging;
    private Vector3 dragOffset;

    public bool IsVisualizing { get; private set; }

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
            BeginInteraction();

        if (isDragging && selectedVertex != null && Mouse.current.leftButton.isPressed)
            DragVertex();

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            EndDrag();

        if (!IsVisualizing && Keyboard.current != null && Keyboard.current.deleteKey.wasPressedThisFrame)
            RemoveSelected();
    }

    private void BeginInteraction()
    {
        if (IsVisualizing)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (graphRenderer == null || graphController == null || graphController.CurrentGraph == null)
            return;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 mousePosition = GetMouseWorldPosition();

        // Сначала проверяем вершины.
        Collider2D hit = Physics2D.OverlapPoint(mousePosition);
        VertexView vertex = hit != null ? hit.GetComponentInParent<VertexView>() : null;

        if (vertex != null)
        {
            SelectVertex(vertex);

            dragOffset = vertex.transform.position - mousePosition;
            isDragging = true;
            return;
        }

        // Если вершина не найдена, проверяем рёбра.
        if (graphRenderer != null)
        {
            EdgeView edge = graphRenderer.GetClosestEdge(screenPosition, cam, edgeSelectionRadius);

            if (edge != null)
            {
                SelectEdge(edge);
                return;
            }
        }

        ClearSelection();
    }

    private void DragVertex()
    {
        Vector3 position = GetMouseWorldPosition() + dragOffset;
        Vector3 localPosition = selectedVertex.transform.parent.InverseTransformPoint(position);
        selectedVertex.SetPosition(localPosition);
    }

    private void EndDrag()
    {
        isDragging = false;
    }

    private void SelectVertex(VertexView vertex)
    {
        ClearSelection();

        selectedVertex = vertex;
        selectedVertex.SetSelected(true);
    }

    private void SelectEdge(EdgeView edge)
    {
        ClearSelection();

        selectedEdge = edge;
        selectedEdge.SetSelected(true);
    }

    public void ClearSelection()
    {
        if (selectedVertex != null)
            selectedVertex.SetSelected(false);

        if (selectedEdge != null)
            selectedEdge.SetSelected(false);

        selectedVertex = null;
        selectedEdge = null;
        isDragging = false;
    }

    public void RemoveSelected()
    {
        if (graphController == null)
            return;

        if (selectedVertex != null)
        {
            string id = selectedVertex.Id;
            ClearSelection();
            graphController.RemoveVertex(id);
        }
        else if (selectedEdge != null)
        {
            Graph.Edge edge = selectedEdge.Content;
            ClearSelection();
            graphController.RemoveEdge(edge.From, edge.To);
        }
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Vector3 screenPosition = new(mousePosition.x, mousePosition.y, -cam.transform.position.z);

        Vector3 worldPosition = cam.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f;

        return worldPosition;
    }

    public void SetVisualizationLock(bool locked)
    {
        IsVisualizing = locked;

        if (locked)
            ClearSelection();
    }
}