using UnityEngine;

public class GraphController : MonoBehaviour
{
    public Graph CurrentGraph { get; private set; }

    [SerializeField] private GraphFileManager fileManager;
    [SerializeField] private GraphRenderer graphRenderer;

    private void OnEnable()
    {
        if (fileManager != null)
            fileManager.OnGraphLoaded += SetGraph;
    }

    private void OnDisable()
    {
        if (fileManager != null)
            fileManager.OnGraphLoaded -= SetGraph;
    }

    public void SetGraph(Graph graph)
    {
        if (graph == null)
            return;

        if (graphRenderer == null)
        {
            Debug.LogError("GraphRenderer не назначен.");
            return;
        }

        CurrentGraph = graph;
        graphRenderer.Render(graph);

        Debug.Log($"Текущий граф обновлён. Вершины: {graph.VertexCount}, рёбра: {graph.EdgeCount}");
    }
}