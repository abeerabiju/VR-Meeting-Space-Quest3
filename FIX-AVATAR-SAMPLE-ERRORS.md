# Fix the Meta Avatars sample errors

The older project copied optional Meta Avatars sample scripts into Assets at startup. In the current Platform SDK the sample's AvatarEditorUtils.cs references an unavailable CAPI method and casts AvatarEditorOptions to IntPtr, causing CS0234 and CS0030. This project no longer imports those samples automatically. The built-in room avatars are independent of them.

Extract MRQ-Boardroom-Fixed.zip to a new folder and add that project to Unity Hub. Do not extract over the old folder, because the old imported sample files would remain. Open SampleScene using Unity 6000.3.24f1.

To preserve work in an existing copy, close Unity, replace Assets/Editor/AvatarSampleImporter.cs with the one from the fixed project, and move Assets/Samples/Meta Avatars SDK/40.0.1 (and its adjacent 40.0.1.meta, if present) outside Assets. Reopen Unity. Keep the moved folder if you need the optional sample scenes later.

---

## Update 2026-12-09 — the sample IS needed; import it and patch one line

*This supersedes the advice above to keep the sample out of Assets. The text above is kept as history.*

**Why it is needed:** the Meta **Networked Avatar** Building Block uses files from the Avatars SDK "Sample Scenes" sample (verified in `com.meta.xr.sdk.core` 205.0.0 and `com.meta.xr.sdk.avatars` 40.0.1): `SampleInputManager`, `OvrAvatarAnimationBehavior` and the `Humanoid Avatar Rig v3 Variant` prefab. `SampleScene.unity` also references `SampleInputManager`. Meta's Project Setup Tool reports *"Missing packages: com.meta.xr.sdk.avatars:Sample Scenes"* until it is imported. Importing it also restores `Assets/StreamingAssets/BehaviorAssets/*.zip`.

**Why it breaks:** the sample was written for Platform SDK 69; this project uses Platform SDK 207, where `Oculus.Platform.CAPI` is not public. Only one line fails (`AvatarEditorUtils.cs`, line 54 → CS0234 + CS0030).

**Fix** (the one-line edit was tested by hand on the university PC on 2026-12-09; the menu item below was added afterwards and is not yet tested in Unity):
1. *Window → Package Manager → Meta Avatars SDK → Samples → Sample Scenes → Import.*
2. *Tools → Meeting Room → Setup → Patch Avatars Sample* (added in `Assets/Editor/AvatarSamplePatcher.cs`). It replaces line 54 with the public Platform SDK 207 API:
   `var result = Oculus.Platform.Avatar.LaunchAvatarEditor(options);`
   It changes nothing if the file is already patched.
   If Unity has not loaded the menu yet, make the same one-line edit by hand in
   `Assets/Samples/Meta Avatars SDK/40.0.1/Sample Scenes/Scripts/Utility/AvatarEditorUtils.cs`.
3. Repeat step 2 after every re-import of the sample (`Assets/Samples/` is ignored by git, so the patch cannot be stored in the repository).

The Avatar Editor itself is not used by this project (no App ID, sample avatars only — see `plan.md` §4).
