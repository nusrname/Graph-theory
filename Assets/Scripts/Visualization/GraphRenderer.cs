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

    private readonly Dictionary<string, VertexView> vertexViews = new();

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

        Transform parent = graphParent != null ? graphParent : transform;
        List<Graph.Vertex> vertices = graph.GetVertices();

        // Создание вершин.
        for (int i = 0; i < vertices.Count; i++)
        {
            Graph.Vertex vertex = vertices[i];
            float angle = 2f * Mathf.PI * i / vertices.Count;
            Vector2 position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * layoutRadius;

            VertexView view = Instantiate(vertexPrefab, parent);
            view.Initialize(vertex, position);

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

    public void Clear()
    {
        vertexViews.Clear();

        Transform parent = graphParent != null ? graphParent : transform;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }
}