# Open this project on another computer

This is the existing MRQ project retargeted from Unity 6000.0.84f1 to Unity 6000.3.24f1. It has not yet been imported, compiled, or tested in the new editor. No APK is included.

1. Install Unity Hub and Unity 6000.3.24f1 with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Extract this archive to a short local path such as C:\Dev\MRQ.
3. In Unity Hub, add the extracted project folder containing Assets, Packages, and ProjectSettings. Open it with 6000.3.24f1.
4. Allow Unity to restore the packages declared in Packages/manifest.json and finish importing. Internet access and any required Meta package access are needed.
5. Open Assets/Scenes/SampleScene.unity. Switch the build platform to Android and review the Meta XR Project Setup Tool findings.
6. Configure your own Meta application IDs and any service credentials required for multiplayer and avatars.
7. Build through Tools > Meeting Room > Build Quest APK, or run Build-Quest.ps1 from PowerShell. Pass -UnityPath if the editor is installed outside its default location. Output: Builds/Android/MRQ-Quest.apk.

The supplied Docs/Quest3-Setup-Guide.md is a reference guide. It describes a separate fresh-project workflow and says the original 6000.0 project is a reference. This archive preserves the existing project; it does not claim that all guide features have been implemented or verified. You do not need to create a new blank project to open this archive.

Assets, package declarations and lockfile, project settings, scripts, scenes, and existing documentation are included. Unity regenerates Library and other machine-specific caches on the destination computer.

---

## Update 2026-12-09 — first test in Unity 6000.3.24f1 (university PC, Quest 3 via Link)

*Steps above are kept as written; these notes add what the first real test showed.*

- **Tested:** project opens in 6000.3.24f1; `SampleScene` runs in the Quest 3 over Quest Link; room visible, thumbstick locomotion, grabbing markers/eraser and whiteboard drawing work.
- **Extra steps needed on a fresh copy:**
  1. Import the Meta Avatars "Sample Scenes" sample and run *Tools → Meeting Room → Setup → Patch Avatars Sample* (details: `FIX-AVATAR-SAMPLE-ERRORS.md`).
  2. Open `Assets/Scenes/SampleScene.unity` yourself — Unity may first show an empty "Untitled" scene.
  3. In the Console, keep **Error Pause off**: the expected startup errors would otherwise pause Play mode (the headset then shows a loading spinner).
- **Step 6 changed:** no Meta App ID and no Data Use Checkup are used (professor's decision). Expected, harmless Console errors: *"Update your app id by selecting 'Meta' > 'Platform' > 'Edit Settings'"*. Multiplayer Stage 1 uses a same-Wi-Fi direct connection; no Unity Cloud link (see `plan.md` §4).
