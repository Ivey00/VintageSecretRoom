using UnityEngine;

namespace VintageSecretRoom
{
    public abstract class Interactable : MonoBehaviour
    {
        [Min(.2f)] public float interactionDistance = 2.4f;
        public abstract string Prompt { get; }
        public abstract void Interact(GameplaySession session);
    }
}
