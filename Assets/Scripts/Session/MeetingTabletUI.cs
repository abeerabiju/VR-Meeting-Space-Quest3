using UnityEngine;
using UnityEngine.UI;
using Oculus.Interaction;

public class MeetingTabletUI : MonoBehaviour
{
    [Header("UI Text References")]
    public Text headerText;
    public Text sessionInfoText;
    public Text attendeesListText;
    public Text lockButtonText;

    private void Start()
    {
        if (MeetingSessionManager.Instance != null)
        {
            MeetingSessionManager.Instance.OnSessionUpdated += RefreshDisplay;
        }
        RefreshDisplay();
    }

    private void OnDestroy()
    {
        if (MeetingSessionManager.Instance != null)
        {
            MeetingSessionManager.Instance.OnSessionUpdated -= RefreshDisplay;
        }
    }

    public void RefreshDisplay()
    {
        var mgr = MeetingSessionManager.Instance;
        if (mgr == null) return;

        if (headerText != null)
        {
            headerText.text = $"{mgr.sessionName} (Invite-Only)";
        }

        if (sessionInfoText != null)
        {
            string lockStatus = mgr.isRoomLocked ? "<color=#FF4444>LOCKED</color>" : "<color=#44FF44>ACTIVE</color>";
            sessionInfoText.text = $"Invite Token: <b>{mgr.inviteCode}</b> | Status: {lockStatus}";
        }

        if (lockButtonText != null)
        {
            lockButtonText.text = mgr.isRoomLocked ? "Unlock Room" : "Lock Room";
        }

        if (attendeesListText != null)
        {
            string list = "<b>Connected Attendees:</b>\n";
            for (int i = 0; i < mgr.participants.Count; i++)
            {
                var p = mgr.participants[i];
                string roleTag = p.isHost ? "<color=#FFD700>[HOST]</color>" : "<color=#88CCFF>[GUEST]</color>";
                string muteTag = p.isMuted ? " [MUTED]" : "";
                list += $"{i + 1}. {roleTag} <b>{p.displayName}</b> ({p.seatName}){muteTag}\n";
            }
            attendeesListText.text = list;
        }
    }

    // Interactive button callbacks (callable via UI Button or 3D Pokeable)
    public void OnClickInvite()
    {
        if (MeetingSessionManager.Instance != null)
        {
            MeetingSessionManager.Instance.InviteNewGuest();
        }
    }

    public void OnClickToggleLock()
    {
        if (MeetingSessionManager.Instance != null)
        {
            MeetingSessionManager.Instance.ToggleRoomLock();
        }
    }

    public void OnClickRemoveLastGuest()
    {
        var mgr = MeetingSessionManager.Instance;
        if (mgr == null) return;

        // Find last non-host participant to remove
        for (int i = mgr.participants.Count - 1; i >= 0; i--)
        {
            if (!mgr.participants[i].isHost)
            {
                mgr.RemoveParticipant(mgr.participants[i].id);
                break;
            }
        }
    }
}
