using GameJam.Multiplayer;
using GameJam.Web;
using Unity.Netcode;
using UnityEngine;

namespace GameJam.Party
{
    /// <summary>
    /// Zero-asset starter overlay UI (ASCII/English so Unity WebGL built-in font renders crisply without a CJK font asset).
    /// Replace with your custom uGUI / UI Toolkit screens once your game art is ready.
    /// </summary>
    public class PartyStarterUI : MonoBehaviour
    {
        private string joinCodeInput = string.Empty;
        private int selectedPlayerCount = 8;

        private void OnGUI()
        {
            PartyNetworkSession session = PartyNetworkSession.Instance;
            if (session == null) return;

            bool isConnected = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

            GUILayout.BeginArea(new Rect(16, 16, 360, 500), GUI.skin.box);
            GUILayout.Label("<b>GameJam15 Party Framework (6-8P + Bots)</b>");
            GUILayout.Space(6);

            GUILayout.Label($"Status: {session.StatusMessage}");
            GUILayout.Space(8);

            if (!isConnected)
            {
                DrawDisconnectedMenu(session);
            }
            else
            {
                DrawConnectedMenu(session, isHost);
            }

            GUILayout.EndArea();
        }

        private void DrawDisconnectedMenu(PartyNetworkSession session)
        {
            GUI.enabled = !session.IsBusy;

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Target Players: {selectedPlayerCount}", GUILayout.Width(130));
            if (GUILayout.Button("6P")) selectedPlayerCount = 6;
            if (GUILayout.Button("7P")) selectedPlayerCount = 7;
            if (GUILayout.Button("8P")) selectedPlayerCount = 8;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            if (GUILayout.Button("1. Instant Solo Play (1 Human + AI Bots)", GUILayout.Height(36)))
            {
                if (session.StartSoloWithBots() && PartyLobbyManager.Instance != null)
                {
                    PartyLobbyManager.Instance.SetTargetParticipantCount(selectedPlayerCount);
                    PartyLobbyManager.Instance.FillBotsAndStartMatch();
                }
            }

            GUILayout.Space(6);

            if (GUILayout.Button("2. Create Online Room (Unity Relay)", GUILayout.Height(34)))
            {
                _ = session.CreateRelayRoomAsync();
            }

            GUILayout.Space(10);
            GUILayout.Label("3. Join Online Room by Code:");
            GUILayout.BeginHorizontal();
            joinCodeInput = GUILayout.TextField(joinCodeInput, 12, GUILayout.Height(28));
            if (GUILayout.Button("Join", GUILayout.Width(80), GUILayout.Height(28)))
            {
                _ = session.JoinRelayRoomAsync(joinCodeInput);
            }
            GUILayout.EndHorizontal();

            GUI.enabled = true;
        }

        private void DrawConnectedMenu(PartyNetworkSession session, bool isHost)
        {
            if (!string.IsNullOrEmpty(session.CurrentJoinCode))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Join Code: <b>{session.CurrentJoinCode}</b>", GUILayout.Height(26));
                if (GUILayout.Button("Copy Code", GUILayout.Width(96), GUILayout.Height(26)))
                {
                    WebGLBridge.CopyToClipboard(session.CurrentJoinCode);
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }

            PartyLobbyManager lobby = PartyLobbyManager.Instance;
            if (lobby != null && lobby.IsSpawned)
            {
                GUILayout.Label($"Phase: {lobby.MatchPhase.Value} | Slots: {lobby.Slots.Count}/{selectedPlayerCount}");
                GUILayout.Space(4);

                for (int i = 0; i < lobby.Slots.Count; i++)
                {
                    PartySlotData slot = lobby.Slots[i];
                    string tag = slot.IsBot ? "[BOT]" : "[HUMAN]";
                    GUILayout.Label($"  #{slot.SlotIndex + 1} {tag} {slot.DisplayName}");
                }

                GUILayout.Space(8);

                if (isHost)
                {
                    if (lobby.MatchPhase.Value == PartyMatchPhase.Lobby)
                    {
                        if (GUILayout.Button($"Fill Bots to {selectedPlayerCount}P & Start", GUILayout.Height(36)))
                        {
                            lobby.SetTargetParticipantCount(selectedPlayerCount);
                            lobby.FillBotsAndStartMatch();
                        }
                    }
                    else
                    {
                        GUILayout.Label("Controls: WASD / Arrows to Move, Space to Hop");
                        if (GUILayout.Button("Return to Lobby", GUILayout.Height(32)))
                        {
                            lobby.ReturnToLobby();
                        }
                    }
                }
                else
                {
                    GUILayout.Label(lobby.MatchPhase.Value == PartyMatchPhase.Lobby
                        ? "Waiting for Host to start..."
                        : "Controls: WASD / Arrows to Move, Space to Hop");
                }
            }

            GUILayout.Space(8);
            if (GUILayout.Button("Disconnect", GUILayout.Height(28)))
            {
                session.Disconnect();
            }
        }
    }
}
