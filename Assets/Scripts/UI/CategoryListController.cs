using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class CategoryListController : MonoBehaviour
{
    private List<CategoryButton> buttons;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        buttons = GetComponentsInChildren<CategoryButton>().ToList();
    }

    public void Open(CategoryButton activeButton)
    {
        foreach (var button in buttons)
        {
            if (button == activeButton)
                continue;

            button.Hide();
        }
    }
}
