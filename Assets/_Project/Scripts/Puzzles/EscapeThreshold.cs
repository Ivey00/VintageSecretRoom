using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class EscapeThreshold : MonoBehaviour
    {
        public EscapeDoorController door;
        public bool TryCross(Component actor) => actor != null && actor.GetComponentInParent<VintageFirstPersonController>() != null && door.IsOpen && door.padlock.IsUnlocked && door.game.BeginEscape(door);
        void OnTriggerEnter(Collider other) => TryCross(other);
    }
}
