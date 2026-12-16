using System;
using UnityEngine;
namespace VintageSecretRoom
{
    public enum NarratorTone { Mysterious, Encouraging, Enthusiastic, Ironic, Urgent, Dramatic, Calm, Sarcastic }
    [Flags] public enum NarratorCondition { Any = 0, UnsolvedPuzzle = 1, MissingKey = 2, HasKey = 4, MissingMagnifier = 8, HasMagnifier = 16, MissingFragments = 32, AllFragments = 64, ClueUnread = 128, ClueRead = 256 }
    [Serializable]
    public sealed class NarratorRevealCue
    {
        [Min(0)] public float audioSeconds;
        [Min(0)] public int visibleCharacters;
    }
    [Serializable]
    public sealed class NarratorEntry
    {
        public string eventId;
        public AudioClip clip;
        [TextArea(2, 5)] public string subtitle;
        [Tooltip("Check only after comparing this editable text with the actual recording.")] public bool subtitleVerified;
        public NarratorTone tone;
        public int priority = 20;
        [Min(0)] public float cooldown = 45;
        public string puzzleId;
        public NarratorCondition conditions;
        public bool once;
        [Min(0)] public float maximumQueueAge = 30;
        [Tooltip("Optional character/word timing anchors, in ascending audio time and visible TMP character count.")]
        public NarratorRevealCue[] revealCues = Array.Empty<NarratorRevealCue>();
        [Min(0)] public float textStartOffset;
        [Range(.5f, 1)] public float textEndFraction = .94f;
    }
    [CreateAssetMenu(menuName = "Vintage Secret Room/Narrator Voice Library")]
    public sealed class NarratorVoiceLibrary : ScriptableObject { public int keeperIntegrationVersion; public NarratorEntry[] entries = Array.Empty<NarratorEntry>(); }
    public static class NarratorEventIds
    {
        public static readonly string[] Expected = {
            "INTRO_01","INTRO_02","SOLVED_01","SOLVED_02","SOLVED_03","SOLVED_04","SOLVED_05",
            "HINT_01_A","HINT_01_B","HINT_02_A","HINT_02_B","HINT_03_A","HINT_03_B","HINT_04_A","HINT_04_B","HINT_05_A","HINT_05_B",
            "WRONG_01","WRONG_02","WRONG_03","IDLE_01","IDLE_02","TIME_05MIN","TIME_02MIN","TIME_01MIN","TIME_30SEC","TIME_10SEC",
            "ALL_PUZZLES_SOLVED","PADLOCK_WRONG","PADLOCK_UNLOCKED","VICTORY_01","GAMEOVER_01"
        };
    }
}
