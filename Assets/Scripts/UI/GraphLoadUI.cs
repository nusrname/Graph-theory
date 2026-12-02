using TMPro;
using UnityEngine;

public class GraphLoadUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private GraphFileManager fileManager;

    public void LoadGraph()
    {
        if (inputField == null || fileManager == null)
            return;

        fileManager.LoadFromPersistentData(inputField.text.Trim());
    }
}