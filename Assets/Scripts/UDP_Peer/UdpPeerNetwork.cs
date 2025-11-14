using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class UdpPeerNetwork : MonoBehaviour
{
    public static UdpPeerNetwork Instance { get; private set; }

    [Header("Networking")]
    public int port = 50000;
    public float sendInterval = 0.05f; // seconds

    [Header("References")]
    public Transform localPlayer;         // assign or set via SetLocalPlayer()
    public GameObject remoteAvatarPrefab; // prefab for remote players

    // Event: fired when any remote chat message is received
    // string: senderId, string: message
    public event Action<string, string> OnChatReceived;

    private UdpClient sender;
    private UdpClient receiver;
    private IPEndPoint broadcastEndPoint;

    private string clientId;

    // Store remote avatars by id
    private readonly Dictionary<string, AvatarIdentity> remoteAvatars =
        new Dictionary<string, AvatarIdentity>();

    // Received data buffer (thread -> main thread)
    private struct RemoteState
    {
        public string id;
        public Vector3 position;
        public string message;
    }

    private readonly List<RemoteState> pendingStates = new List<RemoteState>();
    private readonly object pendingLock = new object();

    // Chat text to attach to next outgoing packet
    private string pendingChatToSend = "";
    private readonly object chatLock = new object();

    private float sendTimer = 0f;

    // ---------- Unity lifecycle ----------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        clientId = Guid.NewGuid().ToString().Substring(0, 8);
        Debug.Log("[UDP] Client ID: " + clientId);

        // Sender
        sender = new UdpClient();
        sender.EnableBroadcast = true;
        broadcastEndPoint = new IPEndPoint(IPAddress.Broadcast, port);

        // Receiver
        receiver = new UdpClient(port);
        StartReceiveLoop();

        Debug.Log("[UDP] Peer started on port " + port);
    }

    private void Update()
    {
        if (localPlayer != null)
        {
            // Periodic broadcast of local position + optional chat
            sendTimer += Time.deltaTime;
            if (sendTimer >= sendInterval)
            {
                sendTimer = 0f;

                string chatToSend = "";
                lock (chatLock)
                {
                    chatToSend = pendingChatToSend;
                    pendingChatToSend = ""; // send once then clear
                }

                SendLocalState(chatToSend);
            }
        }

        // Apply received data on main thread
        ApplyRemoteStates();
    }

    private void OnApplicationQuit()
    {
        try
        {
            sender?.Close();
            receiver?.Close();
        }
        catch { }
    }

    // ---------- Public API (students can call, but don't edit code) ----------

    /// <summary>
    /// Set or change the local player transform at runtime.
    /// Call this after you spawn your local player prefab.
    /// </summary>
    public void SetLocalPlayer(Transform player)
    {
        localPlayer = player;
    }

    /// <summary>
    /// Queue a chat message to be sent to all peers.
    /// The message will be attached to the next UDP packet.
    /// </summary>
    public void SendChatMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        message = message.Replace("\n", " ").Replace("\r", " ");

        lock (chatLock)
        {
            // For classroom demo: last message wins
            pendingChatToSend = message;
        }
    }

    // ---------- Internal: sending ----------

    private void SendLocalState(string chatMessage)
    {
        if (localPlayer == null) return;

        try
        {
            Vector3 p = localPlayer.position;

            // Protocol: id|x|y|z|message
            string payload = $"{clientId}|{p.x:F3}|{p.y:F3}|{p.z:F3}|{chatMessage}";
            byte[] data = Encoding.UTF8.GetBytes(payload);

            sender.Send(data, data.Length, broadcastEndPoint);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[UDP] Send error: " + e.Message);
        }
    }

    // ---------- Internal: receiving loop (background) ----------

    private async void StartReceiveLoop()
    {
        await Task.Yield(); // detach from Start

        while (true)
        {
            try
            {
                UdpReceiveResult result = await receiver.ReceiveAsync();
                string text = Encoding.UTF8.GetString(result.Buffer);

                string[] parts = text.Split('|');
                if (parts.Length < 5)
                    continue;

                string id = parts[0];
                if (id == clientId)
                    continue; // ignore our own packets

                if (!float.TryParse(parts[1], out float x)) continue;
                if (!float.TryParse(parts[2], out float y)) continue;
                if (!float.TryParse(parts[3], out float z)) continue;

                string message = string.Join("|", parts, 4, parts.Length - 4).Trim();

                var state = new RemoteState
                {
                    id = id,
                    position = new Vector3(x, y, z),
                    message = message
                };

                lock (pendingLock)
                {
                    pendingStates.Add(state);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[UDP] Receive error: " + e.Message);
                await Task.Delay(100);
            }
        }
    }

    // ---------- Internal: apply received data on main thread ----------

    private void ApplyRemoteStates()
    {
        List<RemoteState> snapshot;

        lock (pendingLock)
        {
            if (pendingStates.Count == 0) return;
            snapshot = new List<RemoteState>(pendingStates);
            pendingStates.Clear();
        }

        foreach (var s in snapshot)
        {
            // 1. Find or create avatar for this id
            if (!remoteAvatars.TryGetValue(s.id, out AvatarIdentity identity) || identity == null)
            {
                GameObject go = Instantiate(remoteAvatarPrefab);
                go.name = "Remote_" + s.id;

                identity = go.GetComponent<AvatarIdentity>();
                if (identity == null)
                    identity = go.AddComponent<AvatarIdentity>();

                identity.Id = s.id;
                remoteAvatars[s.id] = identity;
            }

            // 2. Update position (simple lerp for smoothness)
            Transform avatarTransform = identity.transform;
            avatarTransform.position = Vector3.Lerp(
                avatarTransform.position,
                s.position,
                0.5f
            );

            // 3. If there is a chat message, raise event for listeners
            if (!string.IsNullOrEmpty(s.message))
            {
                OnChatReceived?.Invoke(s.id, s.message);
            }
        }
    }
}
