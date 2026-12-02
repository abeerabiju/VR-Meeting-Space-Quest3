# Fix the Meta Avatars sample errors

The older project copied optional Meta Avatars sample scripts into Assets at startup. In the current Platform SDK the sample's AvatarEditorUtils.cs references an unavailable CAPI method and casts AvatarEditorOptions to IntPtr, causing CS0234 and CS0030. This project no longer imports those samples automatically. The built-in room avatars are independent of them.

Extract MRQ-Boardroom-Fixed.zip to a new folder and add that project to Unity Hub. Do not extract over the old folder, because the old imported sample files would remain. Open SampleScene using Unity 6000.3.24f1.

To preserve work in an existing copy, close Unity, replace Assets/Editor/AvatarSampleImporter.cs with the one from the fixed project, and move Assets/Samples/Meta Avatars SDK/40.0.1 (and its adjacent 40.0.1.meta, if present) outside Assets. Reopen Unity. Keep the moved folder if you need the optional sample scenes later.
