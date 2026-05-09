using UnityEngine;

public class Canva : MonoBehaviour
{
    private void Awake()
    {
        if (FindFirstObjectByType<TableFactory>() != null)
        {
            return;
        }

        GameObject tableObject = new GameObject("TableFactory", typeof(RectTransform), typeof(TableFactory));
        tableObject.transform.SetParent(transform, false);
    }
}
