using UnityEngine;

public class GraphController : MonoBehaviour
{
    public Graph CurrentGraph { get; private set; }

    [SerializeField] private GraphFileManager fileManager;
    [SerializeField] private GraphRenderer graphRenderer;
    public event System.Action OnGraphChanged;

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
        if (graph == null || graphRenderer == null)
            return;

        CurrentGraph = graph;
        Refresh();

        Debug.Log($"Граф загружен: {graph.VertexCount} вершин, {graph.EdgeCount} рёбер.");
    }

    public bool AddVertex(string id)
    {
        if (CurrentGraph == null)
        {
            CurrentGraph = new Graph();
            return AddVertex(id);
        }

        if (string.IsNullOrWhiteSpace(id))
            return false;

        if (!CurrentGraph.AddVertex(id.Trim()))
            return false;

        Refresh();
        return true;
    }

    public bool RemoveVertex(string id)
    {
        if (CurrentGraph == null || string.IsNullOrWhiteSpace(id))
            return false;

        id = id.Trim();

        if (!CurrentGraph.RemoveVertex(id))
            return false;

        graphRenderer.RemoveVertex(id);
        OnGraphChanged?.Invoke();
        return true;
    }

    public bool AddEdge(string from, string to, double? weight = null, string label = null)
    {
        if (CurrentGraph == null || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            return false;

        if (!CurrentGraph.AddEdge(from.Trim(), to.Trim(), weight, label))
            return false;

        Refresh();
        return true;
    }

    public bool RemoveEdge(string from, string to)
    {
        if (CurrentGraph == null || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            return false;

        from = from.Trim();
        to = to.Trim();

        if (!CurrentGraph.RemoveEdge(from, to))
            return false;

        graphRenderer.RemoveEdge(from, to);
        OnGraphChanged?.Invoke();
        return true;
    }

    public void Refresh()
    {
        if (CurrentGraph == null || graphRenderer == null)
            return;

        graphRenderer.Render(CurrentGraph);
        OnGraphChanged?.Invoke();
    }

    public void SaveGraph(string fileName)
    {
        if (CurrentGraph == null)
        {
            Debug.LogWarning("Нет загруженного графа.");
            return;
        }

        if (fileManager == null)
        {
            Debug.LogError("GraphFileManager не назначен.");
            return;
        }

        fileManager.SaveToPersistentData(fileName, CurrentGraph);
    }
}