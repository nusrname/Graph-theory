using System;
using System.IO;
using UnityEngine;

public class GraphFileManager : MonoBehaviour
{
    public event Action<Graph> OnGraphLoaded;
    public event Action<string> OnError;
    public event Action<string> OnSaved;

    public void LoadFromPersistentData(string fileName)
    {
        if (!IsValidFileName(fileName))
        {
            ReportError("Некорректное имя файла.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, fileName.Trim());
        LoadGraph(path);
    }

    public void LoadGraph(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл не найден.", filePath);

            Graph graph = new(filePath);
            OnGraphLoaded?.Invoke(graph);

            Debug.Log($"Граф загружен: {graph.VertexCount} вершин, {graph.EdgeCount} рёбер.");
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    public void SaveToPersistentData(string fileName, Graph graph)
    {
        if (graph == null)
        {
            ReportError("Нет графа для сохранения.");
            return;
        }

        if (!IsValidFileName(fileName))
        {
            ReportError("Некорректное имя файла.");
            return;
        }

        try
        {
            string path = Path.Combine(Application.persistentDataPath, fileName.Trim());
            graph.SaveToFile(path);

            Debug.Log($"Граф сохранён: {path}");
            OnSaved?.Invoke(fileName.Trim());
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    private bool IsValidFileName(string fileName)
    {
        return !string.IsNullOrWhiteSpace(fileName) &&
               Path.GetFileName(fileName.Trim()) == fileName.Trim();
    }

    private void ReportError(string message)
    {
        Debug.LogError($"Ошибка работы с файлом графа: {message}");
        OnError?.Invoke(message);
    }
}