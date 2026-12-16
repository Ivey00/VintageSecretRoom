using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class PaintingSlot : MonoBehaviour
    {
        public LostMasterpiecePuzzle puzzle;
        public string expectedItemId;
        public int index;
        public Transform placedVisual;
        public bool IsPlaced=>puzzle.inventory.IsPlaced(expectedItemId);
    }
}
