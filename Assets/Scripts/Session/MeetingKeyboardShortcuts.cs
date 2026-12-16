#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

/// <summary>
/// TEST HELPER (PC only: Unity Editor and Windows builds; not included in the Quest/Android app).
/// Lets you run a meeting with one headset: host = Editor in the headset (Link), guest = a Windows build of the same
/// project controlled with the keyboard. Created automatically; no scene setup needed.
///
/// Keys: 1 Start meeting | 2 Join meeting (search Wi-Fi) | 0 Join meeting on THIS PC | 3 Accept | 4 Decline
///       5 Remove last guest | 6 Lock/unlock | 7 End meeting | 8 Leave meeting | 9 Cancel search/join
///       Desktop window: arrow keys / WASD move, Q/E turn.
///
/// A Windows build starts WITHOUT VR by default (so it does not take the headset away from the Editor).
/// Start it with the command-line option -vr to use VR in the Windows build.
/// </summary>
public class MeetingKeyboardShortcuts : MonoBehaviour
{
    private bool _showHelp = true;
    private bool _desktopMode;
    private Camera _desktopCamera;
    private Vector3 _desktopOffset;
    private float _desktopYaw;
    private const float EyeHeight = 1.25f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateHelper()
    {
        if (FindAnyObjectByType<MeetingKeyboardShortcuts>() != null) return;
        var go = new GameObject("[MeetingKeyboardShortcuts]");
        DontDestroyOnLoad(go);
        go.AddComponent<MeetingKeyboardShortcuts>();
    }

    private IEnumerator Start()
    {
#if !UNITY_EDITOR
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-vr") < 0)
        {
            // Wait one frame so XR start-up has finished, then turn VR off for this desktop window.
            yield return null;
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            if (settings != null && settings.Manager != null && settings.Manager.isInitializationComplete)
            {
                settings.Manager.StopSubsystems();
                settings.Manager.DeinitializeLoader();
                Debug.Log("[MeetingKeyboardShortcuts] Desktop test window: VR turned off (start with -vr to keep it).");
            }
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            EnableDesktopCamera();
        }
#endif
        yield break;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        MeetingSessionManager mgr = MeetingSessionManager.Instance;
        if (kb == null || mgr == null) return;

        if (kb.digit1Key.wasPressedThisFrame) mgr.StartMeeting();
        else if (kb.digit2Key.wasPressedThisFrame) mgr.JoinMeeting();
        else if (kb.digit3Key.wasPressedThisFrame) mgr.AcceptCurrentRequest();
        else if (kb.digit4Key.wasPressedThisFrame) mgr.DeclineCurrentRequest();
        else if (kb.digit5Key.wasPressedThisFrame) mgr.RemoveLastGuest();
        else if (kb.digit6Key.wasPressedThisFrame) mgr.ToggleRoomLock();
        else if (kb.digit7Key.wasPressedThisFrame) mgr.EndMeeting();
        else if (kb.digit8Key.wasPressedThisFrame) mgr.LeaveMeeting();
        else if (kb.digit9Key.wasPressedThisFrame) mgr.CancelJoin();
        else if (kb.digit0Key.wasPressedThisFrame) mgr.JoinOnThisPC();
        else if (kb.f1Key.wasPressedThisFrame) _showHelp = !_showHelp;
    }

    // ---------- Desktop test window (no headset): own camera at eye height, simple keyboard movement ----------

    private void EnableDesktopCamera()
    {
        _desktopMode = true;
        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.enabled = false; // the headset cameras sit at floor height without tracking
        }
        var go = new GameObject("[DesktopTestCamera]");
        DontDestroyOnLoad(go);
        _desktopCamera = go.AddComponent<Camera>();
        _desktopCamera.nearClipPlane = 0.05f;
        _desktopCamera.fieldOfView = 70f;
    }

    private void LateUpdate()
    {
        if (!_desktopMode || _desktopCamera == null) return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            float dt = Time.unscaledDeltaTime;
            if (kb.qKey.isPressed) _desktopYaw -= 60f * dt;
            if (kb.eKey.isPressed) _desktopYaw += 60f * dt;
            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.z -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            _desktopOffset += Quaternion.Euler(0f, _desktopYaw, 0f) * move * (1.5f * dt);
        }

        // Follow the player's rig (it is moved to the seat when joining), plus the keyboard offset.
        var rig = FindAnyObjectByType<OVRCameraRig>();
        Vector3 basePos = rig != null ? rig.transform.position : Vector3.zero;
        Quaternion baseRot = rig != null ? Quaternion.Euler(0f, rig.transform.eulerAngles.y, 0f) : Quaternion.identity;
        _desktopCamera.transform.SetPositionAndRotation(
            basePos + baseRot * _desktopOffset + Vector3.up * EyeHeight,
            baseRot * Quaternion.Euler(10f, _desktopYaw, 0f));
    }

    private void OnGUI()
    {
        if (!_showHelp) return;
        MeetingSessionManager mgr = MeetingSessionManager.Instance;
        string state = mgr != null ? $"{mgr.State}: {mgr.StatusMessage}" : "No MeetingSessionManager in the scene";
        string people = "";
        if (mgr != null)
        {
            foreach (var p in mgr.participants) people += $"\n  - {p.displayName}{(p.isHost ? " (host)" : "")}";
            if (mgr.CurrentRequest != null) people += $"\n  >> {mgr.CurrentRequest.displayName} wants to join (3 = accept, 4 = decline)";
        }

        GUI.Box(new Rect(10, 10, 520, 190), GUIContent.none);
        GUI.Label(new Rect(20, 15, 500, 180),
            "MEETING TEST KEYS (F1 hide)\n" +
            "1 Start  2 Join (Wi-Fi)  0 Join (this PC)  3 Accept  4 Decline\n" +
            "5 Remove guest  6 Lock/Unlock  7 End meeting  8 Leave  9 Cancel\n\n" +
            state + people);
    }
}
#endif
