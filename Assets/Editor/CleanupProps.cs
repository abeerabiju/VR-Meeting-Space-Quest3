using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public class CleanupProps
{
    static CleanupProps()
    {
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (SessionState.GetBool("CleanupPropsDone", false)) return;
        SessionState.SetBool("CleanupPropsDone", true);

        GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        GameObject keeper = null;
        int deletedCount = 0;

        foreach (GameObject go in allObjects)
        {
            if (go.name.Contains("MeetingProp_Notepad") || 
                go.name.Contains("[BB] Grabbable Cube") || 
                go.name.Contains("[BuildingBlock] Cube"))
            {
                if (keeper == null)
                {
                    // Keep the first one we find
                    keeper = go;
                    keeper.name = "MeetingProp_Notepad_Main";
                    keeper.transform.position = new Vector3(0, 1.0f, 0); // Center of the table
                }
                else
                {
                    // Destroy the extras!
                    GameObject.DestroyImmediate(go);
                    deletedCount++;
                }
            }
        }

        Debug.Log($"?? [Agent] Cleanup complete! Kept 1 prop and deleted {deletedCount} extras.");
    }
}
