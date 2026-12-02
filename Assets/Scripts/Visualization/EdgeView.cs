using TMPro;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class EdgeView : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private float edgeWidth = 0.025f;
    [SerializeField] private float vertexRadius = 0.35f;

    [Header("Arrow")]
    [SerializeField] private Transform arrowTransform;
    [SerializeField] private float arrowLength = 0.2f;
    [SerializeField] private float arrowOffset = 0.02f;

    [Header("Weight")]
    [SerializeField] private TMP_Text weightText;

    private LineRenderer lineRenderer;
    private VertexView from;
    private VertexView to;
    private bool isDirected;

    public Graph.Edge Content { get; private set; }

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();

        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = edgeWidth;
        lineRenderer.endWidth = edgeWidth;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;
        lineRenderer.sortingOrder = 0;
    }

    public void Initialize(Graph.Edge edge, VertexView fromVertex, VertexView toVertex, bool directed)
    {
        Content = edge;
        from = fromVertex;
        to = toVertex;
        isDirected = directed;

        if (weightText != null)
            weightText.text = edge.Weight.HasValue ? edge.Weight.Value.ToString() : string.Empty;

        if (arrowTransform != null)
            arrowTransform.gameObject.SetActive(isDirected);

        UpdateVisual();
    }

    private void LateUpdate()
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (from == null || to == null || lineRenderer == null)
            return;

        Vector3 start = from.transform.position;
        Vector3 end = to.transform.position;

        if (from == to)
        {
            DrawLoop(start);
            return;
        }

        Vector3 direction = end - start;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction.Normalize();

        start += direction * vertexRadius;
        end -= direction * vertexRadius;

        if (isDirected && arrowTransform != null)
        {
            arrowTransform.gameObject.SetActive(true);
            Vector3 arrowPosition = end - direction * (arrowOffset + arrowLength * 0.5f);
            arrowTransform.SetPositionAndRotation(arrowPosition, Quaternion.LookRotation(Vector3.forward, direction));
            end -= direction * arrowLength;
        }
        else if (arrowTransform != null)
            arrowTransform.gameObject.SetActive(false);

        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);

        if (weightText != null)
            weightText.transform.position = (start + end) * 0.5f;
    }

    private void DrawLoop(Vector3 center)
    {
        const int segments = 24;
        const float loopRadius = 0.75f;

        lineRenderer.positionCount = segments + 1;

        for (int i = 0; i <= segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * loopRadius;
            lineRenderer.SetPosition(i, point);
        }

        if (weightText != null)
            weightText.transform.position = center + Vector3.up * (loopRadius + 0.15f);

        // Для петель стрелку пока не отображаем.
        if (arrowTransform != null)
            arrowTransform.gameObject.SetActive(false);
    }
}