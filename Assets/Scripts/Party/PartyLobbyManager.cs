using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace GameJam.Party
{
    public enum PartyMatchPhase
    {
        Lobby,
        Playing,
        RoundOver
    }

    /// <summary>
    /// Manages 6-8 player seats, automatic AI bot filling, and spawning/despawning party participants.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class PartyLobbyManager : NetworkBehaviour
    {
        public static PartyLobbyManager Instance { get; private set; }

        [Header("Party Configuration")]
        [Range(2, 8)] [SerializeField] private int targetParticipantCount = 8;
        [SerializeField] private float spawnRadius = 5.5f;
        [SerializeField] private PartyPlayerController playerPrefab;

        public NetworkVariable<PartyMatchPhase> MatchPhase = new(
            PartyMatchPhase.Lobby,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkList<PartySlotData> Slots { get; private set; }
        public int TargetParticipantCount => targetParticipantCount;

        private readonly List<NetworkObject> spawnedParticipants = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Slots = new NetworkList<PartySlotData>();
        }

        public override void OnDestroy()
        {
            Slots?.Dispose();
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;

            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

            // Register already-connected clients (including Host itself)
            Slots.Clear();
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                AddHumanSlot(clientId);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            }

            spawnedParticipants.Clear();
        }

        public void SetPlayerPrefab(PartyPlayerController prefab)
        {
            playerPrefab = prefab;
        }

        public void SetTargetParticipantCount(int count)
        {
            targetParticipantCount = Mathf.Clamp(count, 2, 8);
        }

        /// <summary>
        /// Host-only: fills empty seats up to targetParticipantCount (6-8) with AI bots and spawns everyone.
        /// </summary>
        public void FillBotsAndStartMatch()
        {
            if (!IsServer) return;

            RemoveBotSlots();

            int botNumber = 1;
            while (Slots.Count < targetParticipantCount)
            {
                int slotIdx = Slots.Count;
                Slots.Add(new PartySlotData
                {
                    SlotIndex = slotIdx,
                    ClientId = ulong.MaxValue,
                    DisplayName = new FixedString32Bytes($"Bot {botNumber++}"),
                    IsBot = true,
                    IsReady = true,
                    ColorIndex = slotIdx,
                    Score = 0
                });
            }

            SpawnAllParticipants();
            MatchPhase.Value = PartyMatchPhase.Playing;
        }

        /// <summary>
        /// Host-only: despawns arena characters and returns everyone to the Lobby.
        /// </summary>
        public void ReturnToLobby()
        {
            if (!IsServer) return;

            DespawnAllParticipants();
            RemoveBotSlots();
            MatchPhase.Value = PartyMatchPhase.Lobby;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsServer) return;
            AddHumanSlot(clientId);
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (!IsServer) return;

            for (int i = Slots.Count - 1; i >= 0; i--)
            {
                if (!Slots[i].IsBot && Slots[i].ClientId == clientId)
                {
                    if (MatchPhase.Value == PartyMatchPhase.Playing)
                    {
                        // Convert disconnected player into a Bot so the match keeps running smoothly
                        PartySlotData slot = Slots[i];
                        slot.IsBot = true;
                        slot.ClientId = ulong.MaxValue;
                        slot.DisplayName = new FixedString32Bytes($"Bot (P{slot.SlotIndex + 1})");
                        Slots[i] = slot;
                    }
                    else
                    {
                        Slots.RemoveAt(i);
                    }
                    break;
                }
            }
        }

        private void AddHumanSlot(ulong clientId)
        {
            for (int i = 0; i < Slots.Count; i++)
            {
                if (!Slots[i].IsBot && Slots[i].ClientId == clientId)
                {
                    return;
                }
            }

            if (Slots.Count >= targetParticipantCount) return;

            int slotIdx = Slots.Count;
            string label = clientId == NetworkManager.ServerClientId ? "Host P1" : $"Player P{slotIdx + 1}";
            Slots.Add(new PartySlotData
            {
                SlotIndex = slotIdx,
                ClientId = clientId,
                DisplayName = new FixedString32Bytes(label),
                IsBot = false,
                IsReady = true,
                ColorIndex = slotIdx,
                Score = 0
            });
        }

        private void RemoveBotSlots()
        {
            for (int i = Slots.Count - 1; i >= 0; i--)
            {
                if (Slots[i].IsBot)
                {
                    Slots.RemoveAt(i);
                }
            }
        }

        private void SpawnAllParticipants()
        {
            DespawnAllParticipants();

            if (playerPrefab == null)
            {
                Debug.LogError("[PartyLobbyManager] playerPrefab is not assigned! Run GameJam -> Setup Party Framework Scene.");
                return;
            }

            int total = Slots.Count;
            for (int i = 0; i < total; i++)
            {
                PartySlotData slot = Slots[i];
                float angle = (Mathf.PI * 2f * i) / Mathf.Max(1, total);
                Vector3 spawnPos = new Vector3(Mathf.Cos(angle) * spawnRadius, 1f, Mathf.Sin(angle) * spawnRadius);

                PartyPlayerController instance = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
                NetworkObject netObj = instance.GetComponent<NetworkObject>();

                if (slot.IsBot)
                {
                    netObj.Spawn(destroyWithScene: true);
                }
                else
                {
                    netObj.SpawnWithOwnership(slot.ClientId, destroyWithScene: true);
                }

                instance.InitializeOnServer(slot.SlotIndex, slot.IsBot, slot.ColorIndex, slot.DisplayName.ToString());
                spawnedParticipants.Add(netObj);
            }
        }

        private void DespawnAllParticipants()
        {
            for (int i = 0; i < spawnedParticipants.Count; i++)
            {
                if (spawnedParticipants[i] != null && spawnedParticipants[i].IsSpawned)
                {
                    spawnedParticipants[i].Despawn(destroy: true);
                }
            }
            spawnedParticipants.Clear();
        }
    }
}
