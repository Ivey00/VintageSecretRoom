using UnityEngine;
namespace VintageSecretRoom
{
    public static class ChessMoveValidator
    {
        public static bool Inside(Vector2Int p) => p.x >= 0 && p.x < 8 && p.y >= 0 && p.y < 8;
        public static bool IsKnightMove(Vector2Int from, Vector2Int to)
        {
            int x = Mathf.Abs(to.x - from.x), y = Mathf.Abs(to.y - from.y);
            return Inside(from) && Inside(to) && (x == 1 && y == 2 || x == 2 && y == 1);
        }
        // This authored challenge additionally requires a shield next to the king.
        // E4 also blocks an actual rook; the parchment explicitly states the extra rule.
        public static bool IsSolution(Vector2Int from, Vector2Int to) => from == new Vector2Int(2, 2) && to == new Vector2Int(4, 1);
        public static string Coordinate(Vector2Int square) => Inside(square) ? ((char)('A' + square.x)).ToString() + (square.y + 1) : "Outside board";
    }
}
