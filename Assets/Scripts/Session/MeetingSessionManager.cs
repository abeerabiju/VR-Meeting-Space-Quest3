using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// Stage 1 meeting session (same Wi-Fi, no cloud) on top of Unity Netcode for GameObjects and the scene's
/// Meta "[BuildingBlock] Network Manager".
///
/// Host: StartMeeting() -> NGO host + UDP beacon (MeetingDiscovery). Join requests wait (ConnectionApprovalResponse.Pending)
///       until the host taps Accept / Decline on the tablet. Host can remove guests, lock the room and end the meeting.
/// Guest: JoinMeeting() -> listen for a beacon -> StartClient -> wait for the host's decision.
/// If the host ends the meeting, removes a guest, or the connection drops, the guest sees a message (MeetingNotice).
/// No Meta account data is used: names are generated locally ("Guest-1234").
/// </summary>
public class MeetingSessionManager : MonoBehaviour
{
    public static MeetingSessionManager Instance { get; private set; }

    public enum SessionState { Idle, Searching, WaitingForHost, Hosting, InMeeting }

    [Serializable]
    public class ParticipantInfo
    {
        public ulong clientId;
        public string displayName;
        public string seatName;
        public bool isHost;
        public bool isMuted;
    }

    public class JoinRequest
    {
        public ulong clientId;
        public string displayName;
        public float receivedAt;
        public NetworkManager.ConnectionApprovalResponse response;
    }

    // Messages shown to guests (sent as NGO disconnect reasons).
    public const string ReasonHostEnded = "The host ended the meeting.";
    public const string ReasonRemoved = "You were removed from the meeting by the host.";
    public const string ReasonDeclined = "The host declined your request to join.";
    public const string ReasonLocked = "The meeting is locked by the host.";
    public const string ReasonFull = "The meeting is full.";
    public const string ReasonConnectionLost = "Connection to the host was lost — the meeting has ended.";

    private const string RosterMessageName = "MRQ.Roster";

    // Host sits at the head of the table; guests fill the side seats in this order (spawn points under [SpawnPoints]).
    private static readonly string[] SeatOrder =
    {
        "Spawn_Head", "Spawn_Seat_L1", "Spawn_Seat_R1", "Spawn_Seat_L2", "Spawn_Seat_R2",
        "Spawn_Seat_L3", "Spawn_Seat_R3", "Spawn_Seat_L4", "Spawn_Seat_R4"
    };

    [Header("Meeting")]
    public string sessionName = "Boardroom Alpha";
    public bool isRoomLocked = false;
    [Tooltip("UDP port of the meeting (Unity Transport).")]
    public ushort gamePort = 7777;
    [Tooltip("How long a guest searches for a meeting on the Wi-Fi.")]
    public float searchTimeoutSeconds = 20f;
    [Tooltip("How long a join request may wait for the host's Accept/Decline (must be the same on host and guest).")]
    public int approvalTimeoutSeconds = 60;

    [Header("Participants (live, filled at runtime)")]
    public List<ParticipantInfo> participants = new List<ParticipantInfo>();

    [Header("Audio")]
    public AudioSource sessionAudio;

    public event Action OnSessionUpdated;

    public SessionState State { get; private set; } = SessionState.Idle;
    public string StatusMessage { get; private set; } = "";
    public string ConnectedSessionName { get; private set; } = "";
    public JoinRequest CurrentRequest => _requests.Count > 0 ? _requests[0] : null;
    public int PendingRequestCount => _requests.Count;

    private readonly List<JoinRequest> _requests = new List<JoinRequest>();
    private readonly Dictionary<ulong, string> _approvedNames = new Dictionary<ulong, string>();
    private readonly MeetingDiscovery _discovery = new MeetingDiscovery();
    private NetworkManager _subscribedNet;
    private string _localName;
    private float _stateDeadline;
    private bool _placedAtSeat;
    private bool _leavingOnPurpose;

    private static NetworkManager Net => NetworkManager.Singleton;

