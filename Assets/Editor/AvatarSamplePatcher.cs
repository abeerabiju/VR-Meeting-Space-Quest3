using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fixes the Meta Avatars SDK 40.0.1 "Sample Scenes" sample so it compiles with Meta XR Platform SDK 207.
///
/// Why: the sample's AvatarEditorUtils.cs calls Oculus.Platform.CAPI.ovr_Avatar_LaunchAvatarEditor, which is
/// no longer public in Platform SDK 207 (errors CS0234 / CS0030). Platform SDK 207 offers the public
/// replacement Oculus.Platform.Avatar.LaunchAvatarEditor(AvatarEditorOptions), returning the same
/// Request&lt;AvatarEditorResult&gt; type.
///
/// The sample lives in Assets/Samples (ignored by git, re-created by "Import" in the Package Manager),
/// so this patch must be applied again after every import. Runs only when chosen from the menu.
/// See SETUP.md.
/// </summary>
public static class AvatarSamplePatcher
{
    private const string SamplesRoot = "Assets/Samples/Meta Avatars SDK";
    private const string FileName = "AvatarEditorUtils.cs";

    private const string OldCode =
        "var result = new Request<Oculus.Platform.Models.AvatarEditorResult>(Oculus.Platform.CAPI.ovr_Avatar_LaunchAvatarEditor((IntPtr)options));";

    private const string NewCode =
        "var result = Oculus.Platform.Avatar.LaunchAvatarEditor(options); // MRQ patch: Platform SDK 207 (see Assets/Editor/AvatarSamplePatcher.cs)";

    [MenuItem("Tools/Meeting Room/Setup/Patch Avatars Sample")]
    public static void Patch()
    {
        if (!Directory.Exists(SamplesRoot))
        {
            EditorUtility.DisplayDialog("Patch Avatars Sample",
                "The Meta Avatars SDK sample is not imported yet.\n\n" +
                "Window > Package Manager > Meta Avatars SDK > Samples > Sample Scenes > Import, then run this again.",
                "OK");
            return;
        }

        string[] files = Directory.GetFiles(SamplesRoot, FileName, SearchOption.AllDirectories);
        int patched = 0, alreadyDone = 0, unknown = 0;

        foreach (string path in files)
        {
            string text = File.ReadAllText(path);
            if (text.Contains(OldCode))
            {
                File.WriteAllText(path, text.Replace(OldCode, NewCode));
                patched++;
                Debug.Log($"[AvatarSamplePatcher] Patched {path}");
            }
            else if (text.Contains("Oculus.Platform.Avatar.LaunchAvatarEditor(options)"))
            {
                alreadyDone++;
            }
            else
            {
                unknown++;
                Debug.LogWarning($"[AvatarSamplePatcher] {path} does not contain the expected code; left unchanged.");
            }
        }

        if (patched > 0)
        {
            AssetDatabase.Refresh();
        }

        EditorUtility.DisplayDialog("Patch Avatars Sample",
            $"Files found: {files.Length}\nPatched now: {patched}\nAlready patched: {alreadyDone}\nUnrecognised (unchanged): {unknown}",
            "OK");
    }
}
