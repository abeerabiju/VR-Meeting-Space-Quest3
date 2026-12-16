# plan.md — Phase 1 Technical Audit and Change Plan

**Project:** VR Meeting Space for Meta Quest 3
**Repository:** https://github.com/abeerabiju/VR-Meeting-Space-Quest3 (baseline commit `b3ddc0c`)
**Unity:** 6000.3.24f1 (fixed — never upgrade without explicit approval)
**Audit date:** 2026-12-02
**Audit type:** Static, read-only. Unity Editor is not installed on the audit machine. **Nothing in this document was compiled, run in Play Mode, built, or tested on a Quest.**

> **Status: AWAITING APPROVAL.** No project file will be changed until items are approved. Approve by item number (e.g. "approve A1–A4").

---

## 1. Summary

| Area | Finding | Severity |
|---|---|---|
| Script references | 6 runtime scripts have **no `.meta` file**. The scene and prefabs reference them by GUIDs that no longer exist, so whiteboard, markers, tablet and session manager would show **"Missing Script"**. Original GUIDs recovered (§3, A1). | **Critical** |
| Auto-running editor scripts | 6 editor scripts are `[InitializeOnLoad]`. On every Unity start, one of them **destroys and regenerates the whole room, rebuilds all prefabs and saves the scene**; another **deletes and renames props**. Any manual scene edit is silently lost. | **Critical** |
| Networking | Scene contains **two NetworkManagers** and **two Networked Avatar spawners**. | **Critical** |
| Multiplayer reality | No project script uses Netcode. Grabbing, whiteboard, door, seating, invite and removal are **single-user / local only**. | High (scope) |
| Matchmaking | `Auto Matchmaking` block puts **every player into one room** (contradicts invite-only), max **4** players (room has 10 seats), needs a Unity Cloud project link — **not linked**. | High |
| Invite-only / moderation | `MeetingSessionManager` is a **local simulation**: hard-coded fake participants, fixed code `MRQ-7842`, NGO `ConnectionApproval` is off. | High |
| Avatar assets | The 4 Avatars SDK `StreamingAssets` zips were LFS stubs and are gone (see `MISSING-ASSETS.md`). Meta docs say the SDK copies them at build time — must be verified. | High (verify) |
| Meta App ID | `OculusPlatformSettings` App IDs are empty. Platform Init, Networked Avatar and Quest-account avatars need one. | High (external) |
| Android | Package ID is Unity's template default; no explicit INTERNET permission; microphone used by avatar lip-sync. | Medium |
| Packages | Two pre-release/experimental packages; URP lock entry is the Unity 6.0 version; NGO 2.2.0 is old. | Medium |
| Docs | Docs claim features as "Verified (Sim)" that are single-user only; ADR-006 describes Platform invites/voice that do not exist; ProBuilder is mentioned but not installed. | Medium |

---

## 2. Facts vs. inferences

**Verified directly from files:** everything in §3 tables except where the *Risk/Verify* column says "Verify in Unity".

