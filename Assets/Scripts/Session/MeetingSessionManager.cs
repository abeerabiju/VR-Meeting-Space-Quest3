using System;
using System.Collections.Generic;
using UnityEngine;

public class MeetingSessionManager : MonoBehaviour
{
    public static MeetingSessionManager Instance { get; private set; }

    [System.Serializable]
    public class ParticipantInfo
    {
        public string id;
        public string displayName;
        public string seatName;
        public bool isHost;
        public bool isMuted;

        public ParticipantInfo(string id, string displayName, string seatName, bool isHost)
        {
            this.id = id;
            this.displayName = displayName;
            this.seatName = seatName;
            this.isHost = isHost;
            this.isMuted = false;
        }
    }

    [Header("Session Info (Invite-Only)")]
    public string sessionName = "Boardroom Alpha";
    public string inviteCode = "MRQ-7842";
    public bool isRoomLocked = false;

    [Header("Connected Participants")]
    public List<ParticipantInfo> participants = new List<ParticipantInfo>();

    [Header("Audio")]
    public AudioSource sessionAudio;

    public event Action OnSessionUpdated;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (sessionAudio == null)
        {
            sessionAudio = gameObject.AddComponent<AudioSource>();
            sessionAudio.playOnAwake = false;
            sessionAudio.spatialBlend = 0.5f;
        }

        InitializeDefaultSession();
    }

    private void InitializeDefaultSession()
    {
        participants.Clear();
        // Host (Local User at head of table)
        participants.Add(new ParticipantInfo("host-001", "Host (You)", "Head of Table", true));
        // Remote Participant 1
        participants.Add(new ParticipantInfo("user-002", "Participant_02", "Chair L1", false));
        // Remote Participant 2
        participants.Add(new ParticipantInfo("user-003", "Participant_03", "Chair R1", false));
    }

    public void RemoveParticipant(string participantId)
    {
        int index = participants.FindIndex(p => p.id == participantId);
        if (index >= 0)
        {
            string removedName = participants[index].displayName;
            participants.RemoveAt(index);
            PlayChime(0.85f);
            Debug.Log($"🔴 [Host Moderation] Removed participant '{removedName}' (ID: {participantId}) from session.");
            OnSessionUpdated?.Invoke();
        }
    }

    public void InviteNewGuest()
    {
        if (isRoomLocked)
        {
            Debug.LogWarning("⚠️ [Session] Cannot invite: Room is currently locked by host.");
            return;
        }

        int nextNum = participants.Count + 1;
        string newId = $"user-{Guid.NewGuid().ToString().Substring(0, 4)}";
        string seat = $"Chair L{nextNum % 4 + 1}";
        participants.Add(new ParticipantInfo(newId, $"Guest_{nextNum}", seat, false));
        PlayChime(1.2f);
        Debug.Log($"🟢 [Session] Invited and spawned new guest '{newId}' at {seat}.");
        OnSessionUpdated?.Invoke();
    }

    public void ToggleRoomLock()
    {
        isRoomLocked = !isRoomLocked;
        PlayChime(isRoomLocked ? 0.95f : 1.1f);
        Debug.Log($"🔒 [Session] Room locked state set to: {isRoomLocked}");
        OnSessionUpdated?.Invoke();
    }

    public void ToggleMute(string participantId)
    {
        var p = participants.Find(x => x.id == participantId);
        if (p != null)
        {
            p.isMuted = !p.isMuted;
            PlayChime(p.isMuted ? 0.7f : 1.0f);
            OnSessionUpdated?.Invoke();
        }
    }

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
