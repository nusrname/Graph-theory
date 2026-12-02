using System.Collections.Generic;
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
    private Graph currentGraph;

    private GraphLayout graphLayout;

    private readonly Dictionary<string, VertexView> vertexViews = new();

    private void Awake()
    {
        graphLayout = new GraphLayout(layoutIterations, layoutSpacing);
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

        // Создание вершин.
        Dictionary<string, Vector2> positions = graphLayout.CalculateLayout(graph);

        foreach (var vertex in vertices)
        {
            VertexView view = Instantiate(vertexPrefab, parent);
            view.Initialize(vertex, positions[vertex.Id]);
            vertexViews.Add(vertex.Id, view);
        }

        // Создание рёбер.
        foreach (Graph.Edge edge in graph.GetUniqueEdges())
        {
            if (!vertexViews.TryGetValue(edge.From, out VertexView from) || (!vertexViews.TryGetValue(edge.To, out VertexView to)))
                continue;

            EdgeView edgeView = Instantiate(edgePrefab, parent);
            edgeView.Initialize(edge, from, to, graph.IsDirected);
        }
    }

    public void Relayout()
    {
        if (currentGraph == null)
            return;

        Dictionary<string, Vector2> positions = graphLayout.CalculateLayout(currentGraph);

        foreach (var pair in positions)
        {
            if (vertexViews.TryGetValue(pair.Key, out VertexView view))
                view.SetPosition(pair.Value);
        }
    }

    public void Clear()
    {
        vertexViews.Clear();

        Transform parent = graphParent != null ? graphParent : transform;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }
}