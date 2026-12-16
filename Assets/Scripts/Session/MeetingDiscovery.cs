using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

/// <summary>
/// Stage 1 (same Wi-Fi) meeting discovery. The host broadcasts a small UDP "beacon" once per second;
/// a guest listens for it and learns the host's address from the sender of the packet.
/// Plain .NET sockets only (no extra packages). Polled from Update (no background threads).
/// Note: Wi-Fi networks with "client isolation" (common on university/eduroam networks) block this;
/// use a phone hotspot or a private router for testing.
/// </summary>
public sealed class MeetingDiscovery : IDisposable
{
    public const int DiscoveryPort = 47777;
    private const string ProtocolTag = "MRQ1";
    private const float BeaconInterval = 1f;

    public struct FoundMeeting
    {
        public string Address;
        public ushort Port;
        public bool Locked;
        public string SessionName;
    }

    private UdpClient _sender;
    private UdpClient _listener;
    private float _nextBeaconTime;
    private bool _sendErrorLogged;
#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _multicastLock;
#endif

    // ---------- Host side ----------

    public void StartBeacon()
    {
        Stop();
        _sender = new UdpClient();
        _sender.EnableBroadcast = true;
        _nextBeaconTime = 0f;
        _sendErrorLogged = false;
        Debug.Log("[MeetingDiscovery] Announcing the meeting on: " + string.Join(", ", GetBroadcastAddresses()) + $" (UDP port {DiscoveryPort})");
    }

    /// <summary>Call every frame while hosting; sends at most one beacon per second.</summary>
    public void UpdateBeacon(string sessionName, ushort gamePort, bool locked)
    {
        if (_sender == null || Time.unscaledTime < _nextBeaconTime) return;
        _nextBeaconTime = Time.unscaledTime + BeaconInterval;

        string safeName = (sessionName ?? "Meeting").Replace("|", "/");
        byte[] data = Encoding.UTF8.GetBytes($"{ProtocolTag}|{gamePort}|{(locked ? 1 : 0)}|{safeName}");

        foreach (IPAddress target in GetBroadcastAddresses())
        {
            try
            {
                _sender.Send(data, data.Length, new IPEndPoint(target, DiscoveryPort));
            }
            catch (Exception e)
            {
                if (!_sendErrorLogged)
                {
                    _sendErrorLogged = true;
                    Debug.LogWarning($"[MeetingDiscovery] Beacon send to {target} failed: {e.Message}");
                }
            }
        }
    }

    // ---------- Guest side ----------

    public void StartListening()
    {
        Stop();
        AcquireMulticastLock();
        _listener = new UdpClient();
        _listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _listener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
        Debug.Log($"[MeetingDiscovery] Listening for meetings on UDP port {DiscoveryPort}");
    }

    /// <summary>Returns true when a beacon from a meeting host has been received.</summary>
    public bool TryReceive(out FoundMeeting meeting)
    {
        meeting = default;
        if (_listener == null) return false;

        try
        {
            while (_listener.Available > 0)
            {
                IPEndPoint from = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = _listener.Receive(ref from);
                string[] parts = Encoding.UTF8.GetString(data).Split(new[] { '|' }, 4);
                if (parts.Length == 4 && parts[0] == ProtocolTag && ushort.TryParse(parts[1], out ushort port))
                {
                    Debug.Log($"[MeetingDiscovery] Found a meeting at {from.Address}");
                    meeting = new FoundMeeting
                    {
                        Address = from.Address.ToString(),
                        Port = port,
                        Locked = parts[2] == "1",
                        SessionName = parts[3]
                    };
                    return true;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[MeetingDiscovery] Receive failed: {e.Message}");
        }
        return false;
    }

    // ---------- Common ----------

    public void Stop()
    {
        try { _sender?.Close(); } catch (Exception) { }
        try { _listener?.Close(); } catch (Exception) { }
        _sender = null;
        _listener = null;
        ReleaseMulticastLock();
    }

    public void Dispose() => Stop();

    /// <summary>255.255.255.255, the directed broadcast address of every active IPv4 network, and 127.0.0.1
    /// (so a second copy of the app on the same PC always finds the meeting, even with no network).</summary>
    private static List<IPAddress> GetBroadcastAddresses()
    {
        var result = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;

                foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                    byte[] ip = ua.Address.GetAddressBytes();
                    byte[] mask = ua.IPv4Mask.GetAddressBytes();
                    if (ip.Length != 4 || mask.Length != 4) continue;

                    var broadcast = new byte[4];
                    for (int i = 0; i < 4; i++) broadcast[i] = (byte)(ip[i] | ~mask[i]);
                    var address = new IPAddress(broadcast);
                    if (!result.Contains(address)) result.Add(address);
                }
            }
        }
        catch (Exception)
        {
            // Some platforms do not implement interface/mask queries; the global broadcast address is still used.
        }
        return result;
    }

    // Android may drop broadcast/multicast packets to save power unless a Wi-Fi MulticastLock is held
    // (needs android.permission.CHANGE_WIFI_MULTICAST_STATE, declared in Assets/Plugins/Android/AndroidManifest.xml).
    private void AcquireMulticastLock()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var wifi = activity.Call<AndroidJavaObject>("getSystemService", "wifi"))
            {
                _multicastLock = wifi.Call<AndroidJavaObject>("createMulticastLock", "mrq-meeting-discovery");
                _multicastLock.Call("setReferenceCounted", false);
                _multicastLock.Call("acquire");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[MeetingDiscovery] Could not acquire Wi-Fi multicast lock: {e.Message}");
            _multicastLock = null;
        }
#endif
    }

    private void ReleaseMulticastLock()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_multicastLock == null) return;
        try { _multicastLock.Call("release"); } catch (Exception) { }
        _multicastLock.Dispose();
        _multicastLock = null;
#endif
    }
}
