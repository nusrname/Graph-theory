using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GraphLayout
{
    private readonly int iterations;
    private readonly float spacing;
    private readonly float centerForce;
    private readonly float maxRadius;

    public GraphLayout(int iterations = 300, float spacing = 4f, float centerForce = 0.03f, float maxRadius = 25f)
    {
        this.iterations = iterations;
        this.spacing = spacing;
        this.centerForce = centerForce;
        this.maxRadius = maxRadius;
    }

    public Dictionary<string, Vector2> CalculateLayout(Graph graph)
    {
        var vertices = graph.GetVertices();
        var edges = graph.GetUniqueEdges();

        int count = vertices.Count;
        var positions = new Dictionary<string, Vector2>();
        var forces = new Dictionary<string, Vector2>();

        if (count == 0)
            return positions;

        float k = spacing;
        float initialRadius = Mathf.Max(k, Mathf.Sqrt(count) * k * 0.5f);

        // Начальное размещение.
        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count;
            float radius = initialRadius * Random.Range(0.95f, 1.05f);
            positions[vertices[i].Id] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }

        // Для расчёта сил используем уникальные пары вершин.
        var connectedPairs = new HashSet<(string, string)>();

        foreach (var edge in edges)
        {
            if (edge.From == edge.To)
                continue;

            string a = edge.From;
            string b = edge.To;

            if (string.CompareOrdinal(a, b) > 0)
                (a, b) = (b, a);

            connectedPairs.Add((a, b));
        }

        for (int iteration = 0; iteration < iterations; iteration++)
        {
            forces.Clear();

            foreach (var vertex in vertices)
                forces[vertex.Id] = Vector2.zero;

            // Отталкивание всех вершин.
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    string idA = vertices[i].Id;
                    string idB = vertices[j].Id;

                    Vector2 delta = positions[idA] - positions[idB];
                    float distance = Mathf.Max(delta.magnitude, 0.01f);

                    Vector2 force = delta.normalized * (k * k / distance);

                    forces[idA] += force;
                    forces[idB] -= force;
                }
            }

            // Притяжение связанных вершин.
            foreach (var pair in connectedPairs)
            {
                Vector2 delta = positions[pair.Item2] - positions[pair.Item1];
                float distance = Mathf.Max(delta.magnitude, 0.01f);

                Vector2 force = delta.normalized * (distance * distance / k);

                forces[pair.Item1] += force;
                forces[pair.Item2] -= force;
            }

            // Ограничение перемещения и центрирование.
            float progress = (float)iteration / iterations;
            float temperature = k * (1f - progress);

            foreach (var vertex in vertices)
            {
                string id = vertex.Id;
                Vector2 position = positions[id];

                forces[id] -= position * centerForce * (1f + position.magnitude / maxRadius);

                Vector2 force = forces[id];
                float magnitude = force.magnitude;

                if (magnitude > 0.001f)
                {
                    Vector2 displacement = force.normalized * Mathf.Min(magnitude, temperature);
                    positions[id] += displacement;
                }
            }
        }

        foreach (string id in positions.Keys.ToList())
        {
            Vector2 position = positions[id];

            if (position.magnitude > maxRadius)
                positions[id] = position.normalized * maxRadius;
        }

        return positions;
    }
}