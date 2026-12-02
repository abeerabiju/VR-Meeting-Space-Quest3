# MR-Meeting-Quest3

Setup and build guide for the VR meeting app: Unity 6.3 LTS, Meta Quest 3, built only with Meta Building Blocks.

Editor

Unity 6000.3.24f1 (6.3 LTS)

Template

3D (URP)

Target

Android, Meta Quest 3

SDK

Meta XR All-in-One SDK

Approach

Building Blocks only

OS

Windows

## 01The rules we build under

- **Full VR**, no passthrough or room scanning.
- **Meta Avatars** for avatars, **Meta SDK wherever possible**, and now **Building Blocks only** for features.
- **Invite-only sessions**, and the host must be able to remove someone. Participants join remotely.
- Furniture and room from **native Unity** objects (cubes, ProBuilder), no Asset Store packs.
- Grow in stages: 1 person, then 2, then expand. Keep backups, since Meta SDKs change often.

**Everyone uses the same editor**

Unity `6000.3.24f1` only. Don't upgrade, and don't open the project in another version. If Hub offers an upgrade, decline. The earlier project zip was made in 6000.0.84f1 and is a different line, so treat it as reference, not the base.

## 02Install

1. Unity Hub, then Installs: `6000.3.24f1` with **Android Build Support**, **Android SDK & NDK Tools** and **OpenJDK**. On the university PC it is already installed with Android.
2. Hub, then New Project, version `6000.3.24f1`, template **3D (URP)**, name `MR-Meeting-Quest3`, in a short path like `C:\Dev\` (no spaces; avoid Downloads).
3. `File → Build Profiles`, select **Android**, **Switch Platform**.
4. Import **Meta XR All-in-One SDK** (Package Manager or Asset Store). Then `Meta → Tools → Project Setup Tool → Fix All`.
5. `Edit → Project Settings → XR Plug-in Management`, **Android tab** (robot icon, not the monitor), tick **Oculus**.
6. Write down the exact versions in Package Manager (In Project) for every Meta package, in a text file in the project folder.

**Not yet confirmed**

I could not confirm which Meta XR SDK version is officially supported on Unity 6.3. Check the release notes on developers.meta.com for your SDK version. If you hit unexplained errors on 6.3, that pairing is the first suspect.

## 03Build order with Building Blocks

Open `Meta → Tools → Building Blocks`. Each block shows its dependencies and exactly what it will add before you click **Add Block**. Add them in this order and test after each one.

| Step | Block (category) | Purpose |
| --- | --- | --- |
| 1 | Camera Rig (Core) | Tracked headset camera. Delete the default Main Camera. |
| 2 | Floor, cubes, ProBuilder | The room, from native Unity objects. |
| 3 | Networked Avatar (Avatars, Multiplayer) | Shows each user's Meta avatar and syncs movement. |
| 4 | Custom Matchmaking (Multiplayer) | Room that only accepts people with the token. Fits invite-only. |
| 5 | Friends Matchmaking (Multiplayer) | Invite Meta friends into the room (needs the Platform SDK and an App ID). |
| 6 | Player Name Tag (Multiplayer) | Names above avatars. |
| 7 | Interaction blocks (Interaction) | Grab and pass an object such as a die. |

Auto Matchmaking drops everyone into the same room, which is the opposite of controlled access, so we skip it.

### Networking backend: choose Netcode

The multiplayer blocks support two backends, **Unity Netcode for GameObjects** and **Photon Fusion**. Pick **Netcode**: it is Unity's own, and Photon is third-party. When a block asks which to use, choose Netcode and let it install the packages it lists.

**Correction to my earlier advice**

I told you not to link Unity Cloud. Under a Building-Blocks-only approach that was too absolute. Meta's docs say Auto Matchmaking on Netcode uses Unity Multiplayer Services (Relay) and needs the project linked to a Unity Cloud project, and Unity shows a link dialog when the package is installed. If a block you add asks for it, do it: `Edit → Project Settings → Services`, create or link a project ID. Only do it when a block asks, and check each block's dependency panel first.

## 04Where Building Blocks stop

These come from Meta's own docs. Raise them with the professor before you build around them.

- **Networked voice chat.** The only voice chat block, Player Voice Chat, works with **Photon Voice 2** and only with the Photon Fusion backend. Meta's other Voice blocks are speech-to-text and text-to-speech, not talk-to-each-other. So voice between participants isn't possible with Building Blocks alone without Photon, which conflicts with the "no third-party" request.
- **Removing a participant.** I found no block for kicking someone. As far as I can tell it needs a little code on top of Netcode, which conflicts with "blocks only".
- **Syncing the passed object.** Grabbing is a block, but keeping the die in sync across users may need a small amount of networking setup.

**Ask the professor**

"Voice chat and removing a participant aren't covered by the Building Blocks without Photon or a little code. Which do you prefer: allow Photon Voice, allow small custom scripts, or leave those out?"

## 05What needs the headset and the Meta ID

| Work | Headset and Meta ID needed? |
| --- | --- |
| Room, furniture, scene layout, ProBuilder | No, Play Mode in the Editor |
| Camera Rig, interaction blocks | Test in Meta XR Simulator, final check on device |
| Avatars, Friends Matchmaking, App ID | Yes: App ID and a signed-in Meta account |
| Real tracking, comfort, performance | Yes: headset only |

Without a headset, the Meta XR Simulator (under the **Meta** menu, location varies by version) fakes headset and controllers with keyboard and mouse. Check Meta's docs for the current key bindings.

## 06Who does what

| Area | Owner |
| --- | --- |
| Meta account, App ID, Developer Dashboard, avatars, matchmaking, on-device tests | Anitta |
| Room and furniture, interaction setup, data flow diagram | Teammate |
| Documentation (record who wrote what) | Shared |

## 07Backups

1. Save the scene, close Unity.
2. Delete `Library`, `Temp` and `obj` from a copy, zip the rest, name it with the date and what changed.
3. Store it off the university PC (OneDrive or USB), since local folders there can disappear.
4. Zip before updating any Meta package, and after every working milestone.

With no Git, only one of us edits the shared project at a time, and the other works on diagrams or documentation.

## 08Known issues

- The "Active Input Handling is set to Both" dialog on build: click Yes. Properly fix it later in `Project Settings → Player`.
- Sample scripts under `Assets/Samples` can break when packages update. If the console shows errors there, import a fresh sample from Package Manager instead of editing them.
- On a build that seems to do nothing, open the headset's Apps list and filter to **Unknown Sources**.

## 09Learning

- Meta's docs: Building Blocks overview and Multiplayer Building Blocks setup guide (developers.meta.com).
- Unity Learn XR pathway (learn.unity.com).
- Meta's official Unity sample projects on GitHub, opened as separate projects.

Menu paths and block names change between SDK versions. When something here doesn't match the Editor, trust the Editor.