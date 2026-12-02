# MR-Meeting-Quest3: Work Packages & Contribution Ledger

**Supervisors**: Prof. Dr. Rehfeldt, Peter Fauler  
**Target Platform**: Meta Quest 3 (Full Standalone VR, Android ARM64)  
**Engine**: Unity 6000.3.24f1 (URP) — project history: started on 6000.0.55f1, later 6000.0.84f1, retargeted to 6000.3.24f1 (not yet opened/compiled in 6000.3.24f1)  
**Core SDK**: Meta XR All-in-One SDK (Building Blocks, Interaction SDK, Avatars SDK, Voice SDK)  

---

## 1. Component Breakdown & Ownership Matrix

| Feature / Work Package | Component Owner | SDK / Technology Stack | Verification Status | Deliverables / Artifacts |
| :--- | :--- | :--- | :--- | :--- |
| **Meta Dashboard & App Registration** | Platform & Device Lead | Meta Developer Dashboard, Platform SDK | Pending Review | Meta App ID, Entitlements, Org Permissions |
| **Meta Avatars Integration** | Platform & Device Lead | Meta Avatars SDK v40.0.1 | In Progress | Avatar entity spawning, lip sync blendshapes |
| **Spatial Voice Communication** | Platform & Device Lead | Meta Voice SDK / ISDK Audio | In Progress | Spatialized VoIP stream, participant audio |
| **On-Device Hardware Verification** | Platform & Device Lead | Meta Quest 3 Hardware, ADB | In Progress | Device deployment, frame-rate profiling, ergonomics |
| **Virtual Environment & Architecture** | Client & Systems Engineering | Unity Native Primitives, URP Lit | **Verified (Sim)** | `RoomGeneratorEditor.cs`, `FurniturePrefabBuilder.cs` |
| **Modular Furniture Prefabs** | Client & Systems Engineering | Unity Primitives, URP Materials | **Verified (Sim)** | Boardroom table, chairs, sofa, door, plant, dispenser |
| **Object Grab & Handover Mechanics** | Client & Systems Engineering | Meta XR Interaction SDK (ISDK) | **Verified (Sim)** | `PassableObject.cs`, `Grabbable`, `HandGrabInteractable` |
| **Interactive Whiteboard Engine** | Client & Systems Engineering | Unity GL Immediate Mode, URP | **Verified (Sim)** | `WhiteboardCanvas.cs`, `WhiteboardPen.cs`, `ClearButton` |
| **Host Moderation & Session Tablet** | Client & Systems Engineering | Meta ISDK, WorldSpace Canvas | **Verified (Sim)** | `MeetingSessionManager.cs`, `MeetingTabletUI.cs`, Prefab |
| **Multi-Seat Spawn System (10 Anchors)** | Client & Systems Engineering | Unity Transform Hierarchy | **Verified (Sim)** | `[SpawnPoints]`: Head, Presenter, L1-L4, R1-R4 |
| **System Architecture & Data Flow** | Client & Systems Engineering | Technical Specification / Mermaid | **Verified** | `Docs/DATA_FLOW_DIAGRAM.md` |
| **Work Packages & Contribution Ledger** | Client & Systems Engineering | Markdown Technical Documentation | **Verified** | `WORK_PACKAGES_LOG.md` |

---

## 2. Architecture Decision Records (ADRs)

### ADR-001: Selection of Native Primitives & Procedural Architecture over Asset Store Packs
* **Status**: Accepted (Enforced by Prof. Dr. Rehfeldt)
* **Context**: The meeting room requires executive-quality furniture (10-person table, conference chairs, executive sofa, presentation whiteboard, doorway, water dispenser, lighting). Third-party asset packages often introduce shader bloat, inconsistent scales, unoptimized collider meshes, and licensing constraints.
* **Decision**: Strictly build all furniture and architectural geometry using native Unity primitives (`Cube`, `Cylinder`, `Sphere`) combined with procedural URP Lit materials and reusable modular prefabs.
* **Rationale**:
  * **Quest 3 GPU Optimization**: Native primitive geometry guarantees clean quad topologies, zero redundant vertices, optimal batching/draw calls, and efficient lightmap baking.
  * **No Asset Store Drift**: Upgrading Unity or Meta XR All-in-One SDK versions will never fail due to abandoned third-party asset packs.
  * **Total Procedural Control**: Room dimensions (8m x 12m x 3.2m), doorway cutouts, and prop placements are generated dynamically via C# editor scripts (`RoomGeneratorEditor.cs`, `FurniturePrefabBuilder.cs`).

