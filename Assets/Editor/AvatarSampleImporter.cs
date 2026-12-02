using UnityEditor;
using UnityEngine;

// The built-in room avatars do not require the Meta Avatars sample scenes.
public static class AvatarSampleImporter
{
    [MenuItem("Tools/Meeting Room/Open Meta Building Blocks")]
    public static void OpenBuildingBlocks()
    {
        if (!EditorApplication.ExecuteMenuItem("Meta/Tools/Building Blocks"))
            Debug.LogWarning("Open the Building Blocks panel from the Meta menu.");
    }
}
