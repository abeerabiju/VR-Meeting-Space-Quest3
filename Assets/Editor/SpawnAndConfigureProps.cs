using UnityEngine;
using UnityEditor;
using Oculus.Interaction;

[InitializeOnLoad]
public class SpawnAndConfigureProps
{
    static SpawnAndConfigureProps()
    {
        EditorApplication.delayCall += RunSetup;
    }

    static void RunSetup()
    {
        if (SessionState.GetBool("PropsSetupDone3", false)) return;
        SessionState.SetBool("PropsSetupDone3", true);

        // Path to the official Meta Building Block Grabbable Cube
        string prefabPath = "Packages/com.meta.xr.sdk.interaction.ovr/Editor/Blocks/InteractableItems/Prefabs/[BB] Grabbable Cube.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        // Load modern URP prop material
        Material propMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GeneratedBoardroom/MeetingPropMat.mat");

        // Find existing props or cubes to configure
        GameObject[] existing = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (GameObject go in existing)
        {
            if (go.name.Contains("MeetingProp") || go.name.Contains("[BB] Grabbable Cube") || go.name.Contains("[BuildingBlock] Cube"))
            {
                ConfigureProp(go, propMat);
            }
        }
    }

    public static void ConfigureProp(GameObject cube, Material propMat)
    {
        // 1. Solid Box Collider (NOT a trigger, so it collides with table and floor)
        BoxCollider box = cube.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.isTrigger = false;
        }

        // 2. Physics & Gravity
        Rigidbody rb = cube.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        // 3. URP Material (Fix pink/magenta shader)
        Renderer rend = cube.GetComponentInChildren<Renderer>();
        if (rend != null && propMat != null)
        {
            rend.sharedMaterial = propMat;
        }

        // 4. Two-Handed Handover Grabbable
        Grabbable grabbable = cube.GetComponent<Grabbable>();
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
        }

        // 5. PassableObject script
        PassableObject passable = cube.GetComponent<PassableObject>();
        if (passable == null)
        {
            passable = cube.AddComponent<PassableObject>();
        }
        if (rend != null) passable.targetRenderer = rend;
    }
}
