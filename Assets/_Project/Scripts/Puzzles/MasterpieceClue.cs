using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class MasterpieceClue : Interactable
    {
        public override string Prompt=>"Press E to read the restoration note";
        public override void Interact(GameplaySession session){session.OpenMasterpieceClue();}
    }
}
