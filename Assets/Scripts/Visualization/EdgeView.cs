using TMPro;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class EdgeView : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private float edgeWidth = 0.025f;
    [SerializeField] private float vertexRadius = 0.35f;
    [SerializeField] private int curveSegments = 24;

    [Header("Arrow")]
    [SerializeField] private Transform arrowTransform;
    [SerializeField] private float arrowLength = 0.2f;
    [SerializeField] private float arrowOffset = 0.02f;

    [Header("Loop")]
    [SerializeField] private float loopWidth = 0.75f;
    [SerializeField] private float loopHeight = 1.0f;
    [SerializeField] private float loopSpacing = 0.35f;

    [Header("Weight")]
    [SerializeField] private TMP_Text weightText;

    private Color defaultLineColor;
    private Color defaultArrowColor;
    private SpriteRenderer arrowRenderer;

    private LineRenderer lineRenderer;
    private VertexView from;
    private VertexView to;
    private bool isDirected;

    private float curveOffset;
    private int loopIndex;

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

        defaultLineColor = lineRenderer.startColor;

        if (arrowTransform != null)
        {
            arrowRenderer = arrowTransform.GetComponent<SpriteRenderer>();
            if (arrowRenderer != null)
                defaultArrowColor = arrowRenderer.color;
        }
    }

    public void Initialize(Graph.Edge edge, VertexView fromVertex, VertexView toVertex, bool directed,
        float curve = 0f, int loop = 0, float loopSpacingValue = 0.35f)
    {
        Content = edge;
        from = fromVertex;
        to = toVertex;
        isDirected = directed;

        curveOffset = curve;
        loopIndex = loop;
        loopSpacing = loopSpacingValue;

        if (weightText != null)
            weightText.text = edge.Weight.HasValue ? edge.Weight.Value.ToString() : string.Empty;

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

        DrawEdge(start, end);
    }

    private void DrawEdge(Vector3 start, Vector3 end)
    {
        Vector3 direction = end - start;
        float distance = direction.magnitude;

        if (distance < 0.001f)
            return;

        direction /= distance;

        Vector3 perpendicular = new Vector3(-direction.y, direction.x, 0f);
        Vector3 control = (start + end) * 0.5f + perpendicular * curveOffset;

        float trim = Mathf.Clamp(vertexRadius / distance, 0.05f, 0.35f);

        Vector3 curveStart;
        Vector3 curveEnd;
        Vector3 tangent;

        if (Mathf.Abs(curveOffset) < 0.001f)
        {
            curveStart = start + direction * vertexRadius;
            curveEnd = end - direction * vertexRadius;
            tangent = direction;
        }
        else
        {
            curveStart = GetQuadraticPoint(start, control, end, trim);
            curveEnd = GetQuadraticPoint(start, control, end, 1f - trim);
            tangent = GetQuadraticTangent(start, control, end, 1f - trim).normalized;
        }

        if (isDirected && arrowTransform != null)
        {
            UpdateArrow(curveEnd, tangent);
            curveEnd -= tangent * arrowLength;
        }
        else if (arrowTransform != null)
        {
            arrowTransform.gameObject.SetActive(false);
        }

        if (Mathf.Abs(curveOffset) < 0.001f)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, curveStart);
            lineRenderer.SetPosition(1, curveEnd);
        }
        else
        {
            lineRenderer.positionCount = curveSegments + 1;

            for (int i = 0; i <= curveSegments; i++)
            {
                float t = (float)i / curveSegments;
                Vector3 point = GetQuadraticPoint(start, control, end, Mathf.Lerp(trim, 1f - trim, t));

                if (i == curveSegments && isDirected)
                    point = curveEnd;

                lineRenderer.SetPosition(i, point);
            }
        }

        if (weightText != null)
            weightText.transform.position = Mathf.Abs(curveOffset) < 0.001f ? (curveStart + curveEnd) * 0.5f : GetQuadraticPoint(start, control, end, 0.5f);
    }

    private void DrawLoop(Vector3 center)
    {
        float width = loopWidth + loopIndex * loopSpacing;
        float height = loopHeight + loopIndex * loopSpacing;

        // Начало и конец петли находятся возле верхней части вершины.
        Vector3 start = center + new Vector3(-vertexRadius * 0.65f, vertexRadius * 0.45f, 0f);
        Vector3 end = center + new Vector3(vertexRadius * 0.65f, vertexRadius * 0.45f, 0f);

        Vector3 control1 = center + new Vector3(-width, height, 0f);
        Vector3 control2 = center + new Vector3(width, height, 0f);

        Vector3 tangent = GetCubicTangent(start, control1, control2, end, 1f).normalized;

        Vector3 lineEnd = end;

        if (isDirected && arrowTransform != null)
        {
            UpdateArrow(end, tangent);
            lineEnd -= tangent * arrowLength;
        }
        else if (arrowTransform != null)
        {
            arrowTransform.gameObject.SetActive(false);
        }

        lineRenderer.positionCount = curveSegments + 1;

        for (int i = 0; i <= curveSegments; i++)
        {
            float t = (float)i / curveSegments;
            Vector3 point = GetCubicPoint(start, control1, control2, end, t);

            if (i == curveSegments && isDirected)
                point = lineEnd;

            lineRenderer.SetPosition(i, point);
        }

        if (weightText != null)
            weightText.transform.position = GetCubicPoint(start, control1, control2, end, 0.5f) + Vector3.up * 0.15f;
    }

    private void UpdateArrow(Vector3 tip, Vector3 direction)
    {
        if (arrowTransform == null)
            return;

        arrowTransform.gameObject.SetActive(true);

        Vector3 position = tip - direction * (arrowOffset + arrowLength * 0.5f);
        Quaternion rotation = Quaternion.LookRotation(Vector3.forward, direction);

        arrowTransform.SetPositionAndRotation(position, rotation);
    }

    private Vector3 GetQuadraticPoint(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    private Vector3 GetQuadraticTangent(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        return 2f * (1f - t) * (b - a) + 2f * t * (c - b);
    }

    private Vector3 GetCubicPoint(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    private Vector3 GetCubicTangent(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return 3f * u * u * (b - a) + 6f * u * t * (c - b) + 3f * t * t * (d - c);
    }

    public void SetSelected(bool selected)
    {
        Color color = selected ? new Color(0.85f, 0.60f, 0.21f) : defaultLineColor;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;

        if (arrowRenderer != null)
            arrowRenderer.color = selected ? new Color(0.85f, 0.60f, 0.21f) : defaultArrowColor;
    }

    public float GetScreenDistance(Vector2 screenPoint, Camera camera)
    {
        if (lineRenderer == null || camera == null || lineRenderer.positionCount < 2)
            return float.MaxValue;

        Vector3 previous = camera.WorldToScreenPoint(lineRenderer.GetPosition(0));
        float minDistance = float.MaxValue;

        for (int i = 1; i < lineRenderer.positionCount; i++)
        {
            Vector3 current = camera.WorldToScreenPoint(lineRenderer.GetPosition(i));
            minDistance = Mathf.Min(minDistance, DistanceToSegment(screenPoint, previous, current));
            previous = current;
        }

        return minDistance;
    }

    private float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float length = ab.sqrMagnitude;

        if (length < 0.001f)
            return Vector2.Distance(point, a);

        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / length);
        return Vector2.Distance(point, a + ab * t);
    }
}