**Inferences (need Unity or Quest to confirm):**
- That missing `.meta` files cause "Missing Script" — standard Unity behaviour, but the exact Console output is unverified.
- That the Avatars SDK 40.0.1 copies `OvrAvatar2Assets.zip` / behavior zips at build time ([Meta docs](https://developers.meta.com/horizon/documentation/unity/meta-avatars-config-project/)).
- How two active NetworkManagers behave in NGO 2.2.0 — undefined; must be reduced to one regardless.
- The backend of Meta's **Custom Matchmaking** block for NGO is not stated in Meta's docs; must be read from the package source on the Unity PC.

---

## 3. Proposed changes

Risk: **Low** = isolated, easy to revert · **Med** = touches scene/prefab/settings · **High** = architecture or behaviour change.
"Where" = **Static** (I can do it here by editing files) or **Editor** (must be done in Unity on the other PC; I write the steps).

### A. Blockers — make the project open safely (recommended first)

> **Status 2026-12-09:** A1–A6 **approved and applied** (static only, not yet compiled in Unity). Static checks: no duplicate GUIDs, every `.cs` file and folder under `Assets/` has a `.meta`, the 6 recovered GUIDs each resolve to exactly one `.meta`, no `[InitializeOnLoad]` left in project scripts (except the URP template's `TutorialInfo/.../ReadmeEditor.cs`, which only selects the Readme and was left alone). A7–A8 still pending (Editor steps).

| # | File | Problem | Proposed change | Risk | Where |
|---|---|---|---|---|---|
| A1 | `Assets/Scripts/Whiteboard/WhiteboardPen.cs.meta`, `WhiteboardCanvas.cs.meta`, `WhiteboardClearButton.cs.meta`, `Assets/Scripts/Session/MeetingSessionManager.cs.meta`, `MeetingTabletUI.cs.meta`, `MeetingTabletButton.cs.meta` (new) | `.meta` missing; references in scene/prefabs point to GUIDs that do not exist → Missing Script. | Recreate each `.meta` with the **original GUID** recovered from the references: WhiteboardPen `f2c834fa6eaa5bf4c9e862252d610a63`, WhiteboardCanvas `cddb617fbc63b5e47924d611b58cdea1`, WhiteboardClearButton `b2831b56536b7b945a2d6c42b1ccfff1`, MeetingSessionManager `b47479d3554ab17448fc6b7b0ab342b3`, MeetingTabletUI `271677dda82802644a12d384bbcc1d3e`, MeetingTabletButton `990e43f64402f4c47937d412c373a206`. Each GUID was found consistently and is not used by any other asset. | Low | Static |
| A2 | `Assets/Scripts/Session.meta`, `Assets/Scripts/Whiteboard.meta`, `.meta` for 5 editor scripts (`AvatarSampleImporter`, `FurniturePrefabBuilder`, `PenPrefabBuilder`, `QuestApkBuild`, `ReplaceRoomWithPrefabs`) (new) | Missing; Unity would generate random GUIDs on each fresh clone. Not referenced by assets, so any stable GUID is safe. | Add `.meta` files with new fixed GUIDs so every clone is identical. | Low | Static |
| A3 | `Assets/Editor/ReplaceRoomWithPrefabs.cs` | Auto-runs once per editor session: rebuilds prefabs, regenerates room, **saves scene**. | Remove `[InitializeOnLoad]` + auto-run handler. Keep the menu items (manual use only). | Med | Static |
| A4 | `Assets/Editor/CleanupProps.cs` | Auto-runs: **destroys** extra props, renames and moves a prop. | Remove auto-run; turn into a menu item `Tools/Meeting Room/Maintenance/Cleanup Props`. | Low | Static |
| A5 | `Assets/Editor/AutoSetupPassableCubes.cs`, `SpawnAndConfigureProps.cs`, `CheckGravityAgent.cs` | Auto-run: silently change physics/materials/components on scene objects each session. Their results are already saved in the scene. | Remove auto-run; turn into menu items under `Tools/Meeting Room/Maintenance/`. | Low | Static |
| A6 | `Assets/Editor/FurniturePrefabBuilder.cs` | Auto-run rebuilds prefabs only if missing (relatively safe) but also overwrites shared materials. | Remove auto-run; keep menu item. | Low | Static |
| A7 | `Assets/Scenes/SampleScene.unity` | **Two** NetworkManagers (`[BuildingBlock] Network Manager` GameObject + `[BuildingBlock] NetworkManager` prefab instance) and **two** Networked Avatar spawners (GameObject + prefab instance). Also 3 disabled extra `Main Camera` objects tagged `MainCamera`. | Keep exactly one of each — the ones registered in the Building Blocks window — and delete the duplicates and the 3 extra cameras. **Done in the Editor**, not by YAML editing (removing scene objects by hand can break internal file IDs). I will write exact steps. | Med | Editor |
| A8 | `Assets/StreamingAssets/...` (4 avatar zips) | Real files missing (LFS stubs). | Verify on Unity PC: build once, check whether the SDK restores them in `StreamingAssets`; if not, re-import Avatars SDK 40.0.1 sample assets. Commit restored files (LFS). | Med | Editor |

### B. Project / build configuration

| # | File | Problem | Proposed change | Risk | Where |
|---|---|---|---|---|---|
| B1 | `ProjectSettings/ProjectSettings.asset` | Package ID `com.UnityTechnologies.com.unity.template.urpblank`, company `DefaultCompany`, product `MRQ`. Quest uses the package ID as app identity. | Set product name `VR Meeting Space`, company and package ID (e.g. `com.<you>.vrmeetingspace`) — **you choose the ID**. Must match the Meta Developer Dashboard app later. | Med | Static |
| B2 | `ProjectSettings/ProjectSettings.asset` (`ForceInternetPermission: 0`), `Assets/Plugins/Android/AndroidManifest.xml` | No explicit INTERNET permission; remote multiplayer needs it. Avatar lip-sync (`LipSyncInput`, `CaptureAudio=1`) uses the microphone → needs `RECORD_AUDIO`. | Set Internet Access = Require. Microphone permission depends on the **voice decision** (C-decisions). | Low | Static |
| B3 | `Packages/manifest.json` | `com.unity.ai.assistant 2.19.0-pre.2` and `com.unity.pipeline 0.7.0-exp.1` are pre-release; nothing depends on them; may fail to resolve on 6.3. | Remove both. | Low–Med | Static |
| B4 | `Packages/manifest.json` / lock | URP pinned to `17.0.4` (Unity 6.0). Unity 6.3 ships URP 17.3.x. | **Do not edit by hand.** Let Unity 6.3 update it on first open, then commit the files Unity rewrites. | Low | Editor |
| B5 | `Packages/manifest.json` | NGO `2.2.0`. Unity 6.3 supports NGO 2.x only; current 2.x line is much newer ([Unity forum](https://discussions.unity.com/t/netcode-for-gameobjects-1-x-deprecation-in-6000-3-editor/1674997)). NGO 3.x requires Unity 6.7 — **not allowed**. | After A-items pass, consider upgrading to the latest NGO 2.x that the Meta Building Blocks accept. Separate approval; test before committing. | Med | Editor |
| B6 | `Packages/manifest.json` | ProBuilder is a professor requirement for furniture but is **not installed**; furniture is built from Unity primitives. | Decision needed: install ProBuilder for future furniture, or record that primitives were accepted. | Low | Decision |
| B7 | `ProjectSettings/EditorBuildSettings.asset` | References `Unity.XR.Oculus.Settings`, but the Oculus XR plugin package is not installed (project uses OpenXR). | Leave for now; remove the stale entry via Editor if it produces warnings. | Low | Editor |

### C. Multiplayer features (larger; need your decisions first)

| # | File | Problem | Proposed change | Risk | Where |
|---|---|---|---|---|---|
| C1 | Scene: `[BuildingBlock] Auto Matchmaking` | Joins everyone into one room; max 4 players; needs Unity Cloud link (Relay). | Replace with Meta **Custom Matchmaking** block (room code + optional password, supports NGO) or a plain NGO connection for LAN testing. Set max players to 10. | High | Editor + Static |
| C2 | `Assets/Scripts/Session/MeetingSessionManager.cs` (+ `MeetingTabletUI.cs`) | Local fake participant list; no access control. | Make it network-aware: enable NGO `ConnectionApproval` and check the invite code; participant list from connected clients; host-only "Remove" calls `NetworkManager.DisconnectClient`; "Lock room" rejects new connections. Remove fake participants. | High | Static + Editor |
| C3 | New `SeatAssignment` script, `[SpawnPoints]` | Spawn anchors exist but nothing assigns people to seats. | Host assigns a free seat per client; each client moves its own camera rig to that seat (avatar follows the rig). | Med | Static + Editor |
| C4 | `PassableObject.cs`, prop prefabs | Grabs are local; `Awake` forces non-kinematic physics, which conflicts with networked ownership. Handover is two hands of one person. | Use Meta's **Networked Grabbable Object** block / NGO `NetworkObject` + ownership transfer on grab so person-to-person handover syncs. | High | Static + Editor |
| C5 | `WhiteboardCanvas.cs`, `WhiteboardPen.cs`, `WhiteboardClearButton.cs` | Strokes are drawn into a local texture only. | Send stroke segments + clear via RPC; keep a stroke history so late joiners see the board. | High | Static |
| C6 | `BoardroomDoor.cs` | Door state local. | Sync `isOpen` with a NetworkVariable. | Med | Static |
| C7 | `WhiteboardClearButton.cs`, `BoardroomDoorHandle.cs`, `MeetingTabletButton.cs` | `OnTriggerEnter` reacts to **any** collider (a dropped marker clears the board, an object hitting the handle opens the door). | Only react to hand/finger colliders (or rely on ISDK Poke events only). | Low | Static |
| C8 | `Room_BuiltInAvatars` (scene) | 3 static primitive "avatars" (Ari, Jules, Sam). Could be confused with real Meta avatars in a demo. | Decision: keep as decoration, hide, or remove. | Low | Decision |

### D. Documentation

| # | File | Problem | Proposed change | Risk |
|---|---|---|---|---|
| D1 | `PROJECT_STATUS.md` (new) | No central status. | Create per master prompt §5: requirements, versions, done/unfinished, decisions, risks, voice decision, dated changes. | Low |
| D2 | `WORK_PACKAGES_LOG.md` | "Verified (Sim)" on features that are single-user only; ADR-006 claims Platform invites/voice; Week 2 mentions ProBuilder. | Add clarifying notes (single-user, not networked); do **not** delete history. | Low |
| D3 | `Docs/DATA_FLOW_DIAGRAM.md` | Not yet checked line-by-line against code. | Review and annotate as "planned" where not implemented. | Low |

---

## 4. Decisions needed from you / the professor

### Decided (2026-12-09)

| # | Decision | Reason / source |
|---|---|---|
| D-1 | **Networking framework: Unity Netcode for GameObjects (NGO)**, with Meta Building Blocks (Network Manager, Networked Avatar). Photon Fusion kept as a later option (e.g. if Meta's Fusion-only Player Voice Chat block is wanted). | Professor allowed NGO or Fusion. NGO chosen: Meta's NGO Custom Matchmaking supports passwords (Fusion version: `SupportsRoomPassword => false`); NGO host can approve/remove clients and end the meeting (Meta's Fusion blocks use Shared mode); NGO 2.2.0 already installed; single provider. |
| D-2 | **No Data Use Checkup (DUC), Meta App ID left empty.** Avatars = Meta **sample (preset) avatars**; two fixed test avatars. No Friends Matchmaking, no Player Name Tag, no personal avatars. | Professor: closed system, no responsibility for Meta user data. Meta: "Apps that don't use these Platform SDK features do not need a DUC." Verified in `com.meta.xr.sdk.core` 205.0.0: `AvatarSpawnerNGO` → `PlatformInit` failure paths return `IsEntitled=false` → `OculusId=0` → sample avatar from zip. Expect harmless "Failed to initialize OvrPlatform" log. |
| D-3 | **Stage 1 (now): same-Wi-Fi direct connection (IP + port), no Unity Cloud link.** Own simple Join UI (host shows its local IP; guests enter it; optional password via NGO `ConnectionApproval`). | Simplest closed setup, no accounts. Lets us build/test avatars, host removal, end-meeting message, whiteboard, props. |
| D-4 | **Stage 2 (later): remote meetings** — professor to choose **Unity Relay (+ Meta Custom Matchmaking, needs free Unity Cloud link)** or a **university-hosted NGO server**. Only the connection layer changes; Stage 1 work is reused. | Remote play across different networks needs a reachable middle server (NAT). |
| D-5 | **Host = meeting creator.** If the host leaves (normally or by crash/disconnect) the meeting ends; others see "The host ended the meeting" / "Connection to the host was lost — the meeting has ended". Host migration deferred. | User decision (Q3). |

**Effect on section 3:** C1 becomes "replace Auto Matchmaking with own direct-connection Join UI (Stage 1); Custom Matchmaking/Relay or server in Stage 2". Platform Init block and Auto Matchmaking block to be removed from the scene (Editor step, with A7).

**Known risks to test first:** Networked Avatar input uses `OVRInput`/`OVRPlugin`; Meta's doc says its input manager did not support the Unity OpenXR plugin before Core v76 / Avatars v35.2 (we have 205 / 40.0.1, project uses the OpenXR loader) → verify head/hand tracking of avatars on device. Avatar zips still missing (A8). Avatars SDK 40.0.1 is the final release (no further fixes).

### Progress log

| Date | Item | Status |
|---|---|---|
| 2026-12-09 | A1–A6 | Done (`5d8a7a0`). Confirmed on the university PC: project opens in 6000.3.24f1, no Missing Script. |
| 2026-12-09 | A7 | Done. Broken `[BuildingBlock] NetworkManager` prefab instance removed + Auto Matchmaking disabled in Unity (`b4c9444`); duplicate `[BuildingBlock] Networked Avatar` prefab instance (caused two `LocalAvatar`s / two pairs of hands) removed by scripted YAML edit, verified: deletions only, 0 unresolved local references. 3 extra `Main Camera` objects still present (left for a later Editor check). |
| 2026-12-09 | A8 | Done on test PC: importing Avatars "Sample Scenes" restored `StreamingAssets/BehaviorAssets` zips. Sample needs a one-line patch for Platform SDK 207 → new `Assets/Editor/AvatarSamplePatcher.cs` (menu, not auto-run) + `FIX-AVATAR-SAMPLE-ERRORS.md` update. Menu item not yet tested in Unity. |
| 2026-12-09 | C8 | Decided **remove**; `Room_BuiltInAvatars` removed by scripted YAML edit (no script references). |
| 2026-12-09 | Test (Quest 3 via Link) | Room visible, thumbstick locomotion, grabbing, whiteboard drawing work. Start Host → sample avatar spawned (hands visible; legs hidden in first person is normal). |
| 2026-12-16 | Stage 1 join (Option A) | Written on branch `stage1-join`, **not tested yet**. Same-Wi-Fi only, no cloud: host broadcasts a UDP beacon, guest finds it and asks to join, host taps Accept/Decline on the tablet (NGO connection approval, `Pending`). Remove guest, lock room, end meeting, leave meeting, host-left/connection-lost messages, participant list sent to guests, seat placement (host at `Spawn_Head`, guests at side seats). Also: tablet buttons ignore loose props (part of C7); Android manifest gets INTERNET / network-state / Wi-Fi-multicast permissions, `ForceInternetPermission: 1` (part of B2). How to test: `STAGE1-TEST-CHECKLIST.md`. |
| 2026-12-16 | Decision | Stage 1 = same Wi-Fi, auto-find + host approval (user chose Option A). Stage 2 (Unity Relay or university server) still waits for the professor. |

### New items (from the 2026-12-09 test)

| # | Item | Notes |
|---|---|---|
| E1 | **Meeting tablet within reach** | User requirement: the tablet must be reachable from the user's position (e.g. per seat on the table, wrist/summon). Design to be decided. |
| E2 | **Possible double hands** | After removing the duplicate avatar, check whether avatar hands and the rig's hand/controller visuals overlap; if so, hide the rig visuals while the avatar is active. |
| E3 | **Teleport targets** | Fixed teleport points at seats and in front of the whiteboard (users should not walk physically; boundary limits). |
| E4 | **Package-version note** | Interaction SDK 207.0.1 with interaction.ovr 205.0.0 — grabbing works, so no change now; revisit only if interaction bugs appear. |

### Still open

1. **Remote connection:** Is Unity Gaming Services (Relay / Multiplayer Services) acceptable? It is a Unity service, not third-party like Photon, but it requires a Unity Cloud project link. Alternative for early testing: LAN IP connection (no cloud).
2. **Invite-only meaning:** room code + password (Custom Matchmaking), or Quest friends invites (Friends Matchmaking, needs Meta App ID + Platform setup)?
3. **Host:** whoever creates the room, or a fixed person?
4. **Voice:** still undecided. Note: avatar lip-sync already captures the microphone.
5. **Android package ID** for B1 (e.g. `com.abeerabiju.vrmeetingspace`).
6. **Meta App ID:** does one exist on the Meta Developer Dashboard?
7. **ProBuilder** (B6) and **built-in primitive avatars** (C8).

---

## 5. Dependencies and order

1. **A1–A6** (static, safe) → commit.
2. Unity PC: open project, let packages resolve (B4), check Console → **A7, A8** in Editor → commit.
3. **B1–B3** → first Quest APK build (single-user) → commit.
4. Decisions 1–3 → **C1, C2** (connection + access) → two-person test.
5. **C3–C7** (seats, grabbing, whiteboard, door) one subsystem at a time, each tested before the next.
6. **D1–D3** updated after each step.

---

## 6. Verification required per step

| Step | Static check (here) | Unity / Quest check (other PC) |
|---|---|---|
| A1–A2 | Every scene/prefab script GUID resolves to a `.meta`; no duplicate GUIDs | No "Missing Script" in Console; whiteboard, markers, tablet show their components |
| A3–A6 | No `[InitializeOnLoad]` that writes to scenes/assets | Opening project twice leaves `git status` clean |
| A7 | — | Exactly 1 NetworkManager, 1 Networked Avatar; Building Blocks window shows no broken blocks |
| A8 | — | `StreamingAssets` contains avatar zips after build; avatar loads in Play Mode |
| B1–B3 | YAML/JSON valid; diff reviewed | Packages resolve; APK builds and launches on Quest 3 |
| C-items | C# reviewed against documented NGO / ISDK APIs | Two-headset test per feature (see Phase 3 checklist) |

---

## 7. Backups

- Untouched original snapshot: `MRQ-2026-09-22_13-20-22-main/` (next to the working copy).
- Every approved group of changes = one git commit, pushed to GitHub after your OK.

## Sources

- Meta — Multiplayer Building Blocks: https://developers.meta.com/horizon/documentation/unity/bb-multiplayer-blocks
- Meta — Avatars project configuration: https://developers.meta.com/horizon/documentation/unity/meta-avatars-config-project/
- Unity — NGO 1.x deprecation in 6000.3: https://discussions.unity.com/t/netcode-for-gameobjects-1-x-deprecation-in-6000-3-editor/1674997
- Unity — URP 17.3 changelog: https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/changelog/CHANGELOG.html
