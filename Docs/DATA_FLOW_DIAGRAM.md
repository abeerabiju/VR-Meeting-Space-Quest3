# MR-Meeting-Quest3: System Architecture & Data Flow Specification

**Project Title**: MR-Meeting-Quest3 (MRQ)  
**Target Platform**: Meta Quest 3 (Full VR Standalone, Android ARM64)  
**Engine**: Unity 6 (URP)  
**Supervisors**: Prof. Dr. Rehfeldt, Peter Fauler  
**Deliverable**: Data Flow Diagram & Technical Architecture (Author: Client Engineering)

---

## 1. High-Level System Architecture

The following diagram illustrates the complete software and hardware topology of the MRQ meeting system, showing the boundary between device-level tracking, local interaction frameworks, and remote networked collaboration.

```mermaid
flowchart TD
    subgraph Hardware ["Meta Quest 3 / XR Simulator"]
        HMD["Headset (6DOF Tracking)"]
        Hands["Optical Hand Tracking"]
        Controllers["Touch Plus Controllers"]
        Mic["Microphone Array"]
    end

    subgraph MetaLayer ["Meta XR SDK Layer"]
        OVRRig["OVRCameraRig / BuildingBlock Camera Rig"]
        ISDK["Meta XR Interaction SDK (ISDK)"]
        HandInteractors["HandGrabInteractor / GrabInteractor"]
        PokeInteractors["PokeInteractor / RayInteractor"]
        VoiceSDK["Meta Voice SDK (Speech Processing)"]
        PlatformSDK["Meta Platform SDK (Identity & Entitlements)"]
    end

    subgraph ApplicationLayer ["MRQ Application Runtime (Unity 6 URP)"]
        subgraph InteractionModule ["Interaction & Object Passing"]
            Grabbable["Grabbable / GrabFreeTransformer"]
            Passable["PassableObject (Handover & Recovery)"]
        end

        subgraph PresentationModule ["Whiteboard Engine"]
            Pen["WhiteboardPen (Raycast UV Tracker)"]
            Canvas["WhiteboardCanvas (GL Rendering)"]
            RTexture["RenderTexture (2048x1024 ARGB32)"]
            ClearBtn["WhiteboardClearButton (3D Pokeable)"]
        end

        subgraph EnvironmentModule ["Environment & Spatials"]
            Room["Native Modular Boardroom (8m x 12m)"]
            Door["BoardroomDoor & Handles (Spatial Audio)"]
            Seats["10 Spawn Anchors (Head, Presenter, 8 Chairs)"]
        end

        subgraph SessionModule ["Session & Host Moderation"]
            SessionManager["Session & Moderation Manager"]
            MeetingTablet["Meeting Management Tablet (UI)"]
        end
    end

    subgraph NetworkLayer ["Networking & Synchronization Layer"]
        NGO["Unity Netcode for GameObjects (NGO)"]
        StateSync["Transform & Object Ownership Sync"]
        WhiteboardSync["Whiteboard Stroke Data Sync"]
        AudioStream["Meta Voice P2P Spatial Audio"]
    end

    %% Bindings
    Hands --> HandInteractors
    Controllers --> HandInteractors
    Controllers --> PokeInteractors
    HMD --> OVRRig
    Mic --> VoiceSDK

    OVRRig --> EnvironmentModule
    HandInteractors --> Grabbable
    PokeInteractors --> ClearBtn
    PokeInteractors --> MeetingTablet

    Grabbable --> Passable
    Pen --> Canvas
    Canvas --> RTexture
    ClearBtn --> Canvas

    Passable -.-> StateSync
    Canvas -.-> WhiteboardSync
    VoiceSDK -.-> AudioStream
    SessionManager -.-> PlatformSDK
    SessionManager -.-> NGO
```

---

## 2. Object Grab & Two-Handed Handover Data Flow

The primary interactive requirement of the brief is that **several participants can hand virtual objects back and forth** seamlessly. The data flow below illustrates the exact state transition during a two-person or hand-to-hand object pass:

```mermaid
sequenceDiagram
    autonumber
    actor UserA as Participant A (Giver)
    participant InteractorA as HandGrabInteractor A
    participant Prop as Grabbable / PassableObject
    participant InteractorB as HandGrabInteractor B
    actor UserB as Participant B (Receiver)
    participant NetSync as Netcode State Sync

    Note over UserA, Prop: Phase 1: Initial Pickup
    UserA->>InteractorA: Pinch / Palm Grab gesture
    InteractorA->>Prop: PointerEventType.Hover
    Prop-->>Prop: SetColor(hoverTint: Cyan)
    InteractorA->>Prop: PointerEventType.Select
    Prop-->>Prop: SetColor(grabTint: Green)
    Prop->>NetSync: RequestOwnership(UserA)
    NetSync-->>Prop: OwnershipGranted(UserA)
    Prop-->>Prop: Attach to InteractorA Transform

    Note over UserA, UserB: Phase 2: Simultaneous Contact & Handover
    UserA->>UserB: Extends object across boardroom table
    UserB->>InteractorB: Pinch / Palm Grab on object grab volume
    InteractorB->>Prop: PointerEventType.Select (Second Selection)
    
    rect rgb(240, 248, 255)
        Note over Prop: TransferOnSecondSelection = true
        Prop-->>Prop: InteractorA.ForceRelease()
        Prop-->>Prop: Switch Active Transformer to InteractorB
        Prop->>NetSync: TransferOwnership(UserB)
        NetSync-->>Prop: OwnershipConfirmed(UserB)
    end

    Note over UserA, UserB: Phase 3: Completion of Pass
    UserA->>InteractorA: Opens fingers (Unselect)
    InteractorA->>Prop: PointerEventType.Unselect (Ignored: already transferred)
    Prop-->>Prop: Maintained in InteractorB grip
    Prop-->>Prop: SetColor(grabTint: Green)
```

