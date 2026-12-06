using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

public enum AlgorithmType
{
    ShortestPaths,
    ShortestCycle,
    Kruskal,
    Dijkstra
}

public class AlgorithmVisualizer : MonoBehaviour
{
    [SerializeField] private TMP_Text algorithmResultText;
    [Header("References")]
    [SerializeField] private GraphController graphController;
    [SerializeField] private GraphRenderer graphRenderer;
    [SerializeField] private GraphInteractionController interactionController;

    [Header("Playback")]
    [SerializeField] private float stepDelay = 0.6f;

    private Coroutine playbackCoroutine;
    private bool isPaused;

    private VertexView currentVertex;
    private EdgeView currentEdge;

    private readonly HashSet<EdgeView> acceptedEdges = new();

    public bool IsRunning => playbackCoroutine != null;
    public bool IsPaused => isPaused;
    private readonly HashSet<VertexView> visitedVertices = new();
    private readonly HashSet<EdgeView> visitedEdges = new();

    [Header("Buttons")]
    [SerializeField] private Button ShortestPathButton;

    [Header("Поля ввода")]
    [SerializeField] private TMP_InputField inputShortestPath;

    private void Awake()
    {
        ShortestPathButton.onClick.AddListener(() => { RunAlgorithm(AlgorithmType.ShortestPaths, inputShortestPath.text); });
    }

    public void RunAlgorithm(AlgorithmType algorithm, params string[] parameters)
    {
        if (IsRunning)
        {
            Debug.LogWarning("Алгоритм уже выполняется.");
            return;
        }

        Graph graph = graphController != null ? graphController.CurrentGraph : null;

        if (graph == null || graphRenderer == null || interactionController == null)
        {
            Debug.LogError("Не назначены необходимые компоненты визуализатора.");
            return;
        }

        try
        {
            IEnumerable<AlgorithmStep> steps = GetAlgorithmSteps(graph, algorithm, parameters);

            if (steps == null)
                return;

            ResetVisualization();
            interactionController.SetVisualizationLock(true);
            playbackCoroutine = StartCoroutine(PlaySteps(steps));
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Не удалось запустить алгоритм: {exception.Message}");
            interactionController.SetVisualizationLock(false);
        }
    }

    private IEnumerable<AlgorithmStep> GetAlgorithmSteps(Graph graph, AlgorithmType algorithm, string[] parameters)
    {
        switch (algorithm)
        {
            case AlgorithmType.ShortestPaths:
                RequireParameters(parameters, 1);
                return graph.GetShortestPathsSteps(parameters[0]);

            //case AlgorithmType.ShortestCycle:
            //    RequireParameters(parameters, 1);
            //    return graph.GetShortestCycleSteps(parameters[0]);

            //case AlgorithmType.Kruskal:
            //    RequireParameters(parameters, 0);
            //    return graph.GetMinimumSpanningTreeKruskalSteps();

            //case AlgorithmType.Dijkstra:
            //    RequireParameters(parameters, 1);
            //    return graph.GetShortestDistancesDijkstraSteps(parameters[0]);

            default:
                throw new System.ArgumentOutOfRangeException(nameof(algorithm));
        }
    }

