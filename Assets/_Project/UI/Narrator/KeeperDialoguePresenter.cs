using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VintageSecretRoom
{
    public sealed class KeeperDialoguePresenter : MonoBehaviour
    {
        public Sprite portrait;
        [Min(.05f)] public float fadeInSeconds = .3f, fadeOutSeconds = .35f;
        [Min(0)] public float completedHoldSeconds = .7f;
        public bool IsVisible => group != null && (group.alpha > .001f || speaking);
        public float ReservedTop => IsVisible ? compact ? 128 : 188 : 0;
        public int VisibleCharacters => writer.VisibleCharacters;
        public int CurrentPage => writer.CurrentPage;
        public int PageCount => writer.PageCount;
        public int CurrentSegment => writer.CurrentSegment;
        public int SegmentCount => writer.SegmentCount;
        public float Opacity => group == null ? 0 : group.alpha;
        public RectTransform Panel => panel;
        public TMP_Text DialogueText => body;
        public Image PortraitImage => picture;
        readonly AudioTimedTypewriter writer = new AudioTimedTypewriter();
        GameHUDController hud;
        NarratorManager narrator;
        NarratorEntry line;
        RectTransform panel, portraitFrame, portraitMotion, bodyRect, heading;
        CanvasGroup group, portraitFade;
        TMP_Text body;
        Image picture;
        string caption = "";
        bool speaking, compact, initialized;
        float hold, appearance, baseY;
        bool preview;
        float previewClock, previewDuration;

        public void Initialize(GameHUDController owner)
        {
            if (initialized) return; initialized = true; hud = owner; narrator = FindAnyObjectByType<NarratorManager>();
            panel = GameHUDController.Panel("Keeper cinematic dialogue", owner.transform, new Vector2(.5f, 0), new Vector2(0, 100), new Vector2(0, 176), new Color(.045f, .027f, .016f, .94f)).rectTransform;
            panel.anchorMin = new Vector2(.05f, 0); panel.anchorMax = new Vector2(.95f, 0);
            // Replaces the previous subtitle layer. No raycaster or input-blocking graphics.
            var layer = panel.gameObject.AddComponent<Canvas>(); layer.overrideSorting = true; layer.sortingOrder = 60;
            group = panel.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; group.interactable = false; group.blocksRaycasts = false;
            Border(panel, 1, GameHUDController.Gold);
            foreach (Vector2 corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var ornament = GameHUDController.Panel("Victorian corner diamond", panel, corner, new Vector2(corner.x == 0 ? 11 : -11, corner.y == 0 ? 11 : -11), new Vector2(5, 5), GameHUDController.Gold);
                ornament.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            portraitFrame = GameHUDController.Panel("Antique portrait frame", panel, new Vector2(0, .5f), new Vector2(94, 0), new Vector2(148, 148), GameHUDController.Gold).rectTransform;
            var inset = GameHUDController.Panel("Portrait ebony inset", portraitFrame, new Vector2(.5f, .5f), Vector2.zero, new Vector2(142, 142), new Color(.025f, .018f, .012f)).rectTransform;
            inset.anchorMin = Vector2.zero; inset.anchorMax = Vector2.one; inset.offsetMin = Vector2.one * 3; inset.offsetMax = Vector2.one * -3;
            portraitMotion = GameHUDController.Area("Keeper portrait reveal", inset, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero); GameHUDController.Stretch(portraitMotion);
            portraitFade = portraitMotion.gameObject.AddComponent<CanvasGroup>(); portraitFade.blocksRaycasts = false; portraitFade.interactable = false;
            var portraitRect = GameHUDController.Area("The Keeper portrait", portraitMotion, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero); GameHUDController.Stretch(portraitRect);
            picture = portraitRect.gameObject.AddComponent<Image>(); picture.sprite = portrait; picture.preserveAspect = true; picture.raycastTarget = false;
            heading = owner.Text("Keeper speaker", panel, "THE KEEPER", 22, GameHUDController.Gold, Vector2.zero, Vector2.zero, Vector2.zero, true).rectTransform;
            heading.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;
            body = owner.Text("Narrator subtitle", panel, "", 26, GameHUDController.Paper, Vector2.zero, Vector2.zero, Vector2.zero);
            bodyRect = body.rectTransform; body.alignment = TextAlignmentOptions.TopLeft; body.textWrappingMode = TextWrappingModes.Normal; body.overflowMode = TextOverflowModes.Page; body.richText = false;
            ApplyLayout(false); panel.gameObject.SetActive(false); Synchronize();
        }
        static void Border(RectTransform parent, float thickness, Color color)
        {
            var top = GameHUDController.Panel("Antique top rule", parent, Vector2.zero, Vector2.zero, Vector2.zero, color).rectTransform;
            top.anchorMin = new Vector2(0, 1); top.anchorMax = Vector2.one; top.offsetMin = new Vector2(8, -thickness); top.offsetMax = new Vector2(-8, 0);
            var bottom = GameHUDController.Panel("Antique bottom rule", parent, Vector2.zero, Vector2.zero, Vector2.zero, color).rectTransform;
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = Vector2.right; bottom.offsetMin = new Vector2(8, 0); bottom.offsetMax = new Vector2(-8, thickness);
            foreach (int side in new[] { 0, 1 })
            {
                var edge = GameHUDController.Panel("Antique side rule", parent, Vector2.zero, Vector2.zero, Vector2.zero, color).rectTransform;
                edge.anchorMin = new Vector2(side, 0); edge.anchorMax = new Vector2(side, 1); edge.offsetMin = new Vector2(side == 0 ? 0 : -thickness, 8); edge.offsetMax = new Vector2(side == 0 ? thickness : 0, -8);
            }
        }
        void ApplyLayout(bool small)
        {
            compact = small; float height = small ? 112 : 176, frame = small ? 86 : 148, left = small ? 128 : 194;
            baseY = height * .5f + 12; panel.sizeDelta = new Vector2(0, height);
            panel.anchoredPosition = new Vector2(0, baseY - 10 * (1 - group.alpha));
            portraitFrame.sizeDelta = Vector2.one * frame; portraitFrame.anchoredPosition = new Vector2(small ? 63 : 94, 0);
            heading.anchorMin = new Vector2(0, 1); heading.anchorMax = Vector2.one; heading.offsetMin = new Vector2(left, small ? -32 : -42); heading.offsetMax = new Vector2(-26, small ? -8 : -14);
            bodyRect.anchorMin = Vector2.zero; bodyRect.anchorMax = Vector2.one; bodyRect.offsetMin = new Vector2(left, 12); bodyRect.offsetMax = new Vector2(-26, small ? -38 : -52);
            body.fontSize = small ? 24 : 26;
            if (!string.IsNullOrEmpty(caption) && IsVisible)
            {
                int visible = writer.VisibleCharacters;
                float audioClock = writer.AudioSeconds;
                writer.Prepare(body, caption, preview ? previewDuration : narrator.CurrentDuration, line);
                if (hud.game.State == GameState.Paused) { writer.Seek(audioClock); writer.ShowCharacters(visible); }
                else writer.Seek(preview ? previewClock : narrator.PlaybackSeconds);
            }
        }
        public void Synchronize()
        {
            if (!initialized || narrator == null) return;
            if (preview) { if (narrator.CurrentEntry == null) return; preview = false; speaking = false; }
            var next = narrator.CurrentEntry;
            if (next == null)
            {
                if (speaking) { speaking = false; writer.Complete(); hold = completedHoldSeconds; }
                return;
            }
            bool changed = next != line || !speaking;
            string nextCaption = hud.subtitlesEnabled && GameSettings.Current.subtitles && next.subtitleVerified ? AudioTimedTypewriter.Clean(next.subtitle) : "";
            if (changed) { line = next; speaking = true; hold = 0; appearance = 0; panel.gameObject.SetActive(true); }
            if (changed || nextCaption != caption)
            {
                caption = nextCaption; writer.Prepare(body, caption, narrator.CurrentDuration, line); writer.Seek(narrator.PlaybackSeconds);
            }
        }
        void LateUpdate()
        {
            if (!initialized) return;
            bool small = hud.game.session.IsModal || hud.game.State == GameState.Paused || hud.game.IsTerminal;
            if (compact != small) ApplyLayout(small);
            if (hud.game.State == GameState.Paused) return;
            float delta = Time.unscaledDeltaTime;
            if (preview)
            {
                previewClock += delta; writer.Seek(previewClock);
                if (previewClock >= previewDuration) { preview = false; speaking = false; writer.Complete(); hold = completedHoldSeconds; }
            }
            else if (speaking) writer.Seek(narrator.PlaybackSeconds);
            if (speaking) appearance = Mathf.Min(1, appearance + delta / Mathf.Max(.05f, fadeInSeconds));
            else if (hold > 0) hold -= delta;
            float desired = speaking || hold > 0 ? 1 : 0;
            float alpha = Mathf.MoveTowards(group.alpha, desired, delta / Mathf.Max(.05f, desired > group.alpha ? fadeInSeconds : fadeOutSeconds));
            if (!Mathf.Approximately(alpha, group.alpha))
            {
                group.alpha = alpha; panel.anchoredPosition = new Vector2(0, baseY - 10 * (1 - alpha));
            }
            if (appearance < 1 || portraitFade.alpha < 1)
            {
                float reveal = Mathf.SmoothStep(0, 1, appearance); portraitFade.alpha = reveal; portraitMotion.localScale = Vector3.one * Mathf.Lerp(.96f, 1, reveal);
            }
            if (alpha <= 0 && !speaking && hold <= 0 && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        }
#if UNITY_EDITOR
        public void Preview(string diagnosticText, float duration)
        {
            if (!initialized || narrator.IsSpeaking) return;
            preview = true; previewClock = 0; previewDuration = Mathf.Max(.2f, duration); line = null; caption = AudioTimedTypewriter.Clean(diagnosticText); speaking = true; hold = 0; appearance = 0;
            writer.Prepare(body, caption, previewDuration, null); panel.gameObject.SetActive(true);
        }
#endif
    }
}
