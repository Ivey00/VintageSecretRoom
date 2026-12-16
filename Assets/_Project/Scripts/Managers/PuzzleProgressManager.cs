using System;
using System.Collections.Generic;
using UnityEngine;

namespace VintageSecretRoom
{
    public sealed class PuzzleProgressManager : MonoBehaviour
    {
        readonly Dictionary<string, int> digits = new Dictionary<string, int>();
        public event Action<string, int> PuzzleCompleted;
        public int SolvedCount => digits.Count;
        public bool IsSolved(string id) => digits.ContainsKey(id);
        public bool TryGetDigit(string id, out int digit) => digits.TryGetValue(id, out digit);
        public bool Complete(string id, int digit)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Puzzle identifier is required.", nameof(id));
            if (digit < 0 || digit > 9) throw new ArgumentOutOfRangeException(nameof(digit));
            if (GameManager.Active != null && GameManager.Active.IsTerminal) return false;
            if (digits.ContainsKey(id)) return false;
            digits.Add(id, digit);
            PuzzleCompleted?.Invoke(id, digit);
            return true;
        }
    }
}
