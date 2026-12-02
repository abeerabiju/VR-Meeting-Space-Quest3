using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public class ReplaceRoomWithPrefabs
{
    static ReplaceRoomWithPrefabs()
    {
        EditorApplication.delayCall += AutoRunOnLoad;
    }

    private static void AutoRunOnLoad()
    {
        if (SessionState.GetBool("RoomFurnitureReplaced_AutoDone_V7", false)) return;
        SessionState.SetBool("RoomFurnitureReplaced_AutoDone_V7", true);
        ExecuteReplacement();
    }

    [MenuItem("Tools/Meeting Room/Replace Room Furniture With Prefabs")]
    public static void ManualReplacement()
    {
        ExecuteReplacement();
    }

    [MenuItem("Tools/Meeting Room/Clear Whiteboard %#c")] // Shortcut: Ctrl + Shift + C
    public static void ClearWhiteboardMenuItem()
    {
        var canvases = Object.FindObjectsByType<WhiteboardCanvas>(FindObjectsSortMode.None);
        foreach (var c in canvases)
        {
            c.Clear();
        }
        var buttons = Object.FindObjectsByType<WhiteboardClearButton>(FindObjectsSortMode.None);
        foreach (var b in buttons)
        {
            b.PressButton();
        }
        Debug.Log("🟢 [Whiteboard] Board cleared successfully!");
    }

    public static void ExecuteReplacement()
    {
        // 1. Ensure SampleScene is active/open
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        }

        // 2. Make sure props and realistic furniture prefabs exist and are refreshed
        PenPrefabBuilder.BuildAllProps();
        FurniturePrefabBuilder.BuildAllPrefabs();

        // 3. Regenerate the room using the modular prefabs (Table, Chairs, Sofa, Whiteboard, Door, Corridor, Plants)
        RoomGeneratorEditor.GenerateRoom();

        // 4. Save active scene
        if (scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"🟢 [Agent] Successfully replaced room furniture, door, interactive whiteboard, and grabbable markers in scene '{scene.name}'!");
        }
    }
}
