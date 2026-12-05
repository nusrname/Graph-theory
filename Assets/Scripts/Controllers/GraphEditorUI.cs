using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;

public class GraphEditorUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GraphController graphController;
    [SerializeField] private GraphFileManager fileManager;

    [Header("Vertex")]
    [SerializeField] private TMP_InputField vertexIdInput;

    [Header("Edge")]
    [SerializeField] private TMP_InputField fromInput;
    [SerializeField] private TMP_InputField toInput;
    [SerializeField] private TMP_InputField weightInput;
    [SerializeField] private TMP_InputField labelInput;

    [Header("File")]
    [SerializeField] private TMP_InputField fileNameInput;

    [Header("Output")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text graphInfoText;

    private Coroutine fadeCoroutine;

    private void OnEnable()
    {
        if (fileManager != null)
        {
            fileManager.OnError += ShowError;
            fileManager.OnSaved += ShowSaved;
        }

        if (graphController != null)
            graphController.OnGraphChanged += UpdateGraphInfo;

        UpdateGraphInfo();
    }

    private void OnDisable()
    {
        if (fileManager != null)
        {
            fileManager.OnError -= ShowError;
            fileManager.OnSaved -= ShowSaved;
        }

        if (graphController != null)
            graphController.OnGraphChanged -= UpdateGraphInfo;
    }

    public void AddVertex()
    {
        if (graphController == null)
            return;

        string id = vertexIdInput.text.Trim();

        if (graphController.AddVertex(id))
        {
            ShowStatus($"Вершина {id} добавлена.");
            vertexIdInput.text = string.Empty;
        }
        else
            ShowStatus("Не удалось добавить вершину.");

        UpdateGraphInfo();
    }

    public void RemoveVertex()
    {
        if (graphController == null)
            return;

        string id = vertexIdInput.text.Trim();

        if (graphController.RemoveVertex(id))
        {
            ShowStatus($"Вершина {id} удалена.");
            vertexIdInput.text = string.Empty;
        }
        else
            ShowStatus("Не удалось удалить вершину.");

        UpdateGraphInfo();
    }

    public void AddEdge()
    {
        if (graphController == null || graphController.CurrentGraph == null)
            return;

        Graph graph = graphController.CurrentGraph;

        string from = fromInput.text.Trim();
        string to = toInput.text.Trim();
        string label = labelInput != null ? labelInput.text.Trim() : string.Empty;

        double? weight = null;

        if (graph.IsWeighted)
        {
            if (weightInput == null ||
                !double.TryParse(weightInput.text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedWeight))
            {
                ShowStatus("Укажите корректный вес ребра.");
                return;
            }

            weight = parsedWeight;
        }

        if (graphController.AddEdge(from, to, weight, string.IsNullOrEmpty(label) ? null : label))
        {
            ShowStatus($"Ребро {from} → {to} добавлено.");
            weightInput.text = string.Empty;
            labelInput.text = string.Empty;
        }
        else
            ShowStatus("Не удалось добавить ребро.");

        if (weightInput != null)
            weightInput.text = string.Empty;

        if (labelInput != null)
            labelInput.text = string.Empty;

        UpdateGraphInfo();
    }

    public void RemoveEdge()
    {
        if (graphController == null)
            return;

        string from = fromInput.text.Trim();
        string to = toInput.text.Trim();

        if (graphController.RemoveEdge(from, to))
        {
            ShowStatus($"Ребро {from} → {to} удалено.");
            fromInput.text = string.Empty;
            toInput.text = string.Empty;
        }
        else
            ShowStatus("Не удалось удалить ребро.");

        UpdateGraphInfo();
    }

    public void SaveGraph()
    {
        if (graphController == null || fileNameInput == null)
            return;

        graphController.SaveGraph(fileNameInput.text.Trim());
    }

    public void LoadGraph()
    {
        if (fileManager == null || fileNameInput == null)
            return;

        fileManager.LoadFromPersistentData(fileNameInput.text.Trim());
    }

    private void ShowSaved(string fileName)
    {
        ShowStatus($"Граф сохранён в файл {fileName}.");
    }

    private void ShowError(string message)
    {
        ShowStatus(message);
    }

    private void ShowStatus(string message)
    {
        if (statusText == null)
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        statusText.text = message;

        Color color = statusText.color;
        color.a = 1f;
        statusText.color = color;

        fadeCoroutine = StartCoroutine(FadeText());
    }

    private IEnumerator FadeText()
    {
        float duration = 5f;
        float elapsed = 0f;
        float startAlpha = 1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / duration;
            float alpha = Mathf.Exp(-5f * t);

            Color color = statusText.color;
            color.a = startAlpha * alpha;
            statusText.color = color;

            yield return null;
        }

        Color finalColor = statusText.color;
        finalColor.a = 0f;
        statusText.color = finalColor;

        fadeCoroutine = null;
    }

    private void UpdateGraphInfo()
    {
        if (graphInfoText == null)
            return;

        Graph graph = graphController != null ? graphController.CurrentGraph : null;

        if (graph == null)
        {
            graphInfoText.text = "Граф не загружен.";
            return;
        }

        string type = graph.IsDirected ? "Ориентированный" : "Неориентированный";
        string weighted = graph.IsWeighted ? "Взвешенный" : "Невзвешенный";

        graphInfoText.text = $"{type}, {weighted}\nВершин: {graph.VertexCount}\nРёбер: {graph.EdgeCount}";
    }
}