    private void RequireParameters(string[] parameters, int count)
    {
        if (parameters == null || parameters.Length != count)
            throw new System.ArgumentException(
                $"Для алгоритма требуется параметров: {count}.");

        for (int i = 0; i < parameters.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(parameters[i]))
                throw new System.ArgumentException("Параметры вершин не могут быть пустыми.");

            parameters[i] = parameters[i].Trim();
        }
    }

    private IEnumerator PlaySteps(IEnumerable<AlgorithmStep> steps)
    {
        using (IEnumerator<AlgorithmStep> enumerator = steps.GetEnumerator())
        {
            while (true)
            {
                bool hasStep;

                try
                {
                    hasStep = enumerator.MoveNext();
                }
                catch (System.Exception exception)
                {
                    Debug.LogError($"Ошибка выполнения алгоритма: {exception.Message}");
                    break;
                }

                if (!hasStep)
                    break;

                while (isPaused)
                    yield return null;

                AlgorithmStep step = enumerator.Current;
                ApplyStep(step);

                if (step.Type == AlgorithmStepType.Complete)
                    break;

                yield return new WaitForSeconds(stepDelay);
            }
        }

        currentVertex = null;
        currentEdge = null;

        playbackCoroutine = null;
        isPaused = false;

        interactionController.SetVisualizationLock(false);
    }

    private void ApplyStep(AlgorithmStep step)
    {
        //ClearCurrentHighlight();

        switch (step.Type)
        {
            case AlgorithmStepType.VisitVertex:
            case AlgorithmStepType.DiscoverVertex:
            case AlgorithmStepType.FinalizeVertex:
                HighlightVertex(step.VertexId);
                break;

            case AlgorithmStepType.ExamineEdge:
            case AlgorithmStepType.RelaxEdge:
            case AlgorithmStepType.AcceptEdge:
            case AlgorithmStepType.RejectEdge:
                HighlightEdge(step.FromId, step.ToId);

                if (step.Type == AlgorithmStepType.AcceptEdge &&
                    graphRenderer.TryGetEdgeView(step.FromId, step.ToId, out EdgeView accepted))
                {
                    acceptedEdges.Add(accepted);
                }
                break;

            case AlgorithmStepType.Backtrack:
                HighlightVertex(step.VertexId);
                break;

            case AlgorithmStepType.Complete:
                if (step.Result != null)
                    ShowAlgorithmResult(step.Result);
                Debug.Log("Алгоритм завершён.");
                break;
        }

        if (!string.IsNullOrEmpty(step.Description))
            Debug.Log(step.Description);
    }

    private void HighlightVertex(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;

        if (!graphRenderer.TryGetVertexView(id, out VertexView view))
            return;

        currentVertex = view;

        if (visitedVertices.Add(view))
            view.SetSelected(true);
    }

    private void HighlightEdge(string from, string to)
    {
        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
            return;

        if (graphRenderer.TryGetEdgeView(from, to, out EdgeView view))
        {
            currentEdge = view;
            view.SetSelected(true);
            visitedEdges.Add(view);
        }
    }

    public void ShowAlgorithmResult(AlgorithmResult result)
    {
        if (algorithmResultText == null || result == null)
            return;

        System.Text.StringBuilder builder = new();

        builder.AppendLine(result.Title);
        builder.AppendLine();
        builder.AppendLine(result.Summary);

        foreach (string detail in result.Details)
            builder.AppendLine(detail);

        algorithmResultText.text = builder.ToString();
    }

    private void ClearCurrentHighlight()
    {
        if (currentEdge != null && !acceptedEdges.Contains(currentEdge))
            currentEdge.SetSelected(false);

        currentVertex = null;
        currentEdge = null;
    }

    public void Pause()
    {
        if (IsRunning)
            isPaused = true;
    }

    public void Resume()
    {
        isPaused = false;
    }

    public void TogglePause()
    {
        if (!IsRunning)
            return;

        isPaused = !isPaused;
    }

    public void Stop()
    {
        if (!IsRunning)
            return;

        StopCoroutine(playbackCoroutine);
        playbackCoroutine = null;
        isPaused = false;

        interactionController.SetVisualizationLock(false);
        ResetVisualization();
    }

    public void SetStepDelay(float delay)
    {
        stepDelay = Mathf.Max(0.01f, delay);
    }

    private void ResetVisualization()
    {
        ClearCurrentHighlight();

        foreach (VertexView vertex in visitedVertices)
        {
            if (vertex != null)
                vertex.SetSelected(false);
        }

        foreach (EdgeView edge in visitedEdges)
        {
            if (edge != null)
                edge.SetSelected(false);
        }

        visitedVertices.Clear();
        visitedEdges.Clear();
    }

    private void OnDisable()
    {
        if (playbackCoroutine != null)
            Stop();

        ResetVisualization();
    }
}

public enum AlgorithmStepType
{
    VisitVertex,
    ExamineEdge,
    DiscoverVertex,
    RelaxEdge,
    FinalizeVertex,
    AcceptEdge,
    RejectEdge,
    Backtrack,
    Complete
}

public class AlgorithmStep
{
    public AlgorithmStepType Type { get; }
    public string VertexId { get; }
    public string FromId { get; }
    public string ToId { get; }
    public double? Weight { get; }
    public double? Distance { get; }
    public string Description { get; }
    public AlgorithmResult Result { get; }

    public AlgorithmStep(
        AlgorithmStepType type,
        string vertexId = null,
        string fromId = null,
        string toId = null,
        double? weight = null,
        double? distance = null,
        string description = null,
        AlgorithmResult result = null)
    {
        Type = type;
        VertexId = vertexId;
        FromId = fromId;
        ToId = toId;
        Weight = weight;
        Distance = distance;
        Description = description;
        Result = result;
    }
}

public class AlgorithmResult
{
    public string Title { get; }
    public string Summary { get; }
    public List<string> Details { get; }

    public AlgorithmResult(string title, string summary, List<string> details = null)
    {
        Title = title;
        Summary = summary;
        Details = details ?? new List<string>();
    }
}