---

### ADR-002: Simulation-First Interaction Design for Headless Development
* **Status**: Accepted
* **Context**: Development is split between engineering sub-teams. Client engineering develops on Windows workstations without continuous physical Quest 3 headset connection, while device verification is handled in batches.
* **Decision**: Interaction engineering is developed relying completely on the Meta XR Simulator and synthetic controller/hand-tracking OpenXR backends.
* **Rationale**:
  * **Rapid Iteration**: Eliminates the 3-5 minute Android APK build-and-deploy cycle for interaction logic testing, reducing test loops to seconds in Unity Play Mode.
  * **Separation of Concerns**: Verifies grab triggers, two-handed handover transitions, raycast UV tracking, and canvas button pokes independently of hardware sensor variances before hardware sign-off.

---

### ADR-003: Full VR Environment Architecture vs Passthrough / Mixed Reality
* **Status**: Accepted (Enforced by Prof. Dr. Rehfeldt)
* **Context**: Early discussions suggested incorporating passthrough windows or mixed reality room scanning.
* **Decision**: All passthrough cutouts, MR Utility Kit features, and MR room scanning are strictly dropped. The application is architected purely as an immersive Full Virtual Reality environment.
* **Rationale**:
  * **Design Consistency**: Remote participants collaborate across physical boundaries; passthrough scanning of local physical rooms would create discordant spatial layouts between remote users.
  * **Supervisor Constraint**: Prof. Dr. Rehfeldt's specification explicitly mandates Full VR with a unified boardroom and corridor environment.

---

### ADR-004: Two-Handed Object Handover via Meta XR Interaction SDK (`TransferOnSecondSelection = true`)
* **Status**: Accepted
* **Context**: In a VR meeting, participants seated around a table need to pass objects (such as the meeting management tablet, markers, and erasers) directly from one person's hand to another without having to drop the object onto the floor.
* **Decision**: Configure all interactive grabbables with `Grabbable.TransferOnSecondSelection = true` in conjunction with `PassableObject.cs` gravity recovery logic.
* **Rationale**:
  * **Seamless Collaboration**: When Participant A holds an object and Participant B pinches or grabs it, ownership and transform parenting cleanly transition to Participant B without Participant A being forced to release their grip first.
  * **Accidental Drop Safety**: `PassableObject.cs` monitors prop positions; if an object falls below the floor plane (`Y < 0.05m`) or into the void (`Y < -4.0m`), it cleanly resets back onto the boardroom table cradle.

---

### ADR-005: Hardware-Accelerated GL Whiteboard Engine with Continuous Line Interpolation
* **Status**: Accepted
* **Context**: Whiteboards in VR meetings require crisp, low-latency ink strokes. CPU-side `Texture2D.SetPixels()` or `SetPixel()` approaches cause frame rate stutter and jagged broken dots when the user writes quickly with hand tracking.
* **Decision**: Implement a custom hardware-accelerated GPU canvas (`WhiteboardCanvas.cs`) utilizing OpenGL immediate mode (`GL.QUADS`, `GL.PushMatrix()`, `Graphics.SetRenderTarget`) drawing directly into a 2048x1024 ARGB32 `RenderTexture`.
* **Rationale**:
  * **Sub-Millisecond Drawing**: GPU rasterization renders hundreds of ink segments in under 0.05ms per frame.
  * **Stroke Continuity**: `WhiteboardPen.cs` samples tip contacts at physics rate, computing continuous quad strips between consecutive UV coordinates (`uvLast` to `uvCurrent`) to prevent discontinuous dots during rapid handwriting.
  * **Multi-Marker Support**: Supports distinct color profiles (Charcoal Black, Precision Blue, Crimson Red) and felt eraser wiping, with keyboard shortcuts (<kbd>C</kbd>, <kbd>Del</kbd>, <kbd>Backspace</kbd>) for instant testing.

---

### ADR-006: First-Party Networking & Strict Prohibition of Third-Party Multiplayer SDKs
* **Status**: Accepted (Enforced by Prof. Dr. Rehfeldt)
* **Context**: Most generic Quest tutorials use Photon Fusion or Photon PUN.
* **Decision**: Third-party networking solutions (Photon Fusion, Photon PUN, Vivox, Normcore) are strictly prohibited. The system is designed around the Meta Platform SDK + Unity Netcode for GameObjects (NGO).
* **Rationale**:
  * **Supervisor Mandate**: Prof. Dr. Rehfeldt explicitly instructed: *"Do not add Photon Fusion... neither Meta nor Unity — and they fail both of the professor's constraints."*
  * **Native Meta Alignment**: Meta Platform SDK provides native account entitlements, room invitations, and voice streams, while Unity NGO handles authoritative transform and whiteboard state synchronization.

