using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace VintageSecretRoom
{
    // One allocation of a timeline per line. Playback only changes TMP visibility/page.
    public sealed class AudioTimedTypewriter
    {
        static readonly Regex EmotionTags = new Regex(@"\[[^\]]*\]");
        float[] revealAt = Array.Empty<float>();
        TMP_Text text;
        int visible = -1, page = -1;
        string[] segments;
        float[] segmentStarts;
        float segmentDuration;
        int segment;
        public int SegmentCount => segments == null ? 1 : segments.Length;
        public int CurrentSegment => segment + 1;
        public float AudioSeconds { get; private set; }
        public int CharacterCount => revealAt.Length;
        public int VisibleCharacters => Mathf.Max(0, visible);
        public int CurrentPage => Mathf.Max(1, page);
        public int PageCount => text == null ? 0 : text.textInfo.pageCount;
        public static string Clean(string value) => string.IsNullOrEmpty(value) ? "" : EmotionTags.Replace(value, "").Trim();

        public void Prepare(TMP_Text target, string caption, float duration, NarratorEntry data)
        {
            string clean = Clean(caption);
            // Original paragraph boundaries are sentence-based caption segments. Short lines remain intact.
            segments = clean.Contains("\n\n") ? Regex.Split(clean, @"\n\s*\n") : null;
            if (segments == null && clean.Length > 220)
                segments = Regex.Split(clean, @"(?<=[.!?])\s+(?=[A-Z])");
            // Explicit character anchors refer to the whole transcript and take precedence.
            if (data != null && data.revealCues != null && data.revealCues.Length > 0) segments = null;
            segment = 0; AudioSeconds = 0;
            if (segments == null || segments.Length < 2) { segments = null; PrepareText(target, clean, duration, data); return; }
            segmentDuration = duration;
            segmentStarts = new float[segments.Length + 1];
            float total = 0;
            for (int i = 0; i < segments.Length; i++)
            {
                // Character-weighted durations include punctuation pauses, without word timestamp claims.
                foreach (char c in segments[i]) total += Weight(c);
                segmentStarts[i + 1] = total;
            }
            for (int i = 1; i < segmentStarts.Length; i++) segmentStarts[i] = duration * segmentStarts[i] / Mathf.Max(1, total);
            PrepareText(target, segments[0], segmentStarts[1], null);
        }
        static float Weight(char c) => char.IsWhiteSpace(c) ? .35f : c == ',' ? 2.8f : c == ';' || c == ':' || c == '\u2014' ? 3.4f : c == '.' || c == '!' || c == '?' || c == '\u2026' ? 5 : 1;
        void PrepareText(TMP_Text target, string caption, float duration, NarratorEntry data)
        {
            text = target; text.text = Clean(caption); text.maxVisibleCharacters = int.MaxValue; text.pageToDisplay = 1;
            text.ForceMeshUpdate(true); int count = text.textInfo.characterCount;
            revealAt = new float[count]; visible = page = -1;
            float sum = 0, pause = 0;
            for (int i = 0; i < count; i++)
            {
                char c = text.textInfo.characterInfo[i].character;
                sum += pause + (char.IsWhiteSpace(c) ? .35f : 1);
                revealAt[i] = sum;
                pause = c == ',' ? 1.8f : c == ';' || c == ':' || c == '—' ? 2.4f : c == '.' || c == '!' || c == '?' || c == '…' ? 4 : 0;
            }
            if (count == 0) { Apply(0); return; }
            float start = Mathf.Clamp(data == null ? 0 : data.textStartOffset, 0, Mathf.Max(0, duration - .1f));
            float fraction = data != null && data.textEndFraction >= .5f ? data.textEndFraction : .94f;
            float end = Mathf.Max(start + .1f, duration * Mathf.Clamp(fraction, .5f, 1));
            var cues = data == null ? null : data.revealCues;
            bool valid = cues != null && cues.Length > 0; float previousTime = start; int previousCount = 0;
            if (valid) foreach (var cue in cues)
            {
                if (cue == null || cue.audioSeconds < previousTime || cue.audioSeconds > duration || cue.visibleCharacters < previousCount || cue.visibleCharacters > count) { valid = false; break; }
                previousTime = cue.audioSeconds; previousCount = cue.visibleCharacters;
            }
            // Convert cumulative punctuation weights into audio-time thresholds, including optional anchors.
            int from = 0; float fromTime = start, fromWeight = 0;
            if (valid) foreach (var cue in cues)
            {
                if (cue.visibleCharacters == from) { fromTime = cue.audioSeconds; continue; }
                int last = cue.visibleCharacters - 1; float toWeight = revealAt[last];
                ConvertRange(from, last, fromWeight, toWeight, fromTime, cue.audioSeconds);
                from = last + 1; fromWeight = toWeight; fromTime = cue.audioSeconds;
            }
            if (from < count) ConvertRange(from, count - 1, fromWeight, sum, fromTime, Mathf.Max(fromTime, end));
            Apply(0);
        }
        void ConvertRange(int from, int last, float fromWeight, float toWeight, float fromTime, float toTime)
        {
            float span = Mathf.Max(.0001f, toWeight - fromWeight);
            for (int i = from; i <= last; i++) revealAt[i] = Mathf.Lerp(fromTime, toTime, (revealAt[i] - fromWeight) / span);
        }
        public void Seek(float audioSeconds)
        {
            AudioSeconds = audioSeconds;
            if (segments != null)
            {
                int next = 0;
                while (next + 1 < segments.Length && audioSeconds >= segmentStarts[next + 1]) next++;
                if (next != segment)
                {
                    segment = next;
                    PrepareText(text, segments[segment], segmentStarts[segment + 1] - segmentStarts[segment], null);
                }
                audioSeconds -= segmentStarts[segment];
            }
            int lo = 0, hi = revealAt.Length;
            while (lo < hi) { int mid = (lo + hi) / 2; if (revealAt[mid] <= audioSeconds) lo = mid + 1; else hi = mid; }
            Apply(lo);
        }
        public void Complete()
        {
            if (segments != null && segment != segments.Length - 1) Seek(segmentDuration);
            Apply(revealAt.Length);
        }
        public void ShowCharacters(int count) => Apply(Mathf.Clamp(count, 0, revealAt.Length));
        void Apply(int count)
        {
            if (text == null) return;
            int nextPage = 1;
            if (text.textInfo.pageCount > 1 && count > 0)
            {
                int character = Mathf.Min(count - 1, text.textInfo.characterCount - 1);
                for (int i = 0; i < text.textInfo.pageCount; i++) if (character <= text.textInfo.pageInfo[i].lastCharacterIndex) { nextPage = i + 1; break; }
            }
            if (page != nextPage) { page = nextPage; text.pageToDisplay = page; }
            if (visible != count) { visible = count; text.maxVisibleCharacters = count; }
        }
    }
}
