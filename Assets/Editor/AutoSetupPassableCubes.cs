using UnityEngine;
using UnityEditor;
using Oculus.Interaction;

[InitializeOnLoad]
public class AutoSetupPassableCubes
{
    static AutoSetupPassableCubes()
    {
        EditorApplication.delayCall += RunSetup;
    }

    static void RunSetup()
    {
        if (SessionState.GetBool("AutoPassableSetupDone2", false)) return;
        SessionState.SetBool("AutoPassableSetupDone2", true);

        Material propMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GeneratedBoardroom/MeetingPropMat.mat");

        GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int updatedCount = 0;

        foreach (GameObject go in allObjects)
        {
            if (go.name.Contains("[BuildingBlock] Cube") || go.name.Contains("[BB] Grabbable Cube") || go.name.Contains("MeetingProp"))
            {
                // Fix Collider: Solid, not trigger!
                BoxCollider box = go.GetComponent<BoxCollider>();
                if (box != null && box.isTrigger)
                {
                    box.isTrigger = false;
                }

                // Fix Rigidbody: Gravity, non-kinematic, continuous dynamic
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.useGravity = true;
                    rb.isKinematic = false;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }

                // Fix Material: Ensure URP Lit material
                Renderer rend = go.GetComponentInChildren<Renderer>();
                if (rend != null && propMat != null)
                {
                    if (rend.sharedMaterial == null || rend.sharedMaterial.shader == null || rend.sharedMaterial.shader.name == "Standard")
                    {
                        rend.sharedMaterial = propMat;
                    }
                }

                Grabbable grabbable = go.GetComponent<Grabbable>();
                if (grabbable != null)
                {
                    SerializedObject so = new SerializedObject(grabbable);
                    SerializedProperty transferProp = so.FindProperty("_transferOnSecondSelection");
                    if (transferProp != null)
                    {
                        transferProp.boolValue = true;
                        so.ApplyModifiedProperties();
                    }
                    else
                    {
                        grabbable.TransferOnSecondSelection = true;
                    }

                    PassableObject passable = go.GetComponent<PassableObject>();
                    if (passable == null)
                    {
                        passable = go.AddComponent<PassableObject>();
                    }

                    if (rend != null)
                    {
                        passable.targetRenderer = rend;
                    }

                    updatedCount++;
                }
            }
        }

        if (updatedCount > 0)
        {
            Debug.Log($"🟢 [Agent] Configured {updatedCount} props with solid colliders, continuous physics, and URP materials!");
        }
    }
}
