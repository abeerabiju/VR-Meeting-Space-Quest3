# Room upgrade — single Quest

Open this project with Unity 6000.3.24f1, then open Assets/Scenes/SampleScene.unity. The room upgrade is already saved in the scene; no setup menu or network connection is needed for the new decoration.

Changes: walnut presentation wall, navy acoustic panels, champagne trim, carpet under the meeting table, twin ceiling light strips, lounge console and geometric wall artwork, and coordinated furniture/wall colors. The existing door, whiteboard and props are retained. Decorative additions have no colliders and add no realtime lights. Emissive strips are visible surfaces; they do not illuminate the room unless you bake lighting.

The root Room_ArchitecturalUpgrade groups all new decoration. Disable it in the Hierarchy to hide the added geometry. Upgrade-Room.ps1 is the one-time authoring script; it exits without changes if the upgrade already exists. Do not regenerate the old room unless you intend to rebuild the original layout.

This delivery adds room visuals only. It does not add multiplayer or personal Meta avatars. The earlier source project's existing session/avatar scripts remain as supplied. Any Meta Avatars sample compile errors on the destination machine still need the API correction previously discussed.

Install the editor with Android Build Support, SDK/NDK and OpenJDK for Quest builds. Package restore requires internet access. The project has not been opened/rendered or compiled in Unity here, because the editor is unavailable. Check appearance and performance on the Quest before final use.

## Built-in room avatars

Ari, Jules, and Sam are visible in SampleScene as stationary room occupants. They use Unity primitives and local materials and require no Meta App ID, avatar download, or multiplayer. Hide Room_BuiltInAvatars in the Hierarchy to remove them from view.
