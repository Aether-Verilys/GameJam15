using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameJam.Party
{
    /// <summary>
    /// Shared character controller for both Human players and AI Bots.
    /// Server-authoritative movement so bots and humans share 100% of gameplay logic.
    /// Subclass or extend HandleAction/HandleJump for your GameJam mini-game mechanics.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class PartyPlayerController : NetworkBehaviour
    {
        public static readonly Color[] Palette =
        {
            new Color(0.95f, 0.32f, 0.32f), // Red
            new Color(0.27f, 0.59f, 0.98f), // Blue
            new Color(0.25f, 0.82f, 0.48f), // Green
            new Color(0.98f, 0.78f, 0.22f), // Yellow
            new Color(0.76f, 0.38f, 0.96f), // Purple
            new Color(0.99f, 0.55f, 0.20f), // Orange
            new Color(0.20f, 0.84f, 0.86f), // Cyan
            new Color(0.96f, 0.45f, 0.74f), // Pink
        };

        [Header("Movement (Starter Arena)")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float arenaHalfExtent = 9f;

        [Header("Synced Identity")]
        public NetworkVariable<int> SlotIndex = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> IsBot = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> ColorIndex = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<FixedString32Bytes> DisplayName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Renderer cachedRenderer;
        private Vector2 serverMoveInput;
        private float botDecisionTimer;
        private Vector2 botMoveDir;

        private void Awake()
        {
            cachedRenderer = GetComponentInChildren<Renderer>();
        }

        public override void OnNetworkSpawn()
        {
            ColorIndex.OnValueChanged += (_, idx) => ApplyColor(idx);
            ApplyColor(ColorIndex.Value);

            if (IsServer && IsBot.Value)
            {
                PickNextBotDirection();
            }
        }

        public void InitializeOnServer(int slotIndex, bool isBot, int colorIndex, string displayName)
        {
            if (!IsServer) return;
            SlotIndex.Value = slotIndex;
            IsBot.Value = isBot;
            ColorIndex.Value = colorIndex;
            DisplayName.Value = new FixedString32Bytes(displayName);
        }

        private void Update()
        {
            if (!IsSpawned) return;

            // Human local owner samples keyboard and sends input to Server
            if (!IsBot.Value && IsOwner)
            {
                Vector2 move = ReadKeyboardMove();
                bool action = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
                SubmitMoveInputRpc(move, action);
            }

            // Server simulates both humans and bots uniformly
            if (IsServer)
            {
                Vector2 moveDir = IsBot.Value ? UpdateBotMovement(Time.deltaTime) : serverMoveInput;
                ApplyServerMovement(moveDir, Time.deltaTime);
            }
        }

        private Vector2 ReadKeyboardMove()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            Vector2 dir = new Vector2(x, y);
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        [Rpc(SendTo.Server)]
        private void SubmitMoveInputRpc(Vector2 move, bool actionPressed)
        {
            serverMoveInput = Vector2.ClampMagnitude(move, 1f);
            if (actionPressed)
            {
                OnPrimaryActionServer();
            }
        }

        /// <summary>
        /// Override or extend this method to implement your party mini-game action (dash, push, attack, etc.).
        /// </summary>
        protected virtual void OnPrimaryActionServer()
        {
            // Starter feedback: small hop impulse on action press
            transform.position += Vector3.up * 0.35f;
        }

        private Vector2 UpdateBotMovement(float dt)
        {
            botDecisionTimer -= dt;
            if (botDecisionTimer <= 0f)
            {
                PickNextBotDirection();
            }

            // Gently steer bots back toward center if near arena edge
            Vector3 pos = transform.position;
            if (Mathf.Abs(pos.x) > arenaHalfExtent * 0.8f || Mathf.Abs(pos.z) > arenaHalfExtent * 0.8f)
            {
                Vector2 toCenter = new Vector2(-pos.x, -pos.z).normalized;
                botMoveDir = Vector2.Lerp(botMoveDir, toCenter, dt * 3f).normalized;
            }

            return botMoveDir;
        }

        private void PickNextBotDirection()
        {
            botDecisionTimer = Random.Range(0.7f, 2.0f);
            float angle = Random.Range(0f, Mathf.PI * 2f);
            botMoveDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private void ApplyServerMovement(Vector2 moveDir, float dt)
        {
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + moveDir.x * moveSpeed * dt, -arenaHalfExtent, arenaHalfExtent);
            pos.z = Mathf.Clamp(pos.z + moveDir.y * moveSpeed * dt, -arenaHalfExtent, arenaHalfExtent);
            pos.y = Mathf.MoveTowards(pos.y, 1f, dt * 3.5f);
            transform.position = pos;

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(new Vector3(moveDir.x, 0f, moveDir.y), Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 10f);
            }
        }

        private void ApplyColor(int idx)
        {
            if (cachedRenderer == null) return;
            Color c = Palette[Mathf.Abs(idx) % Palette.Length];
            Material mat = cachedRenderer.material;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", c);
            }
            mat.color = c;
        }
    }
}
