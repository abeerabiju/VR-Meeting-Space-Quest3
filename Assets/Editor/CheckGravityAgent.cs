using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public class CheckGravityAgent
{
    static CheckGravityAgent()
    {
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (SessionState.GetBool("CheckGravityDone", false)) return;
        SessionState.SetBool("CheckGravityDone", true);

        GameObject[] cubes = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (GameObject go in cubes)
        {
            if (go.name.Contains("[BuildingBlock] Cube") || go.name.Contains("[BB] Grabbable Cube"))
            {
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Debug.Log($"[Agent] Cube '{go.name}': UseGravity={rb.useGravity}, IsKinematic={rb.isKinematic}");
                    // Fix it if needed!
                    if (!rb.useGravity || rb.isKinematic)
                    {
                        rb.useGravity = true;
                        rb.isKinematic = false;
                        Debug.Log($"?? [Agent] Fixed Gravity on {go.name}!");
                    }
                }
            }
        }
    }
}
