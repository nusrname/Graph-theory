using UnityEngine;
using UnityEngine.UI;

public class CategoryButton : MonoBehaviour
{
    [SerializeField] private Button toggleButton;
    [SerializeField] private Transform Content;

    private void Start()
    {
        Hide();
        toggleButton.onClick.AddListener(() =>
        {
            if (Content.gameObject.activeSelf)
                Hide();
            else
                Show();
        });
    }

    public void Hide()
    {
        if (Content.gameObject.activeSelf)
            Content.gameObject.SetActive(false);
    }

    private void Show()
    {
        Content.gameObject.SetActive(true);
        transform.parent.GetComponent<CategoryListController>().Open(this);
    }
}
