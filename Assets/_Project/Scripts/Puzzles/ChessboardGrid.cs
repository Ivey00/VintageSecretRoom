using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class ChessboardGrid : MonoBehaviour
    {
        public float squareSize = .0658f;
        public ChessSquare[] squares;
        public Vector3 Position(Vector2Int p) => transform.TransformPoint(new Vector3(p.x * squareSize, 0, p.y * squareSize));
        public void Highlight(bool selected, Vector2Int from)
        {
            foreach (var square in squares)
                square.indicator.SetActive(selected && (square.coordinate == from || ChessMoveValidator.IsKnightMove(from, square.coordinate)));
        }
    }
}