    // ------------------------------------------------------------------ Unity lifecycle

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        if (sessionAudio == null)
        {
            sessionAudio = gameObject.AddComponent<AudioSource>();
            sessionAudio.playOnAwake = false;
            sessionAudio.spatialBlend = 0.5f;
        }

        _localName = "Guest-" + UnityEngine.Random.Range(1000, 10000);
        participants.Clear();
        SetStatus("Not in a meeting. Start a meeting, or join one on this Wi-Fi.");
    }

    private void Update()
    {
        switch (State)
        {
            case SessionState.Hosting:
                _discovery.UpdateBeacon(sessionName, gamePort, isRoomLocked);
                DropExpiredRequests();
                break;

            case SessionState.Searching:
                if (_discovery.TryReceive(out MeetingDiscovery.FoundMeeting found))
                {
                    if (found.Locked)
                    {
                        SetStatus($"Found \"{found.SessionName}\", but it is locked. Still looking...");
                        Notify();
                    }
                    else
                    {
                        ConnectToHost(found);
                    }
                }
                else if (Time.unscaledTime > _stateDeadline)
                {
                    _discovery.Stop();
                    ReturnToIdle("No meeting found on this Wi-Fi. Is the host's meeting started, and are both headsets on the same network?");
                }
                break;

            case SessionState.WaitingForHost:
                if (Time.unscaledTime > _stateDeadline)
                {
                    StopNetwork();
                    ReturnToIdle("The host did not answer in time.");
                }
                break;
        }
    }

    private void OnDestroy()
    {
        _discovery.Stop();
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    private void OnApplicationQuit()
    {
        // Best effort when the host quits normally; a crash is reported to guests as "connection lost".
        if (State == SessionState.Hosting && Net != null && Net.IsServer)
        {
            DisconnectAllGuests(ReasonHostEnded);
        }
    }

    // ------------------------------------------------------------------ Host actions

    public void StartMeeting()
    {
        if (State != SessionState.Idle) return;
        NetworkManager net = Net;
        if (!PrepareNetwork(net, "127.0.0.1", gamePort)) return;

        if (!net.StartHost())
        {
            Unsubscribe();
            ReturnToIdle($"Could not start the meeting. Is port {gamePort} already in use?");
            return;
        }

        State = SessionState.Hosting;
        isRoomLocked = false;
        _requests.Clear();
        _approvedNames.Clear();
        ConnectedSessionName = sessionName;
        participants.Clear();
        participants.Add(new ParticipantInfo
        {
            clientId = net.LocalClientId,
            displayName = "Host (you)",
            seatName = SeatOrder[0],
            isHost = true
        });
        MoveLocalRigToSeat(SeatOrder[0]);
        _discovery.StartBeacon();
        SetStatus("Meeting started. Guests on this Wi-Fi can now tap \"Join meeting\".");
        PlayChime(1.2f);
        BroadcastRoster();
        Notify();
    }

    public void AcceptCurrentRequest() => AnswerCurrentRequest(true);

    public void DeclineCurrentRequest() => AnswerCurrentRequest(false);

    private void AnswerCurrentRequest(bool accept)
    {
        if (State != SessionState.Hosting || _requests.Count == 0) return;
        JoinRequest request = _requests[0];
        _requests.RemoveAt(0);

        if (accept && SeatsInUse() >= SeatOrder.Length)
        {
            accept = false;
            request.response.Reason = ReasonFull;
        }

        if (accept)
        {
            _approvedNames[request.clientId] = request.displayName;
            request.response.CreatePlayerObject = false;
            request.response.Approved = true;
        }
        else
        {
            request.response.Approved = false;
            if (string.IsNullOrEmpty(request.response.Reason)) request.response.Reason = ReasonDeclined;
        }
        request.response.Pending = false; // NGO picks the decision up on its next update

        PlayChime(accept ? 1.1f : 0.8f);
        SetStatus(accept ? $"{request.displayName} is joining..." : $"Declined {request.displayName}.");
        Notify();
    }

    public void RemoveLastGuest()
    {
        if (State != SessionState.Hosting) return;
        for (int i = participants.Count - 1; i >= 0; i--)
        {
            if (!participants[i].isHost)
            {
                RemoveParticipant(participants[i].clientId);
                return;
            }
        }
        SetStatus("There is no guest to remove.");
        Notify();
    }

    public void RemoveParticipant(ulong clientId)
    {
        NetworkManager net = Net;
        if (State != SessionState.Hosting || net == null || !net.IsServer || clientId == net.LocalClientId) return;

        ParticipantInfo p = participants.Find(x => x.clientId == clientId);
        net.DisconnectClient(clientId, ReasonRemoved);
        participants.RemoveAll(x => x.clientId == clientId);
        _approvedNames.Remove(clientId);
        PlayChime(0.85f);
        SetStatus($"Removed {(p != null ? p.displayName : "guest")} from the meeting.");
        BroadcastRoster();
        Notify();
    }

    public void ToggleRoomLock()
    {
        if (State != SessionState.Hosting) return;
        isRoomLocked = !isRoomLocked;
        if (isRoomLocked)
        {
            // Decline everybody who is still waiting.
            while (_requests.Count > 0)
            {
                JoinRequest r = _requests[0];
                _requests.RemoveAt(0);
                r.response.Approved = false;
                r.response.Reason = ReasonLocked;
                r.response.Pending = false;
            }
        }
        PlayChime(isRoomLocked ? 0.95f : 1.1f);
        SetStatus(isRoomLocked ? "Room locked: nobody new can join." : "Room unlocked: guests can ask to join.");
        Notify();
    }

    public void EndMeeting()
    {
        if (State != SessionState.Hosting) return;
        _discovery.Stop();
        DisconnectAllGuests(ReasonHostEnded);
        // Give the disconnect reasons a moment to reach the guests before the host stops.
        StartCoroutine(ShutdownAfterDelay(0.5f, "You ended the meeting."));
        State = SessionState.Idle; // block further input immediately
        SetStatus("Ending the meeting...");
        Notify();
    }

    private IEnumerator ShutdownAfterDelay(float seconds, string message)
    {
        yield return new WaitForSecondsRealtime(seconds);
        StopNetwork();
        ReturnToIdle(message);
        MeetingNotice.Show(message, 4f);
    }

    private void DisconnectAllGuests(string reason)
    {
        NetworkManager net = Net;
        if (net == null || !net.IsServer) return;
        var ids = new List<ulong>(net.ConnectedClientsIds);
        foreach (ulong id in ids)
        {
            if (id != net.LocalClientId) net.DisconnectClient(id, reason);
        }
        // Requests that are still waiting get the same answer.
        foreach (JoinRequest r in _requests)
        {
            r.response.Approved = false;
            r.response.Reason = reason;
            r.response.Pending = false;
        }
        _requests.Clear();
    }

    // ------------------------------------------------------------------ Guest actions

    public void JoinMeeting()
    {
        if (State != SessionState.Idle) return;
        try
        {
            _discovery.StartListening();
        }
        catch (Exception e)
        {
            ReturnToIdle($"Cannot search the Wi-Fi: {e.Message}");
            return;
        }
        State = SessionState.Searching;
        _stateDeadline = Time.unscaledTime + searchTimeoutSeconds;
        SetStatus("Looking for a meeting on this Wi-Fi...");
        Notify();
    }

    /// <summary>Test helper: join a meeting hosted on this same PC (skips the Wi-Fi search).</summary>
    public void JoinOnThisPC()
    {
        if (State != SessionState.Idle && State != SessionState.Searching) return;
        _discovery.Stop();
        ConnectToHost(new MeetingDiscovery.FoundMeeting
        {
            Address = "127.0.0.1",
            Port = gamePort,
            Locked = false,
            SessionName = sessionName
        });
    }

    private void ConnectToHost(MeetingDiscovery.FoundMeeting found)
    {
        Debug.Log($"[MeetingSession] Connecting to {found.Address}:{found.Port} (\"{found.SessionName}\")");
        _discovery.Stop();
        NetworkManager net = Net;
        if (!PrepareNetwork(net, found.Address, found.Port)) return;

        if (!net.StartClient())
        {
            Unsubscribe();
            ReturnToIdle("Could not connect to the meeting.");
            return;
        }

        // Register before the host can send anything, so the first participant list is not missed.
        net.CustomMessagingManager?.RegisterNamedMessageHandler(RosterMessageName, HandleRosterMessage);
        ConnectedSessionName = found.SessionName;
        State = SessionState.WaitingForHost;
        _stateDeadline = Time.unscaledTime + approvalTimeoutSeconds + 10f;
        SetStatus($"Found \"{found.SessionName}\". Waiting for the host to let you in...");
        Notify();
    }

    public void CancelJoin()
    {
        if (State == SessionState.Searching)
        {
            _discovery.Stop();
            ReturnToIdle("Search cancelled.");
        }
        else if (State == SessionState.WaitingForHost)
        {
            StopNetwork();
            ReturnToIdle("Join request cancelled.");
        }
    }

    public void LeaveMeeting()
    {
        if (State != SessionState.InMeeting) return;
        StopNetwork();
        ReturnToIdle("You left the meeting.");
        MeetingNotice.Show("You left the meeting.", 4f);
    }

    // ------------------------------------------------------------------ Netcode setup and callbacks

    private bool PrepareNetwork(NetworkManager net, string address, ushort port)
    {
        if (net == null)
        {
            ReturnToIdle("No Network Manager in the scene.");
            return false;
        }
        if (net.IsListening)
        {
            ReturnToIdle("The network is already running.");
            return false;
        }
        var transport = net.NetworkConfig.NetworkTransport as UnityTransport;
        if (transport == null) transport = net.GetComponent<UnityTransport>();
        if (transport == null)
        {
            ReturnToIdle("The Network Manager has no Unity Transport.");
            return false;
        }

        // Host listens on all network adapters; a guest connects to the address found by discovery.
        transport.SetConnectionData(address, port, "0.0.0.0");
        net.NetworkConfig.NetworkTransport = transport;
        net.NetworkConfig.ConnectionApproval = true;
        net.NetworkConfig.ClientConnectionBufferTimeout = approvalTimeoutSeconds;
        net.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(_localName);
        net.ConnectionApprovalCallback = ApprovalCheck;

        _leavingOnPurpose = false;
        _placedAtSeat = false;
        Subscribe(net);
        return true;
    }

    private void Subscribe(NetworkManager net)
    {
        Unsubscribe();
        _subscribedNet = net;
        net.OnClientConnectedCallback += HandleClientConnected;
        net.OnClientDisconnectCallback += HandleClientDisconnected;
        net.OnTransportFailure += HandleTransportFailure;
    }

    private void Unsubscribe()
    {
        if (_subscribedNet == null) return;
        _subscribedNet.OnClientConnectedCallback -= HandleClientConnected;
        _subscribedNet.OnClientDisconnectCallback -= HandleClientDisconnected;
        _subscribedNet.OnTransportFailure -= HandleTransportFailure;
        if (_subscribedNet.CustomMessagingManager != null)
        {
            _subscribedNet.CustomMessagingManager.UnregisterNamedMessageHandler(RosterMessageName);
        }
        if (_subscribedNet.ConnectionApprovalCallback == (Action<NetworkManager.ConnectionApprovalRequest, NetworkManager.ConnectionApprovalResponse>)ApprovalCheck)
        {
            _subscribedNet.ConnectionApprovalCallback = null;
        }
        _subscribedNet = null;
    }

    /// <summary>Runs on the host for every connection attempt (including the host itself).</summary>
    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.CreatePlayerObject = false;

        if (request.ClientNetworkId == NetworkManager.ServerClientId)
        {
            response.Approved = true;
            response.Pending = false;
            return;
        }

        if (isRoomLocked || State != SessionState.Hosting)
        {
            response.Approved = false;
            response.Reason = ReasonLocked;
            response.Pending = false;
            return;
        }

        if (SeatsInUse() >= SeatOrder.Length)
        {
            response.Approved = false;
            response.Reason = ReasonFull;
            response.Pending = false;
            return;
        }

        string name = "Guest";
        try
        {
            if (request.Payload != null && request.Payload.Length > 0 && request.Payload.Length <= 64)
                name = Encoding.UTF8.GetString(request.Payload);
        }
        catch (Exception) { }

        // Wait for the host's decision on the tablet.
        response.Pending = true;
        _requests.Add(new JoinRequest
        {
            clientId = request.ClientNetworkId,
            displayName = name,
            receivedAt = Time.unscaledTime,
            response = response
        });
        PlayChime(1.3f);
        SetStatus($"{name} wants to join.");
        MeetingNotice.Show($"{name} wants to join. Accept or decline on the tablet.", 5f);
        Notify();
    }

    private void DropExpiredRequests()
    {
        for (int i = _requests.Count - 1; i >= 0; i--)
        {
            // NGO times the request out itself after approvalTimeoutSeconds; forget it here too.
            if (Time.unscaledTime - _requests[i].receivedAt > approvalTimeoutSeconds)
            {
                _requests.RemoveAt(i);
                Notify();
            }
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        NetworkManager net = Net;
        if (net == null) return;

        if (net.IsServer)
        {
            if (clientId == net.LocalClientId) return; // the host itself
            string name = _approvedNames.TryGetValue(clientId, out string n) ? n : $"Guest {clientId}";
            participants.Add(new ParticipantInfo
            {
                clientId = clientId,
                displayName = name,
                seatName = NextFreeSeat(),
                isHost = false
            });
            SetStatus($"{name} joined the meeting.");
            PlayChime(1.2f);
            BroadcastRoster();
            Notify();
        }
        else if (clientId == net.LocalClientId)
        {
            // Guest: accepted by the host.
            State = SessionState.InMeeting;
            SetStatus($"You joined \"{ConnectedSessionName}\".");
            MeetingNotice.Show($"You joined \"{ConnectedSessionName}\".", 4f);
            PlayChime(1.2f);
            Notify();
        }
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        NetworkManager net = Net;
        if (net == null) return;

        if (net.IsServer)
        {
            if (clientId == net.LocalClientId) return;
            _requests.RemoveAll(r => r.clientId == clientId);
            ParticipantInfo p = participants.Find(x => x.clientId == clientId);
            if (p != null)
            {
                participants.Remove(p);
                _approvedNames.Remove(clientId);
                if (State == SessionState.Hosting)
                {
                    SetStatus($"{p.displayName} left the meeting.");
                    PlayChime(0.9f);
                    BroadcastRoster();
                }
            }
            Notify();
            return;
        }

        // Guest side: we were disconnected (host ended, removed, declined, or the connection dropped).
        if (_leavingOnPurpose) return;
        string reason = net.DisconnectReason;
        string message;
        if (!string.IsNullOrEmpty(reason))
            message = reason;
        else if (State == SessionState.WaitingForHost)
            message = "Could not join the meeting (no answer from the host).";
        else
            message = ReasonConnectionLost;

        Unsubscribe();
        ReturnToIdle(message);
        MeetingNotice.Show(message, 8f);
    }

    private void HandleTransportFailure()
    {
        if (_leavingOnPurpose) return;
        bool wasHost = State == SessionState.Hosting;
        _discovery.Stop();
        Unsubscribe();
        string message = wasHost ? "The meeting stopped because of a network error." : ReasonConnectionLost;
        ReturnToIdle(message);
        MeetingNotice.Show(message, 8f);
    }

    // ------------------------------------------------------------------ Roster (host -> guests)

    private void BroadcastRoster()
    {
        NetworkManager net = Net;
        if (net == null || !net.IsServer || net.CustomMessagingManager == null) return;

        using (var writer = new FastBufferWriter(256, Allocator.Temp, 8192))
        {
            writer.WriteValueSafe(sessionName);
            writer.WriteValueSafe(participants.Count);
            foreach (ParticipantInfo p in participants)
            {
                writer.WriteValueSafe(p.clientId);
                writer.WriteValueSafe(p.isHost ? "Host" : p.displayName);
                writer.WriteValueSafe(p.seatName ?? "");
                writer.WriteValueSafe(p.isHost);
            }
            var guests = new List<ulong>();
            foreach (ulong id in net.ConnectedClientsIds)
            {
                if (id != net.LocalClientId) guests.Add(id);
            }
            if (guests.Count > 0)
            {
                net.CustomMessagingManager.SendNamedMessage(RosterMessageName, guests, writer, NetworkDelivery.ReliableSequenced);
            }
        }
    }

    private void HandleRosterMessage(ulong senderClientId, FastBufferReader reader)
    {
        NetworkManager net = Net;
        if (net == null || senderClientId != NetworkManager.ServerClientId) return;

        reader.ReadValueSafe(out string hostSessionName);
        reader.ReadValueSafe(out int count);
        var list = new List<ParticipantInfo>();
        for (int i = 0; i < count && i < 32; i++)
        {
            reader.ReadValueSafe(out ulong id);
            reader.ReadValueSafe(out string name);
            reader.ReadValueSafe(out string seat);
            reader.ReadValueSafe(out bool host);
            list.Add(new ParticipantInfo
            {
                clientId = id,
                displayName = id == net.LocalClientId ? name + " (you)" : name,
                seatName = seat,
                isHost = host
            });
        }

        ConnectedSessionName = hostSessionName;
        participants = list;

        ParticipantInfo me = list.Find(x => x.clientId == net.LocalClientId);
        if (me != null && !_placedAtSeat && !string.IsNullOrEmpty(me.seatName))
        {
            MoveLocalRigToSeat(me.seatName);
        }
        Notify();
    }

    // ------------------------------------------------------------------ Helpers

    private int SeatsInUse() => participants.Count + _requests.Count;

    private string NextFreeSeat()
    {
        foreach (string seat in SeatOrder)
        {
            if (!participants.Exists(p => p.seatName == seat)) return seat;
        }
        return SeatOrder[SeatOrder.Length - 1];
    }

    private void MoveLocalRigToSeat(string seatName)
    {
        GameObject seat = GameObject.Find(seatName);
        var rig = FindAnyObjectByType<OVRCameraRig>();
        if (seat == null || rig == null)
        {
            Debug.LogWarning($"[MeetingSession] Could not place the player at {seatName} (seat or camera rig not found).");
            return;
        }
        rig.transform.SetPositionAndRotation(seat.transform.position, seat.transform.rotation);
        _placedAtSeat = true;
    }

    private void StopNetwork()
    {
        _leavingOnPurpose = true;
        _discovery.Stop();
        NetworkManager net = Net;
        Unsubscribe();
        if (net != null && (net.IsListening || net.IsClient || net.IsServer))
        {
            net.Shutdown();
        }
    }

    private void ReturnToIdle(string message)
    {
        State = SessionState.Idle;
        isRoomLocked = false;
        _requests.Clear();
        _approvedNames.Clear();
        participants.Clear();
        ConnectedSessionName = "";
        SetStatus(message);
        Notify();
    }

    private void SetStatus(string message)
    {
        StatusMessage = message;
        Debug.Log($"[MeetingSession] {message}");
    }

    private void Notify() => OnSessionUpdated?.Invoke();

    private void PlayChime(float pitch)
    {
        if (sessionAudio != null)
        {
            sessionAudio.pitch = pitch;
            sessionAudio.PlayOneShot(GetProceduralChimeClip());
        }
    }

    private static AudioClip _cachedChimeClip;
    private static AudioClip GetProceduralChimeClip()
    {
        if (_cachedChimeClip != null) return _cachedChimeClip;

        int sampleRate = 44100;
        float duration = 0.12f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 28f);
            float tone = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.3f;
            samples[i] = tone * env * 0.25f;
        }

        _cachedChimeClip = AudioClip.Create("ModerationChime", sampleCount, 1, sampleRate, false);
        _cachedChimeClip.SetData(samples, 0);
        return _cachedChimeClip;
    }
}
