using UnityEngine;

public class FindPathTest : MonoBehaviour
{
    void Start()
    {
        foreach (Transform t in FindObjectsOfType<Transform>(true))
        {
            if (t.name == "Board" || t.name == "BottomCells")
            {
                Debug.Log($"🔍 Found {t.name}, full path: {GetFullPath(t)}");
            }
        }
    }

    private string GetFullPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
