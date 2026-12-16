using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Meeting tablet screen + its three physical buttons. The buttons change meaning with the meeting state:
///
///   State            | Green (Btn_Invite)   | Blue (Btn_Lock)      | Red (Btn_Remove)
///   -----------------|----------------------|----------------------|----------------------
///   Not in meeting   | Start meeting        | Join meeting         | -
///   Searching/wait   | -                    | -                    | Cancel
///   Host             | End meeting (x2)     | Lock / Unlock room   | Remove guest (x2)
///   Host + request   | Accept               | Lock / Unlock room   | Decline
///   Guest            | -                    | -                    | Leave meeting (x2)
///
/// (x2) = press twice within a few seconds, so an accidental touch cannot end the meeting or remove someone.
/// </summary>
public class MeetingTabletUI : MonoBehaviour
{
    [Header("UI Text References")]
    public Text headerText;
    public Text sessionInfoText;
    public Text attendeesListText;
    public Text lockButtonText;

    private const float ConfirmWindow = 3f;

    private enum Slot { Green, Blue, Red }
    private enum Command { None, StartMeeting, JoinMeeting, Cancel, EndMeeting, ToggleLock, RemoveGuest, Accept, Decline, Leave }

    private readonly Dictionary<Slot, Text> _labels = new Dictionary<Slot, Text>();
    private Command _armedCommand = Command.None;
    private float _armedUntil;
    private bool _subscribed;

    private void Start()
    {
        foreach (MeetingTabletButton button in GetComponentsInChildren<MeetingTabletButton>(true))
        {
            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null) continue;
            _labels[ToSlot(button.actionType)] = label;
        }
        if (lockButtonText != null) _labels[Slot.Blue] = lockButtonText;