---

## 3. Whiteboard Continuous Drawing Data Flow

The whiteboard drawing engine operates via mathematical raycast contact projection and continuous aspect-corrected GL rendering to provide sub-millimeter precision on Quest 3:

```mermaid
flowchart LR
    subgraph PenTracking ["Marker Contact Detection"]
        Tip["WhiteboardPen.penTip (Forward +Z)"] --> Ray["Physics.Raycast(rayDistance: 2.5cm)"]
        Ray --> Hit{"Hits WhiteboardCanvas?"}
    end

    subgraph CoordinateMapping ["UV Coordinate Resolution"]
        Hit -- Yes --> UV["Extract hit.textureCoord (U, V)"]
        UV --> DeltaCheck{"Distance(lastUV, currUV) > threshold"}
    end

    subgraph RenderEngine ["RenderTexture Engine"]
        DeltaCheck -- First Point --> DrawCircle["GL.DrawCircle(currUV, radius, inkColor)"]
        DeltaCheck -- Moving --> DrawLine["GL.DrawLine(lastUV, currUV, steps, inkColor)"]
        DrawCircle --> RenderTarget["RenderTexture (2048x1024)"]
        DrawLine --> RenderTarget
    end

    subgraph ShaderOutput ["URP Display"]
        RenderTarget --> BaseMap["Material._BaseMap / mainTexture"]
        BaseMap --> Surface["Whiteboard Surface (In Room)"]
    end

    subgraph NetworkPacket ["Multiplayer Sync Payload"]
        DrawLine -.-> StrokeData["StrokePacket: (startUV, endUV, colorIndex, width)"]
        StrokeData -.-> RemoteClients["RPC Broadcast to Remote Participants"]
    end
```

---

## 4. Invite-Only Session & Host Moderation Flow

Per the professor's strict constraint: **"Invite-only sessions. Not an open room anyone can join — the host invites specific people and must be able to remove someone mid-session."**

```mermaid
flowchart TD
    subgraph HostInit ["Host Room Lifecycle"]
        HostStart["Host Launches MRQ Meeting"] --> CreateLobby["Create Private Invite-Only Session"]
        CreateLobby --> GenCode["Generate Cryptographic Meeting Passcode / Invite Token"]
        GenCode --> HostSpawn["Host Spawns at Spawn_Head (Table Head)"]
    end

    subgraph ParticipantJoin ["Remote Participant Join"]
        RemoteUser["Remote Participant"] --> EnterToken["Enter Invite Passcode / Accept Meta Invite"]
        EnterToken --> TokenValidate{"Valid Token & Room Not Locked?"}
        TokenValidate -- Invalid --> Reject["Access Denied Screen"]
        TokenValidate -- Valid --> AssignSeat["Assign Available Table Seat (Spawn_Seat_1 to 8)"]
        AssignSeat --> SpawnAvatar["Spawn Remote Meta Avatar Rig"]
    end

    subgraph HostModeration ["Host Moderation Controls"]
        Tablet["Meeting Management Tablet"] --> ListAttendees["Poll Connected Attendees"]
        ListAttendees --> AttendeeRow["Display Attendee (Name, Ping, Voice Status)"]
        AttendeeRow --> KickBtn["Host Presses 'Remove / Kick' Button"]
        KickBtn --> RevokeToken["Revoke Network Token & Disconnect Client"]
        RevokeToken --> ReturnToLobby["Remote Client Forcefully Returned to Main Menu"]
    end
```

---

## 5. Network Payload Data Specifications

To ensure the application strictly adheres to the low-bandwidth requirements of standalone mobile VR on Quest 3, data payloads are minimized:

| Packet Name | Direction | Payload Structure | Frequency | Bandwidth Impact |
| :--- | :--- | :--- | :--- | :--- |
| **`ObjectTransformSync`** | Owner $\to$ Server $\to$ Clients | `uint netId, Vector3 pos (compressed), Quaternion rot (compressed)` | $30\text{ Hz}$ (when moving) | $< 1.2\text{ KB/s}$ |
| **`ObjectOwnershipSync`** | Requester $\to$ Host $\to$ All | `uint netId, ulong newOwnerClientId, float timestamp` | On handover event | Negligible ($< 48\text{ bytes}$) |
| **`WhiteboardStroke`** | Presenter $\to$ All | `Vector2 startUV (half-float), Vector2 endUV (half-float), byte colorIdx, byte radius` | $20\text{ Hz}$ while drawing | $< 250\text{ bytes/s}$ |
| **`WhiteboardClear`** | Participant $\to$ All | `byte canvasId, float timestamp` | On clear event | Single packet ($8\text{ bytes}$) |
| **`SessionModeration`** | Host $\to$ Server $\to$ Target | `ulong targetClientId, byte reasonCode` | On kick/remove | Single packet ($16\text{ bytes}$) |

---

## 6. Architectural Decision Summary

1. **Unity Native Primitives**: Completely eliminates third-party Asset Store dependency risk, guaranteeing long-term build stability across Unity 6 updates and providing the lowest draw-call footprint for the mobile Quest 3 processor.
2. **Meta Interaction SDK (ISDK)**: Utilizes official Building Block components (`Grabbable`, `GrabFreeTransformer`, `HandGrabInteractable`) with `TransferOnSecondSelection = true` to satisfy the two-person object pass requirement without requiring custom physics hackery.
3. **Full VR Architectural Immersion**: Maintains a focused, private boardroom environment without distractions or passthrough dependencies, adhering strictly to the university supervisor's brief.
