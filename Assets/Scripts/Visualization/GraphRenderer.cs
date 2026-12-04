using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GraphRenderer : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private VertexView vertexPrefab;
    [SerializeField] private EdgeView edgePrefab;

    [Header("Hierarchy")]
    [SerializeField] private Transform graphParent;

    [Header("Layout")]
    [SerializeField] private float layoutRadius = 4f;
    [SerializeField] private int layoutIterations = 200;
    [SerializeField] private float layoutSpacing = 4f;

    [Header("Edge Layout")]
    [SerializeField] private float edgeCurveOffset = 0.6f;
    [SerializeField] private float loopSpacing = 0.35f;

    private Graph currentGraph;
    private GraphLayout graphLayout;

    private Dictionary<string, VertexView> vertexViews = new();
    private Dictionary<(string from, string to), EdgeView> edgeViews = new();

    private void Awake()
    {
        graphLayout = new GraphLayout(layoutIterations, layoutSpacing, 0.03f, 10f);
    }

    public void Render(Graph graph)
    {
        if (graph == null)
            return;

        if (vertexPrefab == null || edgePrefab == null)
        {
            Debug.LogError("Не назначены префабы вершин или рёбер.");
            return;
        }

        Clear();
        currentGraph = graph;

        Transform parent = graphParent != null ? graphParent : transform;
        List<Graph.Vertex> vertices = graph.GetVertices();
        Dictionary<string, Vector2> positions = graphLayout.CalculateLayout(graph);

        foreach (var vertex in vertices)
        {
            VertexView view = Instantiate(vertexPrefab, parent);
            view.Initialize(vertex, positions[vertex.Id]);
            vertexViews.Add(vertex.Id, view);
        }

        var edges = graph.GetUniqueEdges();
        var bidirectionalPairs = new HashSet<(string, string)>();

        if (graph.IsDirected)
        {
            var edgePairs = new HashSet<(string, string)>();

            foreach (var edge in edges)
                edgePairs.Add((edge.From, edge.To));

            foreach (var edge in edges)
            {
                if (edge.From != edge.To && edgePairs.Contains((edge.To, edge.From)))
                {
                    string a = edge.From;
                    string b = edge.To;

                    if (string.CompareOrdinal(a, b) > 0)
                        (a, b) = (b, a);

                    bidirectionalPairs.Add((a, b));
                }
            }
        }

        var loopCounts = new Dictionary<string, int>();

        foreach (Graph.Edge edge in edges)
        {
            if (!vertexViews.TryGetValue(edge.From, out VertexView from) ||
                !vertexViews.TryGetValue(edge.To, out VertexView to))
                continue;

            EdgeView edgeView = Instantiate(edgePrefab, parent);

            if (edge.From == edge.To)
            {
                loopCounts.TryGetValue(edge.From, out int loopIndex);
                loopCounts[edge.From] = loopIndex + 1;
                edgeView.Initialize(edge, from, to, graph.IsDirected, 0f, loopIndex, loopSpacing);
            }
            else
            {
                string a = edge.From;
                string b = edge.To;

                if (string.CompareOrdinal(a, b) > 0)
                    (a, b) = (b, a);

                float curve = bidirectionalPairs.Contains((a, b)) ? edgeCurveOffset : 0f;
                edgeView.Initialize(edge, from, to, graph.IsDirected, curve);
            }

            edgeViews[GetEdgeKey(edge.From, edge.To)] = edgeView;
        }
    }

    private (string from, string to) GetEdgeKey(string from, string to)
    {
        if (currentGraph != null && !currentGraph.IsDirected && string.CompareOrdinal(from, to) > 0)
            (from, to) = (to, from);

        return (from, to);
    }

    public bool TryGetVertexView(string id, out VertexView view)
    {
        return vertexViews.TryGetValue(id, out view);
    }

    public bool TryGetEdgeView(string from, string to, out EdgeView view)
    {
        return edgeViews.TryGetValue(GetEdgeKey(from, to), out view);
    }

    public EdgeView GetClosestEdge(Vector2 screenPosition, Camera camera, float maxDistance)
    {
        EdgeView closest = null;
        float minDistance = maxDistance;

        foreach (EdgeView edge in edgeViews.Values)
        {
            if (edge == null)
                continue;

            float distance = edge.GetScreenDistance(screenPosition, camera);

            if (distance < minDistance)
            {
                minDistance = distance;
                closest = edge;
            }
        }

        return closest;
    }

    public void Clear()
    {
        vertexViews.Clear();
        edgeViews.Clear();

        Transform parent = graphParent != null ? graphParent : transform;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    public bool RemoveEdge(string from, string to)
    {
        var key = GetEdgeKey(from, to);

        if (!edgeViews.TryGetValue(key, out EdgeView view))
            return false;

        edgeViews.Remove(key);
        Destroy(view.gameObject);
        return true;
    }

    public bool RemoveVertex(string id)
    {
        if (!vertexViews.TryGetValue(id, out VertexView view))
            return false;

        var edgesToRemove = edgeViews
            .Where(pair => pair.Value.Content.From == id || pair.Value.Content.To == id)
            .Select(pair => pair.Key)
            .ToList();

        foreach (var key in edgesToRemove)
        {
            Destroy(edgeViews[key].gameObject);
            edgeViews.Remove(key);
        }

        vertexViews.Remove(id);
        Destroy(view.gameObject);
        return true;
    }
}