using UnityEngine;

namespace VintageSecretRoom
{
    public sealed class SecretLetter : Interactable
    {
        public override string Prompt => "Press E to examine the letter";
        public override void Interact(GameplaySession session) { session.OpenLetter(); }
    }
}
