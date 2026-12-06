using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum AlgorithmType
{
    ShortestPaths,
    ShortestCycle,
    Kruskal,
    Dijkstra,
    BellmanFord,
    Floyd,
    Dinic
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
    [SerializeField] private Slider speedSlider;
    [SerializeField] private TMP_Text speedText;
    private const float MinStepDelay = 0.05f;
    private const float MaxStepDelay = 2f;
    private const float DefaultStepDelay = 0.6f;

    private Coroutine playbackCoroutine;
    private bool isPaused;

    private VertexView currentVertex;
    private EdgeView currentEdge;

    private readonly HashSet<EdgeView> acceptedEdges = new();
    private readonly HashSet<VertexView> visitedVertices = new();
    private readonly HashSet<EdgeView> visitedEdges = new();

    public bool IsRunning => playbackCoroutine != null;
    public bool IsPaused => isPaused;

    [Header("Buttons")]
    [SerializeField] private Button shortestPathButton;
    [SerializeField] private Button shortestCycleButton;
    [SerializeField] private Button kruskalButton;
    [SerializeField] private Button dijkstraButton;
    [SerializeField] private Button bellmanFordButton;
    [SerializeField] private Button floydButton;
    [SerializeField] private Button dinicdButton;

    [Header("Поля ввода")]
    [SerializeField] private TMP_InputField inputShortestPath;
    [SerializeField] private TMP_InputField inputShortestCycle;
    [SerializeField] private TMP_InputField inputDijkstra;
    [SerializeField] private TMP_InputField inputBellmanStart;
    [SerializeField] private TMP_InputField inputBellmanFinish;
    [SerializeField] private TMP_InputField inputFloydStart;
    [SerializeField] private TMP_InputField inputFloydN;
    [SerializeField] private TMP_InputField inputDinicStart;
    [SerializeField] private TMP_InputField inputDinicEnd;

    private void Awake()
    {
        if (shortestPathButton != null)
            shortestPathButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.ShortestPaths, inputShortestPath.text));

        if (shortestCycleButton != null)
            shortestCycleButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.ShortestCycle, inputShortestCycle.text));

        if (kruskalButton != null)
            kruskalButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.Kruskal));

        if (dijkstraButton != null)
            dijkstraButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.Dijkstra, inputDijkstra.text));

        if (bellmanFordButton != null)
            bellmanFordButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.BellmanFord, inputBellmanStart.text, inputBellmanFinish.text));

        if (floydButton != null)
            floydButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.Floyd, inputFloydStart.text, inputFloydN.text));

        if (dinicdButton != null)
            dinicdButton.onClick.AddListener(() => RunAlgorithm(AlgorithmType.Dinic, inputDinicStart.text, inputDinicEnd.text));

        SetStepDelay(DefaultStepDelay);

        if (speedSlider != null)
        {
            speedSlider.minValue = MinStepDelay;
            speedSlider.maxValue = MaxStepDelay;
            speedSlider.value = DefaultStepDelay;
            speedSlider.onValueChanged.AddListener(SetStepDelay);
        }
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

            if (algorithmResultText != null)
                algorithmResultText.text = string.Empty;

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

            case AlgorithmType.ShortestCycle:
                RequireParameters(parameters, 1);
                return graph.GetShortestCycleSteps(parameters[0]);

            case AlgorithmType.Kruskal:
                RequireParameters(parameters, 0);
                return graph.GetMinimumSpanningTreeKruskalSteps();

            case AlgorithmType.Dijkstra:
                RequireParameters(parameters, 1);
                return graph.GetShortestDistancesDijkstraSteps(parameters[0]);

            case AlgorithmType.BellmanFord:
                RequireParameters(parameters, 2);
                return graph.GetShortestPathBellmanFordSteps(parameters[0], parameters[1]);

            case AlgorithmType.Floyd:
                RequireParameters(parameters, 2);
                double n = ParseNumber(parameters[1]);
                return graph.GetNPeripheryFloydSteps(parameters[0], n);

            case AlgorithmType.Dinic:
                RequireParameters(parameters, 2);
                return graph.GetMaxFlowDinicSteps(parameters[0], parameters[1]);

            default:
                throw new System.ArgumentOutOfRangeException(nameof(algorithm));
        }
    }

    private void RequireParameters(string[] parameters, int count)
    {
        if (parameters == null || parameters.Length != count)
            throw new System.ArgumentException($"Для алгоритма требуется параметров: {count}.");

        for (int i = 0; i < parameters.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(parameters[i]))
                throw new System.ArgumentException("Параметры не могут быть пустыми.");

            parameters[i] = parameters[i].Trim();
        }
    }

    private double ParseNumber(string value)
    {
        if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double result))
            throw new System.ArgumentException("Порог N должен быть числом.");

        if (double.IsNaN(result) || double.IsInfinity(result))
            throw new System.ArgumentException("Порог N должен быть конечным числом.");

        return result;
    }

    private IEnumerator PlaySteps(IEnumerable<AlgorithmStep> steps)
    {
        bool completed = false;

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
                {
                    completed = true;
                    break;
                }

                while (isPaused)
                    yield return null;

                AlgorithmStep step = enumerator.Current;
                ApplyStep(step);

                if (step.Type == AlgorithmStepType.Complete)
                {
                    completed = true;
                    break;
                }

                yield return new WaitForSeconds(stepDelay);
            }
        }

        if (!completed)
            Debug.LogWarning("Выполнение алгоритма прервано.");

        currentVertex = null;
        currentEdge = null;
        playbackCoroutine = null;
        isPaused = false;

        interactionController.SetVisualizationLock(false);
    }

    private void ApplyStep(AlgorithmStep step)
    {
        stepDelay = speedSlider != null ? speedSlider.value : DefaultStepDelay;
        switch (step.Type)
        {
            case AlgorithmStepType.VisitVertex:
            case AlgorithmStepType.DiscoverVertex:
            case AlgorithmStepType.FinalizeVertex:
            case AlgorithmStepType.Backtrack:
                HighlightVertex(step.VertexId);
                break;

            case AlgorithmStepType.ExamineEdge:
            case AlgorithmStepType.RelaxEdge:
            case AlgorithmStepType.AcceptEdge:
            case AlgorithmStepType.RejectEdge:
                HighlightEdge(step.FromId, step.ToId);

                if (step.Type == AlgorithmStepType.AcceptEdge &&
                    graphRenderer.TryGetEdgeView(step.FromId, step.ToId, out EdgeView accepted))
                    acceptedEdges.Add(accepted);
                break;

            case AlgorithmStepType.Complete:
                if (step.Result != null)
                    ShowAlgorithmResult(step.Result);

                //Debug.Log("Алгоритм завершён.");
                break;
        }

        //if (!string.IsNullOrEmpty(step.Description))
        //    Debug.Log(step.Description);
    }

    public void SetStepDelay(float delay)
    {
        stepDelay = Mathf.Clamp(delay, MinStepDelay, MaxStepDelay);
        speedText.text = "Скорость симуляции: " + stepDelay.ToString("F2") + " сек./шаг";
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

        StringBuilder builder = new();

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
        acceptedEdges.Clear();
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