        TrySubscribe();
        RefreshDisplay();
    }

    private void Update()
    {
        if (!_subscribed) TrySubscribe();
        if (_armedCommand != Command.None && Time.unscaledTime > _armedUntil)
        {
            _armedCommand = Command.None;
            RefreshDisplay();
        }
    }

    private void TrySubscribe()
    {
        if (_subscribed || MeetingSessionManager.Instance == null) return;
        MeetingSessionManager.Instance.OnSessionUpdated += RefreshDisplay;
        _subscribed = true;
    }

    private void OnDestroy()
    {
        if (_subscribed && MeetingSessionManager.Instance != null)
        {
            MeetingSessionManager.Instance.OnSessionUpdated -= RefreshDisplay;
        }
    }

    // ------------------------------------------------------------------ Display

    public void RefreshDisplay()
    {
        MeetingSessionManager mgr = MeetingSessionManager.Instance;
        if (mgr == null)
        {
            if (sessionInfoText != null) sessionInfoText.text = "Meeting system not found in the scene.";
            return;
        }

        if (headerText != null)
        {
            string name = string.IsNullOrEmpty(mgr.ConnectedSessionName) ? mgr.sessionName : mgr.ConnectedSessionName;
            headerText.text = $"{name} (Invite-Only)";
        }

        if (sessionInfoText != null)
        {
            sessionInfoText.text = $"{StateLabel(mgr)}\n{mgr.StatusMessage}";
        }

        if (attendeesListText != null)
        {
            if (mgr.participants.Count == 0)
            {
                attendeesListText.text = "<b>Attendees:</b>\n(none yet)";
            }
            else
            {
                string list = "<b>Attendees:</b>\n";
                for (int i = 0; i < mgr.participants.Count; i++)
                {
                    var p = mgr.participants[i];
                    string role = p.isHost ? "<color=#FFD700>[HOST]</color>" : "<color=#88CCFF>[GUEST]</color>";
                    list += $"{i + 1}. {role} <b>{p.displayName}</b>\n";
                }
                if (mgr.State == MeetingSessionManager.SessionState.Hosting && mgr.PendingRequestCount > 0)
                {
                    list += $"<color=#FFAA33>Waiting to join: {mgr.PendingRequestCount}</color>";
                }
                attendeesListText.text = list;
            }
        }

        SetLabel(Slot.Green, CommandFor(mgr, Slot.Green));
        SetLabel(Slot.Blue, CommandFor(mgr, Slot.Blue));
        SetLabel(Slot.Red, CommandFor(mgr, Slot.Red));
    }

    private static string StateLabel(MeetingSessionManager mgr)
    {
        switch (mgr.State)
        {
            case MeetingSessionManager.SessionState.Hosting:
                return mgr.isRoomLocked ? "<color=#FF4444>HOST - room LOCKED</color>" : "<color=#44FF44>HOST - meeting open</color>";
            case MeetingSessionManager.SessionState.InMeeting:
                return "<color=#88CCFF>GUEST - in meeting</color>";
            case MeetingSessionManager.SessionState.Searching:
                return "<color=#FFAA33>Searching...</color>";
            case MeetingSessionManager.SessionState.WaitingForHost:
                return "<color=#FFAA33>Waiting for the host...</color>";
            default:
                return "<color=#AAAAAA>Not in a meeting</color>";
        }
    }

    private void SetLabel(Slot slot, Command command)
    {
        if (!_labels.TryGetValue(slot, out Text label) || label == null) return;
        if (command != Command.None && command == _armedCommand)
        {
            label.text = "Press again";
            return;
        }
        label.text = LabelOf(command, MeetingSessionManager.Instance);
    }

    private static string LabelOf(Command command, MeetingSessionManager mgr)
    {
        switch (command)
        {
            case Command.StartMeeting: return "Start Meeting";
            case Command.JoinMeeting: return "Join Meeting";
            case Command.Cancel: return "Cancel";
            case Command.EndMeeting: return "End Meeting";
            case Command.ToggleLock: return mgr != null && mgr.isRoomLocked ? "Unlock Room" : "Lock Room";
            case Command.RemoveGuest: return "Remove Guest";
            case Command.Accept: return "Accept";
            case Command.Decline: return "Decline";
            case Command.Leave: return "Leave Meeting";
            default: return "-";
        }
    }

    // ------------------------------------------------------------------ What each button does in each state

    private static Command CommandFor(MeetingSessionManager mgr, Slot slot)
    {
        if (mgr == null) return Command.None;
        switch (mgr.State)
        {
            case MeetingSessionManager.SessionState.Idle:
                return slot == Slot.Green ? Command.StartMeeting : slot == Slot.Blue ? Command.JoinMeeting : Command.None;

            case MeetingSessionManager.SessionState.Searching:
            case MeetingSessionManager.SessionState.WaitingForHost:
                return slot == Slot.Red ? Command.Cancel : Command.None;

            case MeetingSessionManager.SessionState.Hosting:
                bool hasRequest = mgr.CurrentRequest != null;
                if (slot == Slot.Blue) return Command.ToggleLock;
                if (slot == Slot.Green) return hasRequest ? Command.Accept : Command.EndMeeting;
                if (hasRequest) return Command.Decline;
                return mgr.participants.Exists(p => !p.isHost) ? Command.RemoveGuest : Command.None;

            case MeetingSessionManager.SessionState.InMeeting:
                return slot == Slot.Red ? Command.Leave : Command.None;
        }
        return Command.None;
    }

    private static bool NeedsConfirmation(Command c) =>
        c == Command.EndMeeting || c == Command.RemoveGuest || c == Command.Leave;

    private void Press(Slot slot)
    {
        MeetingSessionManager mgr = MeetingSessionManager.Instance;
        Command command = CommandFor(mgr, slot);
        if (command == Command.None) return;

        if (NeedsConfirmation(command) && _armedCommand != command)
        {
            _armedCommand = command;
            _armedUntil = Time.unscaledTime + ConfirmWindow;
            RefreshDisplay();
            return;
        }
        _armedCommand = Command.None;

        switch (command)
        {
            case Command.StartMeeting: mgr.StartMeeting(); break;
            case Command.JoinMeeting: mgr.JoinMeeting(); break;
            case Command.Cancel: mgr.CancelJoin(); break;
            case Command.EndMeeting: mgr.EndMeeting(); break;
            case Command.ToggleLock: mgr.ToggleRoomLock(); break;
            case Command.RemoveGuest: mgr.RemoveLastGuest(); break;
            case Command.Accept: mgr.AcceptCurrentRequest(); break;
            case Command.Decline: mgr.DeclineCurrentRequest(); break;
            case Command.Leave: mgr.LeaveMeeting(); break;
        }
        RefreshDisplay();
    }

    private static Slot ToSlot(MeetingTabletButton.TabletButtonAction action)
    {
        switch (action)
        {
            case MeetingTabletButton.TabletButtonAction.InviteGuest: return Slot.Green;
            case MeetingTabletButton.TabletButtonAction.ToggleLock: return Slot.Blue;
            default: return Slot.Red;
        }
    }

    // ------------------------------------------------------------------ Called by MeetingTabletButton (names kept for existing prefab wiring)

    public void OnClickInvite() => Press(Slot.Green);

    public void OnClickToggleLock() => Press(Slot.Blue);

    public void OnClickRemoveLastGuest() => Press(Slot.Red);
}
