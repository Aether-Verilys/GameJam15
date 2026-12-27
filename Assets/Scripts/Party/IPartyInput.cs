using UnityEngine;

namespace GameJam.Party
{
    /// <summary>
    /// Unified input payload for both human players and AI bots.
    /// Extend this struct when adding new mini-game actions (dash, grab, throw, etc.).
    /// </summary>
    public struct PartyInputState
    {
        public Vector2 Move;
        public bool ActionPressed;
        public bool JumpPressed;
    }

    public interface IPartyInputSource
    {
        PartyInputState SampleInput(Transform self, float deltaTime);
    }
}