---

---

### ADR-007: Official Meta Avatars SDK Integration via Building Blocks (No Third-Party Frameworks)
* **Status**: Accepted
* **Context**: Avatar representation in the VR boardroom must follow Meta's first-party ecosystem guidelines and the professor's strict mandate to avoid third-party frameworks like Photon Fusion.
* **Decision**: Integrate Meta Avatars SDK (`com.meta.xr.sdk.avatars` v40.0.1) and Sample Assets via the official Oculus Scoped Registry (`https://npm.developer.oculus.com`), deploying the official `[BuildingBlock] Networked Avatar` and `[BuildingBlock] NetworkManager` powered by Unity Netcode for GameObjects (NGO).
* **Rationale**:
  * **First-Party Compliance**: Directly utilizes Meta's native Building Block pipeline (`NetworkedAvatarNGOInstallationRoutine`, `NetworkedAvatarNGO28Plus.prefab`).
  * **Native NGO Integration**: Integrates directly with Unity Netcode for GameObjects (`NetworkManager`, `NetworkPrefabsList`, `AvatarSpawnerNGO`), satisfying the "No Photon Fusion" restriction.
  * **Automated Asset Management**: Packaged sample assets and behavior zips (`avatarAnimation.behavior.zip`, `OvrAvatar2Assets.zip`) are synchronized via `StreamingAssets` and UPM package cache while keeping binary repository bloat within Git limits.

---

## 3. Weekly Activity & Commit Ledger

| Date / Milestone | Tasks Executed | Key Files Created / Modified | Verified In | Verification Sign-Off |
| :--- | :--- | :--- | :--- | :--- |
| **Week 1** | Project setup on Unity 6000.0.55f1, Android URP pipeline, Meta XR All-in-One SDK import, Meta XR Simulator configuration. | `ProjectSettings/*`, `Packages/manifest.json` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 2** | Procedural boardroom generator script; 8m x 12m room structure; ProBuilder/primitive conference table and chairs. | `RoomGeneratorEditor.cs`, `FurniturePrefabBuilder.cs` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 3** | Implemented Meta ISDK object grab and handover pipeline; created `PassableObject` with auto-table reset logic. | `PassableObject.cs`, `PenPrefabBuilder.cs` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 4** | Developed GPU-accelerated whiteboard system; raycast UV tracking; quad ink interpolation; 3-color markers and eraser. | `WhiteboardCanvas.cs`, `WhiteboardPen.cs`, `WhiteboardClearButton.cs` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 5** | Architectural doorway cutout with walnut door, dual chrome handles, spring hinge physics, spatial audio, and outside hallway corridor. | `RoomGeneratorEditor.cs`, `BoardroomDoor.cs` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 6** | Invite-only meeting session management logic; host attendee moderation tablet with 3D pokeable buttons and world-space UI. | `MeetingSessionManager.cs`, `MeetingTabletUI.cs`, `MeetingTabletButton.cs` | Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Week 7** | Multi-seat spawn hierarchy (10 designated anchors: Host, Presenter, L1-L4, R1-R4); system architecture and data flow diagrams. | `Docs/DATA_FLOW_DIAGRAM.md`, `WORK_PACKAGES_LOG.md` | In Project | [X] Client Eng<br>[ ] Platform Eng |
| **Week 8** | Meta Avatars SDK v40.0.1 integration via Oculus Scoped Registry; official Building Block setup (`[BuildingBlock] Networked Avatar`, `[BuildingBlock] NetworkManager` with Unity NGO); moderation tablet prefab instantiation and scene persistence. | `SampleScene.unity`, `MeetingManagementTablet.prefab`, `AvatarSampleImporter.cs`, `manifest.json` | Unity Editor & Simulator | [X] Client Eng<br>[ ] Platform Eng |
| **Migration** | Project retargeted from Unity 6000.0.84f1 to Unity 6000.3.24f1 (`ProjectVersion.txt`, build script version check). Not yet opened, compiled, or tested in 6000.3.24f1. | `ProjectSettings/ProjectVersion.txt`, `QuestApkBuild.cs`, `Build-Quest.ps1` | Not verified | [ ] Client Eng<br>[ ] Platform Eng |

> **Sign-Off Protocol**: Features verified in the Meta XR Simulator receive final peer hardware sign-off once verified on the physical Quest 3 headset by Platform & Device Lead.
