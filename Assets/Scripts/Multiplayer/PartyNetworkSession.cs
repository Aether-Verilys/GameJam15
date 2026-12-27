using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace GameJam.Multiplayer
{
    public enum SessionMode
    {
        None,
        SoloOfflineHost,
        RelayHost,
        RelayClient
    }

    /// <summary>
    /// Handles Unity Services auth, WebSocket Relay hosting/joining (for WebGL),
    /// and instant offline Solo+Bots hosting for zero-friction GameJam playtesting.
    /// </summary>
    public class PartyNetworkSession : MonoBehaviour
    {
        public static PartyNetworkSession Instance { get; private set; }

        [Header("Room Settings")]
        [Range(2, 8)] [SerializeField] private int maxPlayers = 8;

        public SessionMode CurrentMode { get; private set; } = SessionMode.None;
        public string CurrentJoinCode { get; private set; } = string.Empty;
        public string StatusMessage { get; private set; } = "Ready: Play Solo+Bots or join with a Relay room code";
        public bool IsBusy { get; private set; }
        public int MaxPlayers => maxPlayers;

        public event Action<string> OnStatusChanged;
        public event Action<string> OnJoinCodeChanged;

        private bool servicesInitialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            }
        }

        private void OnDisable()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            }
        }

        /// <summary>
        /// Starts a local Host with zero internet / Unity Cloud dependency.
        /// Ideal for judges or solo players who want to play immediately with 5-7 AI bots.
        /// </summary>
        public bool StartSoloWithBots()
        {
            if (IsBusy) return false;
            ShutdownIfRunning();

            UnityTransport transport = GetTransport();
            if (transport == null) return false;

            transport.UseWebSockets = false;
            transport.SetConnectionData("127.0.0.1", 7777);

            CurrentMode = SessionMode.SoloOfflineHost;
            SetJoinCode(string.Empty);

            bool ok = NetworkManager.Singleton.StartHost();
            SetStatus(ok ? "Solo mode active (Host + AI Bots)" : "Failed to start local Host");
            return ok;
        }

        /// <summary>
        /// Creates a free Unity Relay room over Secure WebSockets (wss) so WebGL & Editor players can connect.
        /// </summary>
        public async Task<string> CreateRelayRoomAsync()
        {
            if (IsBusy) return null;
            IsBusy = true;
            ShutdownIfRunning();

            try
            {
                SetStatus("Connecting to Unity Relay...");
                await EnsureServicesSignedInAsync();

                // Relay maxConnections excludes the host itself.
                int maxConnections = Mathf.Max(1, maxPlayers - 1);
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                UnityTransport transport = GetTransport();
                if (transport == null) return null;

                // Always use "wss" + UseWebSockets so WebGL clients & Editor hosts can cross-play.
                transport.UseWebSockets = true;
                transport.SetRelayServerData(new RelayServerData(allocation, "wss"));

                if (!NetworkManager.Singleton.StartHost())
                {
                    SetStatus("启动 Relay Host 失败");
                    return null;
                }

                CurrentMode = SessionMode.RelayHost;
                SetJoinCode(joinCode);
                SetStatus($"Room created! Join Code: {joinCode}");
                return joinCode;
            }
            catch (Exception ex)
            {
                CurrentMode = SessionMode.None;
                SetJoinCode(string.Empty);
                SetStatus($"Relay error (link Unity Cloud & enable Relay): {ex.Message}");
                Debug.LogError($"[PartyNetworkSession] CreateRelayRoomAsync failed: {ex}");
                return null;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Joins an existing Unity Relay room by its 6-character join code over Secure WebSockets (wss).
        /// </summary>
        public async Task<bool> JoinRelayRoomAsync(string joinCode)
        {
            if (IsBusy) return false;
            string cleaned = (joinCode ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cleaned))
            {
                SetStatus("请输入房间码");
                return false;
            }

            IsBusy = true;
            ShutdownIfRunning();

            try
            {
                SetStatus($"Joining room {cleaned}...");
                await EnsureServicesSignedInAsync();

                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(cleaned);

                UnityTransport transport = GetTransport();
                if (transport == null) return false;

                transport.UseWebSockets = true;
                transport.SetRelayServerData(new RelayServerData(joinAllocation, "wss"));

                if (!NetworkManager.Singleton.StartClient())
                {
                    SetStatus("启动客户端失败");
                    return false;
                }

                CurrentMode = SessionMode.RelayClient;
                SetJoinCode(cleaned);
                SetStatus($"Joined room {cleaned}. Waiting for host...");
                return true;
            }
            catch (Exception ex)
            {
                CurrentMode = SessionMode.None;
                SetJoinCode(string.Empty);
                SetStatus($"Join failed: {ex.Message}");
                Debug.LogError($"[PartyNetworkSession] JoinRelayRoomAsync failed: {ex}");
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        public void Disconnect()
        {
            ShutdownIfRunning();
            CurrentMode = SessionMode.None;
            SetJoinCode(string.Empty);
            SetStatus("Disconnected. Back in Lobby.");
        }

        private async Task EnsureServicesSignedInAsync()
        {
            if (!servicesInitialized)
            {
                await UnityServices.InitializeAsync();
                servicesInitialized = true;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private UnityTransport GetTransport()
        {
            if (NetworkManager.Singleton == null)
            {
                SetStatus("场景中缺少 NetworkManager");
                Debug.LogError("[PartyNetworkSession] NetworkManager.Singleton is null.");
                return null;
            }

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport == null)
            {
                SetStatus("NetworkManager 缺少 UnityTransport 组件");
                Debug.LogError("[PartyNetworkSession] UnityTransport component is missing on NetworkManager.");
                return null;
            }

            return transport;
        }

        private void ShutdownIfRunning()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;

            // If we are a client and disconnected from Host, reset gracefully.
            if (!NetworkManager.Singleton.IsServer && clientId == NetworkManager.Singleton.LocalClientId)
            {
                CurrentMode = SessionMode.None;
                SetJoinCode(string.Empty);
                SetStatus("Disconnected from Host.");
            }
        }

        private void SetStatus(string msg)
        {
            StatusMessage = msg;
            OnStatusChanged?.Invoke(msg);
        }

        private void SetJoinCode(string code)
        {
            CurrentJoinCode = code;
            OnJoinCodeChanged?.Invoke(code);
        }
    }
}
