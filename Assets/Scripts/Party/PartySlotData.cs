using System;
using Unity.Collections;
using Unity.Netcode;

namespace GameJam.Party
{
    /// <summary>
    /// Network-synced metadata for one seat in a 6-8 player party match (human or bot).
    /// </summary>
    public struct PartySlotData : INetworkSerializable, IEquatable<PartySlotData>
    {
        public int SlotIndex;
        public ulong ClientId;
        public FixedString32Bytes DisplayName;
        public bool IsBot;
        public bool IsReady;
        public int ColorIndex;
        public int Score;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref SlotIndex);
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref DisplayName);
            serializer.SerializeValue(ref IsBot);
            serializer.SerializeValue(ref IsReady);
            serializer.SerializeValue(ref ColorIndex);
            serializer.SerializeValue(ref Score);
        }

        public bool Equals(PartySlotData other)
        {
            return SlotIndex == other.SlotIndex
                && ClientId == other.ClientId
                && DisplayName.Equals(other.DisplayName)
                && IsBot == other.IsBot
                && IsReady == other.IsReady
                && ColorIndex == other.ColorIndex
                && Score == other.Score;
        }
    }
}
