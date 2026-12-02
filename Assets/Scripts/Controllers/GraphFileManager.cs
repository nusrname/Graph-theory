using System;
using System.IO;
using UnityEngine;

public class GraphFileManager : MonoBehaviour
{
    public event Action<Graph> OnGraphLoaded;
    public event Action<string> OnError;

    public void LoadFromPersistentData(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            ReportError("Не указано имя файла.");
            return;
        }

        // Разрешаем передавать только имя файла, без пути.
        if (Path.GetFileName(fileName) != fileName)
        {
            ReportError("Некорректное имя файла.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, fileName);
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

            Debug.Log(
                $"Граф загружен: {graph.VertexCount} вершин, " +
                $"{graph.EdgeCount} рёбер."
            );
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
        }
    }

    private void ReportError(string message)
    {
        Debug.LogError($"Ошибка загрузки графа: {message}");
        OnError?.Invoke(message);
    }
}