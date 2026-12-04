using TMPro;
using UnityEngine;

public class VertexView : MonoBehaviour
{
    [SerializeField] private TMP_Text idText;
    [SerializeField] private SpriteRenderer outlineRenderer;
    [SerializeField] private SpriteRenderer fillRenderer;

    public string Id { get; private set; }

    public Graph.Vertex Content { get; private set; }

    public void Initialize(Graph.Vertex vertex, Vector2 position)
    {
        Id = vertex.Id;
        Content = vertex;

        SetPosition(position);

        if (idText != null)
        {
            idText.text = vertex.Id;

            if (idText.TryGetComponent<MeshRenderer>(out var textRenderer))
                textRenderer.sortingOrder = 11;
        }
    }

    public void SetSelected(bool selected)
    {
        if (fillRenderer != null)
            fillRenderer.color = selected ? new Color(0.85f, 0.60f, 0.21f) : Color.white;
    }

    public void SetPosition(Vector2 position)
    {
        transform.localPosition = position;
    }
}