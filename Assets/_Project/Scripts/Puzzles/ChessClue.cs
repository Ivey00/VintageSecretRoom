using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class ChessClue : Interactable
    {
        public override string Prompt => "Press E to read the chess parchment";
        public override void Interact(GameplaySession session) { session.OpenChessClue(); }
    }
}
