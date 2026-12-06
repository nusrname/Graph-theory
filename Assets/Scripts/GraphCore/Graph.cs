using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class Graph
{
    #region Fields
    private readonly Dictionary<string, Vertex> vertices = new();

    /// <summary>
    /// Является ли граф ориентированным
    /// </summary>
    public bool IsDirected { get; }

    /// <summary>
    /// Является ли граф взвешенным
    /// </summary>
    public bool IsWeighted { get; }

    /// <summary>
    /// Количество вершин
    /// </summary>
    public int VertexCount => vertices.Count;

    /// <summary>
    /// Количество рёбер/дуг
    /// </summary>
    public int EdgeCount
    {
        get
        {
            int count = vertices.Values.Sum(v => v.Neighbours.Count);
            return IsDirected ? count : count / 2;
        }
    }

    /// <summary>
    /// Вершина графа
    /// </summary>
    public class Vertex
    {
        public string Id { get; }

        public Vertex(string id)
        {
            Id = id;
        }

        public Dictionary<string, Edge> Neighbours { get; } = new();

        public bool IsEqual(Vertex other)
        {
            if (other == null || Id != other.Id)
                return false;

            foreach (var edgePair in Neighbours)
            {
                if (!other.Neighbours.TryGetValue(edgePair.Key, out Edge edgeValue) || !edgePair.Value.IsEqual(edgeValue))
                    return false;
            }

            return Neighbours.Count == other.Neighbours.Count;
        }
    }

    /// <summary>
    /// Ребро/дуга графа
    /// </summary>
    public class Edge
    {
        public string From { get; }
        public string To { get; }

        /// <summary>
        /// Вес ребра. Для невзвешенного всегда null
        /// </summary>
        public double? Weight { get; internal set; }

        /// <summary>
        /// Необязательная метка ребра
        /// </summary>
        public string Label { get; internal set; }

        internal Edge(string from, string to, double? weight = null, string label = null)
        {
            From = from;
            To = to;
            Weight = weight;
            Label = label;
        }

        public bool IsEqual(Edge other)
        {
            return other != null && To == other.To && From == other.From && Weight == other.Weight && Label == other.Label;
        }
    }
    #endregion

    #region Contructors    
    /// <summary>
    /// Конструктор по умолчанию
    /// Создаёт пустой ориентированный невзвешенный граф
    /// </summary>
    public Graph() : this(true, false)
    {
    }

    /// <summary>
    /// Создаёт пустой граф заданного типа
    /// </summary>
    /// <param name="directed">Ориентированный</param>
    /// <param name="weighted">Взвешенный</param>
    public Graph(bool directed, bool weighted)
    {
        IsDirected = directed;
        IsWeighted = weighted;
    }

    /// <summary>
    /// Создание графа по файлу
    /// </summary>
    /// <param name="fileName">Название файла с расширением</param>
    public Graph(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Имя файла не может быть пустым");

        if (!File.Exists(fileName))
            throw new FileNotFoundException("Такого файла не существует");

        var lines = File.ReadAllLines(fileName).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();

        if (lines.Count == 0)
            throw new FormatException("Файл графа пуст");

        ParseHeader(lines[0], out bool directed, out bool weighted);

        IsDirected = directed;
        IsWeighted = weighted;

        foreach (var line in lines.Skip(1))
            ParseVertexLine(line);
    }

    /// <summary>
    /// Конструктор копирования
    /// </summary>
    /// <param name="other">Исходный граф</param>
    public Graph(Graph other)
    {
        if (other == null)
            throw new ArgumentNullException(nameof(other));

        IsDirected = other.IsDirected;
        IsWeighted = other.IsWeighted;

        foreach (var vertex in other.vertices.Values)
            vertices.Add(vertex.Id, new Vertex(vertex.Id));

        foreach (var vertex in other.vertices.Values)
            foreach (var edge in vertex.Neighbours.Values)
                vertices[vertex.Id].Neighbours.Add(edge.To,
                    new Edge(edge.From, edge.To, edge.Weight, edge.Label));
    }

    /// <summary>
    /// Конструктор для тестирования
    /// </summary>
    /// <param name="vertexIds">Создаваемые вершины</param>
    /// <param name="directed">Ориентированность</param>
    /// <param name="weighted">Взвешенность</param>
    public Graph(IEnumerable<string> vertexIds, bool directed = true, bool weighted = false) : this(directed, weighted)
    {
        if (vertexIds == null)
            throw new ArgumentNullException(nameof(vertexIds));

        foreach (string id in vertexIds)
            AddVertex(id);
    }

    #endregion

    #region Vertices

    public List<string> GetNames()
    {
        return vertices.Keys.OrderBy(id => id).ToList();
    }

    public List<Vertex> GetVertices()
    {
        return vertices.Values.OrderBy(vert => vert.Id).ToList();
    }

    /// <summary>
    /// Получить степень вершин
    /// </summary>
    public Dictionary<string, int> GetDegrees()
    {
        var res = new Dictionary<string, int>();
        foreach (var vert in vertices)
            res[vert.Key] = vertices[vert.Key].Neighbours.Count;

        return res;
    }

    /// <summary>
    /// Получить полустепени вершин
    /// </summary>
    public Dictionary<string, KeyValuePair<int, int>> GetSemiDegrees()
    {
        var res = new Dictionary<string, KeyValuePair<int, int>>();
        foreach (var vert in vertices)
            res[vert.Key] = new(vertices[vert.Key].Neighbours.Count, GetIncomingVertices(vert.Key).Count);

        return res;
    }

    /// <summary>
    /// Получить заходящие соседние вершины
    /// </summary>
    public List<string> GetIncomingVertices(string id)
    {
        var res = new List<string>();
        foreach (var v in vertices)
        {
            if (id == v.Key)
                continue;

            if (v.Value.Neighbours.ContainsKey(id))
                res.Add(v.Key);
        }

        return res;
    }

    public bool IsInside(Graph bigger)
    {
        bool result = true;
        foreach (var vert in vertices)
        {
            if (bigger.vertices.TryGetValue(vert.Key, out var vertex))
                result &= vert.Value.IsEqual(vertex);
            else result = false;
        }

        return result;
    }

    /// <summary>
    /// Добавление вершины
    /// </summary>
    /// <param name="id">id новой вершины</param>
    public bool AddVertex(string id)
    {
        //if (id < 0)
        //{
        //    Debug.LogWarning("Ошибка: id не может быть отрицательным");
        //    return false;
        //}

        if (vertices.ContainsKey(id))
        {
            Debug.LogWarning("Ошибка: вершина с таким id уже существует");
            return false;
        }

        vertices.Add(id, new Vertex(id));
        return true;
    }

    /// <summary>
    /// Удаление вершины со всеми рёбрами
    /// </summary>
    /// <param name="id">id вершины</param>
    public bool RemoveVertex(string id)
    {
        if (!vertices.ContainsKey(id))
        {
            Debug.LogWarning("Ошибка: такой вершины не существует");
            return false;
        }

        foreach (var vertex in vertices.Values)
            vertex.Neighbours.Remove(id);

        vertices.Remove(id);
        return true;
    }

    /// <summary>
    /// Обход в ширину от заданной вершины
    /// </summary>
    /// <returns>Данные о путях из вершины к остальным</returns>
    public IEnumerable<AlgorithmStep> GetShortestPathsSteps(string start)
    {
        if (!vertices.ContainsKey(start))
            throw new ArgumentException($"Вершина {start} не существует.", nameof(start));

        var distance = new Dictionary<string, int>();
        var previous = new Dictionary<string, string>();
        var queue = new Queue<string>();
        var details = new List<string>();

        foreach (string vertex in vertices.Keys)
        {
            distance[vertex] = -1;
            previous[vertex] = null;
        }

        distance[start] = 0;
        queue.Enqueue(start);
        details.Add($"{start}: расстояние 0, путь: {start}");

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();

            yield return new AlgorithmStep(AlgorithmStepType.VisitVertex, vertexId: current);

            foreach (string neighbour in vertices[current].Neighbours.Keys)
            {
                yield return new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: current, toId: neighbour);

                if (distance[neighbour] != -1)
                    continue;

                distance[neighbour] = distance[current] + 1;
                previous[neighbour] = current;
                queue.Enqueue(neighbour);

                var path = new List<string>();
                string pathVertex = neighbour;

                while (pathVertex != null)
                {
                    path.Add(pathVertex);
                    pathVertex = previous[pathVertex];
                }

                path.Reverse();
                details.Add($"{neighbour}: расстояние {distance[neighbour]}, путь: {string.Join(" -> ", path)}");

                yield return new AlgorithmStep(AlgorithmStepType.DiscoverVertex, vertexId: neighbour, fromId: current, toId: neighbour);
            }
        }

        foreach (string vertex in vertices.Keys)
        {
            if (distance[vertex] == -1)
                details.Add($"{vertex}: недостижима");
        }

        var result = new AlgorithmResult("Поиск кратчайших путей (BFS)", $"Начальная вершина: {start}", details);
        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Алгоритм завершён.", result: result);
    }

    public IEnumerable<AlgorithmStep> GetShortestCycleSteps(string start)
    {
        if (!IsDirected)
            throw new InvalidOperationException("Поиск цикла предназначен для ориентированного графа.");

        if (!vertices.ContainsKey(start))
            throw new ArgumentException($"Вершина {start} не существует.", nameof(start));

        List<string> shortestCycle = null;
        var path = new List<string> { start };
        var visited = new HashSet<string> { start };

        var details = new List<string>();

        var pendingSteps = new List<AlgorithmStep>
        {
            new(AlgorithmStepType.VisitVertex, vertexId: start)
        };

        void DFS(string current)
        {
            foreach (string neighbour in vertices[current].Neighbours.Keys)
            {
                // Рассматриваем ребро
                pendingSteps.Add(new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: current, toId: neighbour));

                if (neighbour == start)
                {
                    var cycle = new List<string>(path) { start };

                    if (shortestCycle == null || cycle.Count < shortestCycle.Count)
                    {
                        shortestCycle = cycle;
                        details.Clear();
                        details.Add($"Цикл: {string.Join(" -> ", cycle)}");
                        details.Add($"Длина: {cycle.Count - 1} дуг");

                        pendingSteps.Add(new AlgorithmStep(AlgorithmStepType.DiscoverVertex, vertexId: start,
                            fromId: current, toId: start, description: "Найден цикл."));
                    }

                    continue;
                }

                if (shortestCycle != null && path.Count + 1 >= shortestCycle.Count)
                    continue;

                if (!visited.Add(neighbour))
                    continue;

                path.Add(neighbour);

                pendingSteps.Add(new AlgorithmStep(AlgorithmStepType.DiscoverVertex, vertexId: neighbour, fromId: current, toId: neighbour));

                DFS(neighbour);

                path.RemoveAt(path.Count - 1);
                visited.Remove(neighbour);

                pendingSteps.Add(new AlgorithmStep(AlgorithmStepType.Backtrack, vertexId: current, description: $"Возврат к вершине {current}."));
            }
        }

        DFS(start);

        if (shortestCycle == null)
            details.Add("Цикл, содержащий начальную вершину, не найден.");

        var result = new AlgorithmResult("Поиск кратчайшего цикла", $"Начальная вершина: {start}", details);

        foreach (AlgorithmStep step in pendingSteps)
            yield return step;

        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Поиск цикла завершён.", result: result);
    }

    public IEnumerable<AlgorithmStep> GetMinimumSpanningTreeKruskalSteps()
    {
        if (IsDirected)
            throw new InvalidOperationException("Алгоритм Краскала предназначен для неориентированного графа.");

        if (!IsWeighted)
            throw new InvalidOperationException("Для алгоритма Краскала необходим взвешенный граф.");

        var vertexIds = vertices.Keys.ToList();
        var edges = new List<SpanningTreeEdge>();

        foreach (string from in vertexIds)
        {
            foreach (var pair in vertices[from].Neighbours)
            {
                string to = pair.Key;
                Edge edge = pair.Value;

                if (string.CompareOrdinal(from, to) >= 0)
                    continue;

                if (!edge.Weight.HasValue)
                    throw new InvalidOperationException($"У ребра {from} - {to} не задан вес.");

                edges.Add(new SpanningTreeEdge(from, to, edge.Weight.Value));
            }
        }

        edges.Sort((a, b) => a.Weight.CompareTo(b.Weight));

        var parent = vertexIds.ToDictionary(v => v, v => v);
        var rank = vertexIds.ToDictionary(v => v, _ => 0);

        string Find(string vertex)
        {
            if (parent[vertex] != vertex)
                parent[vertex] = Find(parent[vertex]);

            return parent[vertex];
        }

        bool Union(string a, string b)
        {
            string rootA = Find(a);
            string rootB = Find(b);

            if (rootA == rootB)
                return false;

            if (rank[rootA] < rank[rootB])
                parent[rootA] = rootB;
            else if (rank[rootA] > rank[rootB])
                parent[rootB] = rootA;
            else
            {
                parent[rootB] = rootA;
                rank[rootA]++;
            }

            return true;
        }

        var resultEdges = new List<SpanningTreeEdge>();
        double totalWeight = 0;

        foreach (SpanningTreeEdge edge in edges)
        {
            yield return new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: edge.From, toId: edge.To, weight: edge.Weight);

            if (!Union(edge.From, edge.To))
            {
                yield return new AlgorithmStep(AlgorithmStepType.RejectEdge, fromId: edge.From, toId: edge.To,
                    weight: edge.Weight, description: $"Ребро {edge.From} - {edge.To} отклонено: образуется цикл."
                );

                continue;
            }

            resultEdges.Add(edge);
            totalWeight += edge.Weight;

            yield return new AlgorithmStep(AlgorithmStepType.AcceptEdge, fromId: edge.From, toId: edge.To,
                weight: edge.Weight, description: $"Ребро {edge.From} - {edge.To} принято в остов.");

            if (resultEdges.Count == vertexIds.Count - 1)
                break;
        }

        bool isConnected = vertexIds.Count == 0 || resultEdges.Count == vertexIds.Count - 1;
        var mstResult = new MinimumSpanningTreeResult(resultEdges, totalWeight, isConnected);
        var details = new List<string>();

        foreach (SpanningTreeEdge edge in resultEdges)
            details.Add($"{edge.From} - {edge.To}: {edge.Weight}");

        details.Add($"Суммарный вес: {totalWeight}");
        details.Add(isConnected ? "Граф связный." : "Граф несвязный. Построен минимальный остовный лес.");

        var result = new AlgorithmResult("Алгоритм Краскала", "Минимальное остовное дерево", details);
        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Построение завершено.", result: result);
    }

    public IEnumerable<AlgorithmStep> GetShortestDistancesDijkstraSteps(string start)
    {
        if (!IsWeighted)
            throw new InvalidOperationException("Алгоритм Дейкстры требует взвешенного графа.");

        if (!vertices.ContainsKey(start))
            throw new ArgumentException($"Вершина {start} не существует.", nameof(start));

        foreach (var vertex in vertices.Values)
        {
            foreach (Edge edge in vertex.Neighbours.Values)
            {
                if (!edge.Weight.HasValue)
                    throw new InvalidOperationException("У одного из рёбер не задан вес.");

                if (edge.Weight.Value < 0 || double.IsNaN(edge.Weight.Value) || double.IsInfinity(edge.Weight.Value))
                    throw new InvalidOperationException("Алгоритм Дейкстры требует конечных неотрицательных весов рёбер.");
            }
        }

        var distance = vertices.Keys.ToDictionary(vertex => vertex, _ => double.PositiveInfinity);
        var previous = vertices.Keys.ToDictionary(vertex => vertex, _ => (string)null);
        var visited = new HashSet<string>();

        distance[start] = 0;

        while (visited.Count < vertices.Count)
        {
            string current = null;
            double minDistance = double.PositiveInfinity;

            foreach (string vertex in vertices.Keys)
            {
                if (!visited.Contains(vertex) && distance[vertex] < minDistance)
                {
                    current = vertex;
                    minDistance = distance[vertex];
                }
            }

            if (current == null)
                break;

            visited.Add(current);

            yield return new AlgorithmStep(AlgorithmStepType.FinalizeVertex, vertexId: current,
                distance: distance[current], description: $"Зафиксировано расстояние до {current}: {distance[current]}.");

            foreach (var pair in vertices[current].Neighbours)
            {
                string neighbour = pair.Key;
                Edge edge = pair.Value;

                yield return new AlgorithmStep(
                    AlgorithmStepType.ExamineEdge,
                    fromId: current,
                    toId: neighbour,
                    weight: edge.Weight.Value
                );

                if (visited.Contains(neighbour))
                    continue;

                double newDistance = distance[current] + edge.Weight.Value;

                if (newDistance >= distance[neighbour])
                    continue;

                distance[neighbour] = newDistance;
                previous[neighbour] = current;

                yield return new AlgorithmStep(AlgorithmStepType.RelaxEdge, fromId: current, toId: neighbour,
                    weight: edge.Weight.Value, distance: newDistance, description: $"Обновлено расстояние до {neighbour}: {newDistance}."
                );
            }
        }

        var details = new List<string>();

        foreach (string vertex in vertices.Keys.OrderBy(id => id))
        {
            if (vertex == start)
                continue;

            if (double.IsPositiveInfinity(distance[vertex]))
            {
                details.Add($"{vertex}: недостижима");
                continue;
            }

            var path = new List<string>();
            string current = vertex;

            while (current != null)
            {
                path.Add(current);
                current = previous[current];
            }

            path.Reverse();
            details.Add($"{vertex}: расстояние {distance[vertex]}, путь: {string.Join(" -> ", path)}");
        }

        var result = new AlgorithmResult("Алгоритм Дейкстры", $"Начальная вершина: {start}", details);

        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Алгоритм завершён.", result: result);
    }

    public IEnumerable<AlgorithmStep> GetShortestPathBellmanFordSteps(string start, string finish)
    {
        if (!IsWeighted)
            throw new InvalidOperationException("Алгоритм Беллмана-Форда требует взвешенного графа.");

        if (!vertices.ContainsKey(start))
            throw new ArgumentException($"Вершина {start} не существует.", nameof(start));

        if (!vertices.ContainsKey(finish))
            throw new ArgumentException($"Вершина {finish} не существует.", nameof(finish));

        var vertexIds = vertices.Keys.ToList();

        foreach (var vertex in vertices.Values)
        {
            foreach (Edge edge in vertex.Neighbours.Values)
            {
                if (!edge.Weight.HasValue)
                    throw new InvalidOperationException("У одного из рёбер не задан вес.");

                if (double.IsNaN(edge.Weight.Value) || double.IsInfinity(edge.Weight.Value))
                    throw new InvalidOperationException("Алгоритм Беллмана-Форда требует конечных весов рёбер.");
            }
        }

        var distance = vertexIds.ToDictionary(vertex => vertex, _ => double.PositiveInfinity);
        var previous = vertexIds.ToDictionary(vertex => vertex, _ => (string)null);

        distance[start] = 0;

        for (int iteration = 0; iteration < vertexIds.Count - 1; iteration++)
        {
            bool changed = false;

            foreach (string from in vertexIds)
            {
                if (double.IsPositiveInfinity(distance[from]))
                    continue;

                foreach (var pair in vertices[from].Neighbours)
                {
                    string to = pair.Key;
                    double weight = pair.Value.Weight.Value;

                    yield return new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: from, toId: to, weight: weight,
                        description: $"Итерация {iteration + 1}: проверка ребра {from} -> {to}."
                    );

                    double newDistance = distance[from] + weight;

                    if (newDistance >= distance[to])
                        continue;

                    distance[to] = newDistance;
                    previous[to] = from;
                    changed = true;

                    yield return new AlgorithmStep(AlgorithmStepType.RelaxEdge, fromId: from, toId: to, weight: weight,
                        distance: newDistance, description: $"Обновлено расстояние до {to}: {newDistance}."
                    );
                }
            }

            if (!changed)
                break;
        }

        foreach (string from in vertexIds)
        {
            if (double.IsPositiveInfinity(distance[from]))
                continue;

            foreach (var pair in vertices[from].Neighbours)
            {
                string to = pair.Key;
                double weight = pair.Value.Weight.Value;

                yield return new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: from, toId: to, weight: weight,
                    description: $"Проверка отрицательного цикла: {from} -> {to}."
                );

                if (distance[from] + weight < distance[to])
                    throw new InvalidOperationException("Граф содержит цикл отрицательного веса.");
            }
        }

        if (double.IsPositiveInfinity(distance[finish]))
        {
            var result = new AlgorithmResult("Алгоритм Беллмана-Форда", $"Путь из {start} в {finish} не существует.");

            yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Алгоритм завершён.", result: result);
            yield break;
        }

        var path = new List<string>();
        string current = finish;

        while (current != null)
        {
            path.Add(current);
            current = previous[current];
        }

        path.Reverse();

        var details = new List<string> { $"Путь: {string.Join(" -> ", path)}", $"Общий вес: {distance[finish]}" };

        var finalResult = new AlgorithmResult("Алгоритм Беллмана-Форда", $"Кратчайший путь из {start} в {finish}", details);
        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Алгоритм завершён.", result: finalResult);
    }

    public IEnumerable<AlgorithmStep> GetNPeripheryFloydSteps(string start, double n)
    {
        if (!IsWeighted)
            throw new InvalidOperationException("Алгоритм Флойда требует взвешенного графа.");

        if (!vertices.ContainsKey(start))
            throw new ArgumentException($"Вершина {start} не существует.", nameof(start));

        if (double.IsNaN(n) || double.IsInfinity(n))
            throw new ArgumentException("Порог N должен быть конечным числом.", nameof(n));

        var vertexIds = vertices.Keys.OrderBy(id => id).ToList();
        int count = vertexIds.Count;
        var index = vertexIds.Select((id, i) => (id, i)).ToDictionary(p => p.id, p => p.i);

        var distance = new double[count, count];

        for (int i = 0; i < count; i++)
        {
            for (int j = 0; j < count; j++)
                distance[i, j] = i == j ? 0 : double.PositiveInfinity;
        }

        foreach (string from in vertexIds)
        {
            foreach (var pair in vertices[from].Neighbours)
            {
                Edge edge = pair.Value;

                if (!edge.Weight.HasValue)
                    throw new InvalidOperationException($"У ребра {from} - {pair.Key} не задан вес.");

                if (double.IsNaN(edge.Weight.Value) || double.IsInfinity(edge.Weight.Value))
                    throw new InvalidOperationException("Алгоритм Флойда требует конечных весов рёбер.");

                int fromIndex = index[from];
                int toIndex = index[pair.Key];

                if (edge.Weight.Value < distance[fromIndex, toIndex])
                    distance[fromIndex, toIndex] = edge.Weight.Value;
            }
        }

        for (int k = 0; k < count; k++)
        {
            for (int i = 0; i < count; i++)
            {
                if (double.IsPositiveInfinity(distance[i, k]))
                    continue;

                for (int j = 0; j < count; j++)
                {
                    if (double.IsPositiveInfinity(distance[k, j]))
                        continue;

                    yield return new AlgorithmStep(AlgorithmStepType.ExamineEdge, fromId: vertexIds[i], toId: vertexIds[j],
                        description: $"Проверка пути {vertexIds[i]} -> {vertexIds[k]} -> {vertexIds[j]}."
                    );

                    double throughK = distance[i, k] + distance[k, j];

                    if (throughK >= distance[i, j])
                        continue;

                    distance[i, j] = throughK;

                    yield return new AlgorithmStep(AlgorithmStepType.RelaxEdge, fromId: vertexIds[i], toId: vertexIds[j], distance: throughK,
                        description: $"Найден более короткий путь через {vertexIds[k]}: {throughK}."
                    );
                }
            }
        }

        for (int i = 0; i < count; i++)
        {
            if (distance[i, i] < 0)
                throw new InvalidOperationException($"Отрицательный цикл через вершину {vertexIds[i]}.");
        }

        int startIndex = index[start];
        var resultVertices = new List<string>();

        foreach (string vertex in vertexIds)
        {
            if (vertex == start)
                continue;

            double d = distance[startIndex, index[vertex]];

            if (double.IsPositiveInfinity(d) || d > n)
                resultVertices.Add(vertex);
        }

        var details = new List<string>();

        foreach (string vertex in resultVertices)
            details.Add(vertex);

        var result = new AlgorithmResult("N-периферия (алгоритм Флойда)", $"Начальная вершина: {start}, порог N: {n}", details);
        yield return new AlgorithmStep(AlgorithmStepType.Complete, description: "Алгоритм Флойда завершён.", result: result);
    }

    #endregion

    #region Edges

    public List<Edge> GetUniqueEdges()
    {
        var result = new List<Edge>();

        foreach (var vertex in vertices.Values)
        {
            foreach (var edge in vertex.Neighbours.Values)
            {
                if (!IsDirected &&
                    string.CompareOrdinal(edge.From, edge.To) > 0)
                    continue;

                result.Add(edge);
            }
        }

        return result;
    }

    /// <summary>
    /// Добавить ребро/дугу
    /// </summary>
    public bool AddEdge(string from, string to, double? weight = null, string label = null)
    {
        if (!ValidateEdge(from, to, weight))
            return false;

        if (vertices[from].Neighbours.ContainsKey(to))
        {
            Debug.LogWarning("Ошибка: ребро между ними существует");
            return false;
        }

        var edge = new Edge(from, to, weight, label);
        vertices[from].Neighbours.Add(to, edge);

        if (!IsDirected && from != to)
        {
            var reverseEdge = new Edge(to, from, weight, label);
            vertices[to].Neighbours.Add(from, reverseEdge);
        }

        return true;
    }

    /// <summary>
    /// Удаление ребра/дуги
    /// </summary>
    public bool RemoveEdge(string from, string to)
    {
        if (!ValidateVertices(from, to))
            return false;

        if (!vertices[from].Neighbours.Remove(to))
        {
            Debug.LogWarning("Ошибка: ребра не существует");
            return false;
        }

        if (!IsDirected && from != to)
            vertices[to].Neighbours.Remove(from);

        return true;
    }

    /// <summary>
    /// Существует ли ребро/дуга
    /// </summary>
    public bool ContainsEdge(string from, string to)
    {
        return vertices.TryGetValue(from, out var vertex) && vertex.Neighbours.ContainsKey(to);
    }

    /// <summary>
    /// Установить вес существующего ребра
    /// </summary>
    public bool SetWeight(string from, string to, double weight)
    {
        if (!IsWeighted)
        {
            Debug.LogWarning("Ошибка: граф невзвешенный");
            return false;
        }

        if (!ValidateWeight(weight))
            return false;

        if (!vertices.TryGetValue(from, out var vertex) || !vertex.Neighbours.TryGetValue(to, out var edge))
        {
            Debug.LogWarning("Ошибка: ребра не существует");
            return false;
        }

        edge.Weight = weight;

        if (!IsDirected && from != to)
            vertices[to].Neighbours[from].Weight = weight;

        return true;
    }

    /// <summary>
    /// Установить метку
    /// </summary>
    public bool SetLabel(string from, string to, string label)
    {
        if (!vertices.TryGetValue(from, out var vertex) || !vertex.Neighbours.TryGetValue(to, out var edge))
        {
            Debug.LogWarning("Ошибка: ребра не существует");
            return false;
        }

        edge.Label = label;

        if (!IsDirected && from != to)
            vertices[to].Neighbours[from].Label = label;

        return true;
    }

    #endregion

    #region Flow

    public IEnumerable<AlgorithmStep> GetMaxFlowDinicSteps(string source, string sink)
    {
        if (!IsDirected)
            throw new InvalidOperationException("Алгоритм максимального потока требует ориентированного графа.");

        if (!IsWeighted)
            throw new InvalidOperationException("Алгоритм максимального потока требует взвешенного графа.");

        if (!vertices.ContainsKey(source))
            throw new ArgumentException($"Вершина {source} не существует.", nameof(source));

        if (!vertices.ContainsKey(sink))
            throw new ArgumentException($"Вершина {sink} не существует.", nameof(sink));

        if (source == sink)
            throw new ArgumentException("Исток и сток должны быть разными вершинами.");

        var vertexIds = vertices.Keys.OrderBy(id => id).ToList();
        var index = vertexIds.Select((id, i) => (id, i)).ToDictionary(p => p.id, p => p.i);
        int count = vertexIds.Count;

        var capacity = new Dictionary<(string From, string To), double>();

        foreach (string from in vertexIds)
        {
            foreach (var pair in vertices[from].Neighbours)
            {
                Edge edge = pair.Value;

                if (!edge.Weight.HasValue)
                    throw new InvalidOperationException($"У ребра {from} - {pair.Key} не задан вес.");

                if (double.IsNaN(edge.Weight.Value) || double.IsInfinity(edge.Weight.Value))
                    throw new InvalidOperationException("Пропускные способности должны быть конечными числами.");

                if (edge.Weight.Value < 0)
                    throw new InvalidOperationException("Пропускная способность не может быть отрицательной.");

                var key = (from, pair.Key);
                capacity[key] = capacity.GetValueOrDefault(key, 0) + edge.Weight.Value;
            }
        }

        var flow = new Dictionary<(string From, string To), double>();

        foreach (var key in capacity.Keys)
            flow[key] = 0;

        double Residual(string from, string to)
        {
            double forward = capacity.GetValueOrDefault((from, to), 0) - flow.GetValueOrDefault((from, to), 0);
            double backward = flow.GetValueOrDefault((to, from), 0);
            return forward + backward;
        }

        void UpdateFlow(string from, string to, double sent)
        {
            double backward = flow.GetValueOrDefault((to, from), 0);

            if (backward >= sent)
            {
                flow[(to, from)] = backward - sent;
            }
            else
            {
                double remaining = sent - backward;

                if (backward > 0)
                    flow[(to, from)] = 0;

                flow[(from, to)] = flow.GetValueOrDefault((from, to), 0) + remaining;
            }
        }

        var level = new int[count];

        bool BuildLevelGraph()
        {
            Array.Fill(level, -1);
            level[index[source]] = 0;

            var queue = new Queue<string>();
            queue.Enqueue(source);

            while (queue.Count > 0)
            {
                string current = queue.Dequeue();

                foreach (string neighbour in vertexIds)
                {
                    if (level[index[neighbour]] != -1)
                        continue;

                    if (Residual(current, neighbour) <= 0)
                        continue;

                    level[index[neighbour]] = level[index[current]] + 1;
                    queue.Enqueue(neighbour);
                }
            }

            return level[index[sink]] != -1;
        }

        var nextEdge = new int[count];
        double maxFlow = 0;

        yield return new AlgorithmStep(AlgorithmStepType.VisitVertex, vertexId: source,
            description: $"Начало поиска максимального потока. Исток: {source}, сток: {sink}.");

        while (BuildLevelGraph())
        {
            Array.Fill(nextEdge, 0);

            yield return new AlgorithmStep(AlgorithmStepType.VisitVertex, vertexId: source,
                description: "Построена слоистая сеть. Начинается поиск блокирующего потока.");

            while (true)
            {
                var path = new List<string> { source };
                var pathEdges = new List<(string From, string To)>();

                // Поиск увеличивающего пути в слоистой сети
                while (path.Count > 0 && path[path.Count - 1] != sink)
                {
                    string current = path[path.Count - 1];
                    int currentIndex = index[current];
                    bool found = false;

                    while (nextEdge[currentIndex] < count)
                    {
                        string neighbour = vertexIds[nextEdge[currentIndex]];

                        if (level[index[neighbour]] != level[currentIndex] + 1 ||
                            Residual(current, neighbour) <= 0)
                        {
                            yield return new AlgorithmStep(
                                AlgorithmStepType.ExamineEdge,
                                fromId: current,
                                toId: neighbour,
                                weight: capacity.GetValueOrDefault((current, neighbour), 0),
                                description: $"Ребро {current} - {neighbour} не может быть использовано в текущем пути.");

                            nextEdge[currentIndex]++;
                            continue;
                        }

                        yield return new AlgorithmStep(
                            AlgorithmStepType.ExamineEdge,
                            fromId: current,
                            toId: neighbour,
                            weight: capacity.GetValueOrDefault((current, neighbour), 0),
                            description: $"Рассматривается остаточная пропускная способность {current} - {neighbour}: {Residual(current, neighbour)}.");

                        pathEdges.Add((current, neighbour));
                        path.Add(neighbour);
                        found = true;

                        yield return new AlgorithmStep(
                            AlgorithmStepType.VisitVertex,
                            vertexId: neighbour,
                            description: $"Переход к вершине {neighbour}.");

                        break;
                    }

                    if (found)
                        continue;

                    // Возврат, если продолжение пути невозможно
                    path.RemoveAt(path.Count - 1);

                    if (pathEdges.Count > 0)
                        pathEdges.RemoveAt(pathEdges.Count - 1);

                    if (path.Count > 0)
                        nextEdge[index[path[path.Count - 1]]]++;
                }

                if (path.Count == 0)
                    break;

                // Вычисление пропускной способности найденного пути
                double pushed = double.PositiveInfinity;

                foreach (var edge in pathEdges)
                    pushed = Math.Min(pushed, Residual(edge.From, edge.To));

                if (pushed <= 0 || double.IsInfinity(pushed))
                    break;

                // Увеличение потока вдоль найденного пути
                foreach (var edge in pathEdges)
                {
                    UpdateFlow(edge.From, edge.To, pushed);
                    maxFlow += 0;

                    yield return new AlgorithmStep(
                        AlgorithmStepType.RelaxEdge,
                        fromId: edge.From,
                        toId: edge.To,
                        weight: capacity.GetValueOrDefault((edge.From, edge.To), 0),
                        distance: flow.GetValueOrDefault((edge.From, edge.To), 0),
                        description: $"Поток по ребру {edge.From} - {edge.To} увеличен. Добавлено: {pushed}, текущий поток: {flow.GetValueOrDefault((edge.From, edge.To), 0)}.");
                }

                maxFlow += pushed;

                yield return new AlgorithmStep(
                    AlgorithmStepType.VisitVertex,
                    vertexId: sink,
                    description: $"Найден увеличивающий путь. Величина добавленного потока: {pushed}. Общий поток: {maxFlow}.");
            }
        }

        // Поиск вершин, достижимых из истока в остаточной сети
        var reachable = new HashSet<string> { source };
        var reachQueue = new Queue<string>();
        reachQueue.Enqueue(source);

        while (reachQueue.Count > 0)
        {
            string current = reachQueue.Dequeue();

            foreach (string neighbour in vertexIds)
            {
                if (reachable.Contains(neighbour))
                    continue;

                if (Residual(current, neighbour) <= 0)
                    continue;

                reachable.Add(neighbour);
                reachQueue.Enqueue(neighbour);
            }
        }

        var edges = new List<FlowEdge>();

        foreach (var pair in capacity.OrderBy(p => p.Key.From).ThenBy(p => p.Key.To))
        {
            if (pair.Value == 0)
                continue;

            edges.Add(new FlowEdge(pair.Key.From, pair.Key.To, pair.Value, flow[pair.Key]));
        }

        List<string> minCutSource = reachable.OrderBy(id => id).ToList();
        List<string> minCutSink = vertexIds.Where(id => !reachable.Contains(id)).ToList();

        var details = new List<string>
        {
            $"Исток: {source}",
            $"Сток: {sink}",
            $"Максимальный поток: {maxFlow}",
            $"Вершины первой части минимального разреза: {string.Join(", ", minCutSource)}",
            $"Вершины второй части минимального разреза: {string.Join(", ", minCutSink)}",
            "Потоки по рёбрам:"
        };

        foreach (FlowEdge edge in edges)
            details.Add($"{edge.From} -> {edge.To}: {edge.Flow} / {edge.Capacity}");

        var result = new AlgorithmResult(
            "Алгоритм Диница",
            $"Максимальный поток равен {maxFlow}. Найден минимальный разрез.",
            details);

        yield return new AlgorithmStep(
            AlgorithmStepType.Complete,
            result: result,
            description: "Алгоритм Диница завершён.");
    }

    #endregion

    #region Output

    /// <summary>
    /// Вывод списка смежности
    /// </summary>
    public void PrintAdjacencyList()
    {
        Debug.Log($"Граф: {(IsDirected ? "ориентированный" : "неориентированный")}, " +
            $"{(IsWeighted ? "взвешенный" : "невзвешенный")}");

        Debug.Log($"Вершин: {VertexCount}, рёбер: {EdgeCount}");

        foreach (var vertex in vertices.Values.OrderBy(v => v.Id))
        {
            Console.Write($"{vertex.Id}: ");

            if (vertex.Neighbours.Count == 0)
            {
                Debug.Log("Нет рёбер");
                continue;
            }

            var edges = vertex.Neighbours.Values.OrderBy(e => e.To).Select(FormatEdge);

            Debug.Log(string.Join(", ", edges));
        }
    }

    /// <summary>
    /// Сохранение списка смежности в файл
    /// </summary>
    /// <param name="fileName"></param>
    public void SaveToFile(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Имя файла не может быть пустым");

        var lines = new List<string> { $"directed={IsDirected} weighted={IsWeighted}" };

        foreach (var vertex in vertices.Values.OrderBy(v => v.Id))
        {
            var edges = vertex.Neighbours.Values.Where(e => IsDirected || string.CompareOrdinal(e.From, e.To) <= 0);
            string neighbours = string.Join("; ", edges.OrderBy(e => e.To).Select(FormatEdge));
            lines.Add(vertex.Id + ": " + neighbours);
        }

        File.WriteAllLines(fileName, lines);
    }


    #endregion

    #region Other

    /// <summary>
    /// Создание списка смежности
    /// </summary>
    public List<Edge> GetEdges()
    {
        var result = new List<Edge>();

        foreach (var vertex in vertices.Values)
        {
            foreach (var edge in vertex.Neighbours.Values)
            {
                //if (!IsDirected && edge.From != edge.To)
                //{
                //    // добавляем связи лишь от меньшего к большему
                //    if (edge.From > edge.To)
                //        continue;
                //}

                result.Add(edge);
            }
        }

        return result;
    }

    private bool ValidateVertices(string from, string to)
    {
        if (!vertices.ContainsKey(from))
        {
            Debug.LogWarning("Ошибка: стартовой вершины не существует");
            return false;
        }

        if (!vertices.ContainsKey(to))
        {
            Debug.LogWarning("Ошибка: конечной вершины не существует");
            return false;
        }

        return true;
    }

    private bool ValidateEdge(string from, string to, double? weight)
    {
        if (!ValidateVertices(from, to))
            return false;

        if (!IsWeighted && weight.HasValue)
        {
            Debug.LogWarning("Ошибка: нельзя задать вес для невзвешенного графа");
            return false;
        }

        if (weight.HasValue && !ValidateWeight(weight.Value))
            return false;

        return true;
    }

    private static bool ValidateWeight(double weight)
    {
        if (double.IsNaN(weight) || double.IsInfinity(weight))
        {
            Debug.LogWarning("Ошибка: вес должен быть конечным числом");
            return false;
        }

        return true;
    }

    private static string FormatEdge(Edge edge)
    {
        string result = edge.To.ToString();

        if (edge.Weight.HasValue)
            result += $" [{edge.Weight.Value.ToString(CultureInfo.InvariantCulture)}]";

        if (!string.IsNullOrWhiteSpace(edge.Label))
            result += $" {{{edge.Label}}}";

        return result;
    }

    public class PathResult
    {
        public string Destination { get; }
        public List<string> Path { get; }
        public int Distance { get; }

        public PathResult(string destination, List<string> path, int distance)
        {
            Destination = destination;
            Path = path;
            Distance = distance;
        }
    }

    public class SpanningTreeEdge
    {
        public string From { get; }
        public string To { get; }
        public double Weight { get; }
        public SpanningTreeEdge(string from, string to, double weight)
        {
            From = from;
            To = to;
            Weight = weight;
        }
    }

    public class MinimumSpanningTreeResult
    {
        public List<SpanningTreeEdge> Edges { get; }
        public double TotalWeight { get; }
        public bool IsConnected { get; }
        public MinimumSpanningTreeResult(List<SpanningTreeEdge> edges, double totalWeight, bool isConnected)
        {
            Edges = edges;
            TotalWeight = totalWeight;
            IsConnected = isConnected;
        }
    }

    public class ShortestDistanceResult
    {
        public string Destination { get; }
        public double? Distance { get; }
        public ShortestDistanceResult(string destination, double? distance)
        {
            Destination = destination;
            Distance = distance;
        }
    }

    public class WeightedPathResult
    {
        public List<string> Path { get; }
        public double? Distance { get; }
        public WeightedPathResult(List<string> path, double? distance)
        {
            Path = path;
            Distance = distance;
        }
    }

    public class FlowEdge
    {
        public string From { get; }
        public string To { get; }
        public double Capacity { get; }
        public double Flow { get; }

        public FlowEdge(string from, string to, double capacity, double flow)
        {
            From = from;
            To = to;
            Capacity = capacity;
            Flow = flow;
        }
    }

    public class MaxFlowResult
    {
        public double MaxFlow { get; }
        public List<FlowEdge> Edges { get; }
        public List<string> MinCutSourceSide { get; }
        public List<string> MinCutSinkSide { get; }
        public MaxFlowResult(double maxFlow, List<FlowEdge> edges, List<string> minCutSourceSide, List<string> minCutSinkSide)
        {
            MaxFlow = maxFlow;
            Edges = edges;
            MinCutSourceSide = minCutSourceSide;
            MinCutSinkSide = minCutSinkSide;
        }
    }

    #endregion

    #region ReadFile

    private static void ParseHeader(string line, out bool directed, out bool weighted)
    {
        var match = Regex.Match(line, @"^directed=(true|false)\s+weighted=(true|false)",
            RegexOptions.IgnoreCase);

        if (!match.Success)
            throw new FormatException("Некорректный заголовок файла. Ожидается: directed=true weighted=false");

        directed = bool.Parse(match.Groups[1].Value);
        weighted = bool.Parse(match.Groups[2].Value);
    }

    private void ParseVertexLine(string line)
    {
        int separator = line.IndexOf(':');

        if (separator <= 0)
            throw new FormatException($"Ошибка: некорректная строка {line}");

        string id = line[..separator].Trim();

        //if (!int.TryParse(idText, out int id) || id < 0)
        //    throw new FormatException($"Ошибка: некорректный id вершины {idText}");

        AddVertexOrThrow(id);

        string neighboursText = line[(separator + 1)..].Trim();

        if (string.IsNullOrWhiteSpace(neighboursText))
            return;

        var neighbours = neighboursText.Split(';', StringSplitOptions.RemoveEmptyEntries);

        foreach (var neighbourText in neighbours)
            ParseEdge(id, neighbourText);
    }

    private void ParseEdge(string from, string text)
    {
        var match = Regex.Match(text,
            @"^(?<to>[^{}\[\]]+?)" +
            @"(?:\s*\[(?<weight>[+-]?(?:\d+(?:\.\d*)?|\.\d+))\])?" +
            @"(?:\s*\{(?<label>.*)\})?$");

        if (!match.Success)
            throw new FormatException($"Ошибка: некорректное ребро {text}");

        string to = match.Groups["to"].Value.Trim();
        double? weight = null;

        if (match.Groups["weight"].Success)
        {
            if (!double.TryParse(match.Groups["weight"].Value,
                NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedWeight))
            {
                throw new FormatException($"Ошибка: некорректный вес ребра {text}");
            }

            weight = parsedWeight;
        }

        string label = match.Groups["label"].Success ? match.Groups["label"].Value : null;

        // в неориентированном записываем рёбра лишь по 1 разу
        //if (!IsDirected)
        //{
        //    if (from > to)
        //        return;
        //}

        AddVertexOrThrow(to);

        if (!AddEdge(from, to, weight, label))
            throw new FormatException($"Ошибка: не удалось добавить ребро {text}");
    }

    private void AddVertexOrThrow(string id)
    {
        //if (id < 0)
        //    throw new FormatException("Ошибка: id вершины не может быть отрицательным");

        if (!vertices.ContainsKey(id))
            vertices.Add(id, new Vertex(id));
    }

    #endregion
}