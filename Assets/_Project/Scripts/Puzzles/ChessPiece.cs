using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class ChessPiece : MonoBehaviour
    {
        public ChessboardPuzzle puzzle;
        public Vector2Int square;
        public bool movable;
        public string pieceName;
        public IEnumerator MoveTo(Vector3 destination)
        {
            Vector3 start = transform.position;
            const float duration = .68f;
            for (float elapsed = 0; elapsed < duration; elapsed += GameplayClock.Delta)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                var position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0, 1, t));
                position.y += Mathf.Sin(t * Mathf.PI) * .045f;
                transform.position = position;
                yield return null;
            }
            transform.position = destination;
        }
    }
}
