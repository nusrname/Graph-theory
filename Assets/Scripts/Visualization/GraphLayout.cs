using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GraphLayout
{
    private readonly int iterations;
    private readonly float spacing;
    private readonly float centerForce;

    public GraphLayout(int iterations = 200, float spacing = 1f, float centerForce = 0.05f)
    {
        this.iterations = iterations;
        this.spacing = spacing;
        this.centerForce = centerForce;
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

        // Начальное размещение по окружности.
        float initialRadius = Mathf.Max(1f, Mathf.Sqrt(count) * spacing);

        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count;
            string id = vertices[i].Id;

            positions[id] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * initialRadius;
        }

        float area = Mathf.Pow(initialRadius * 2f, 2f);
        float k = Mathf.Sqrt(area / count);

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
            foreach (var edge in edges)
            {
                if (edge.From == edge.To)
                    continue;

                Vector2 delta = positions[edge.To] - positions[edge.From];
                float distance = Mathf.Max(delta.magnitude, 0.01f);

                Vector2 force = delta.normalized * (distance * distance / k);

                forces[edge.From] += force;
                forces[edge.To] -= force;
            }

            // Ограничение перемещения и притяжение к центру.
            float temperature = initialRadius * (1f - (float)iteration / iterations);

            foreach (var vertex in vertices)
            {
                string id = vertex.Id;
                Vector2 position = positions[id];

                forces[id] -= position * centerForce;

                Vector2 force = forces[id];
                float magnitude = force.magnitude;

                if (magnitude > 0.001f)
                {
                    Vector2 displacement = force.normalized * Mathf.Min(magnitude, temperature);
                    positions[id] += displacement;
                }
            }
        }

        // Нормализация размера результата.
        float maxDistance = positions.Values.Max(p => p.magnitude);

        if (maxDistance > 0.001f)
        {
            float scale = spacing / maxDistance;

            foreach (string id in positions.Keys.ToList())
                positions[id] *= scale;
        }

        return positions;
    }
}