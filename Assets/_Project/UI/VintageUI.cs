using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace VintageSecretRoom
{
    public sealed partial class VintageUI : MonoBehaviour
    {
        public GameplaySession session;
        public Sprite paper;
        public string CurrentPrompt { get; private set; } = "";
        public string CurrentFeedback { get; private set; } = "";
        Canvas canvas;
        TMP_FontAsset serif, sans;
        public TMP_FontAsset TitleFont => serif;
        public TMP_FontAsset BodyFont => sans;
        GameObject modal, noteMarkers;
        GameObject reticleObject, hintObject;
        Text prompt, progress, phrase, feedback, hovered;
        CanvasGroup modalGroup;
        readonly List<KeyValuePair<RectTransform, PianoKey>> markers = new List<KeyValuePair<RectTransform, PianoKey>>();
        readonly Dictionary<string, Button> colorSwatches = new Dictionary<string, Button>();
        readonly Color ink = new Color(.188f, .145f, .110f);
        readonly Color gold = new Color(.706f, .596f, .376f);
        readonly Color cream = new Color(.906f, .847f, .710f);

        void Awake()
        {
            sans = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (sans == null) sans = TMP_FontAsset.CreateFontAsset(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            serif = TMP_FontAsset.CreateFontAsset("Georgia", "Regular");
            if (serif == null) serif = sans;
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            var reticle = Label(transform, "Reticle", "·", 30, cream, false);
            reticleObject = reticle.gameObject;
            Rect(reticle.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(30, 30));
            prompt = Label(transform, "Interaction prompt", "", 21, cream, false);
            Rect(prompt.rectTransform, new Vector2(.5f, 0), new Vector2(0, 76), new Vector2(700, 46));
            var hint = Label(transform, "Controls", "WASD / ZQSD · Move     E · Examine     Tab · Inventory     Esc · Pause", 16, cream, false);
            hintObject = hint.gameObject;
            Rect(hint.rectTransform, new Vector2(.5f, 0), new Vector2(0, 28), new Vector2(1100, 30));
            progress = Label(transform, "Collected digits", "", 20, gold, true);
            Rect(progress.rectTransform, new Vector2(1, 1), new Vector2(-270, -36), new Vector2(520, 40));
        }
        void Start() { session.progress.PuzzleCompleted += OnCompleted; RefreshCollectedDigits(); BindInventory(session.inventory); }
        void OnDestroy() { UnbindInventory(); if (session != null && session.progress != null) session.progress.PuzzleCompleted -= OnCompleted; }
        void OnCompleted(string id, int digit) { RefreshCollectedDigits(); BindInventory(session.inventory); }
        void RefreshCollectedDigits()
        {
            var collected = new List<string>();
            if (session.progress.TryGetDigit(SilentMelodyPiano.PuzzleId, out var first)) collected.Add("I · " + first);
            if (session.progress.TryGetDigit(ColorCipherPuzzle.PuzzleId, out var second)) collected.Add("II · " + second);
            if (session.progress.TryGetDigit(ChessboardPuzzle.PuzzleId, out var third)) collected.Add("III · " + third);
            if (session.progress.TryGetDigit(LostMasterpiecePuzzle.PuzzleId, out var fourth)) collected.Add("IV · " + fourth);
            if (session.progress.TryGetDigit(FrozenTimePuzzle.PuzzleId, out var fifth)) collected.Add("V · " + fifth);
            progress.text = string.Join("     ", collected);
        }
        public void SetPrompt(string value) { CurrentPrompt = value; if (prompt != null) prompt.text = value; }
        public void SuppressLegacyHUD()
        {
            if (prompt != null) prompt.gameObject.SetActive(false); if (progress != null) progress.gameObject.SetActive(false);
            if (reticleObject != null) reticleObject.SetActive(false); if (hintObject != null) hintObject.SetActive(false);
            if (inventoryHud != null) inventoryHud.gameObject.SetActive(false);
            if (notice != null) notice.gameObject.SetActive(session.game == null || session.game.WorldInputAllowed);
        }
        void NewModal()
        {
            HideModal();
            if (reticleObject != null) reticleObject.SetActive(false);
            if (hintObject != null) hintObject.SetActive(false);
            modal = new GameObject("Inspection interface", typeof(RectTransform), typeof(CanvasGroup));
            modal.transform.SetParent(transform, false);
            var r = modal.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0, .13f); r.anchorMax = new Vector2(1, .87f); r.offsetMin = r.offsetMax = Vector2.zero;
            modalGroup = modal.GetComponent<CanvasGroup>();
            StartCoroutine(FadeIn(modalGroup));
        }
        IEnumerator FadeIn(CanvasGroup group)
        {
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
            {
                if (group == null) yield break;
                group.alpha = Mathf.SmoothStep(0, 1, t / .3f);
                yield return null;
            }
            if (group != null) group.alpha = 1;
        }
        public void ShowLetter()
        {
            NewModal();
            var dim = Panel(modal.transform, "Room veil", new Color(.04f, .025f, .015f, .76f));
            Stretch(dim.rectTransform);
            var frame = Panel(modal.transform, "Brass edge", gold);
            Rect(frame.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(772, 602));
            var page = Panel(modal.transform, "Aged paper", cream);
            page.sprite = paper; page.type = Image.Type.Simple;
            Rect(page.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(756, 586));
            var overline = Label(page.transform, "Archive label", "A LETTER LEFT BEHIND", 17, ink, false);
            Rect(overline.rectTransform, new Vector2(.5f, 1), new Vector2(0, -57), new Vector2(650, 32));
            var title = Label(page.transform, "Title", "The Silent Melody", 40, ink, true);
            Rect(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -115), new Vector2(660, 64));
            var text = Label(page.transform, "Clue", "To hear what the silence hides, follow the notes I left behind.\n\nC — E — G — D\n\nOnly the right melody will reveal the first secret.", 28, ink, true);
            Rect(text.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -8), new Vector2(610, 300));
            CloseButton(page.transform, new Vector2(.5f, 0), new Vector2(0, 55), "Fold the letter   ·   Esc");
        }
        public void ShowChessboard(ChessboardPuzzle puzzle)
        {
            NewModal();
            var header = Panel(modal.transform, "Chess header", new Color(.07f, .045f, .025f, .94f));
            Rect(header.rectTransform, new Vector2(.5f, 1), new Vector2(0, -53), new Vector2(1600, 106));
            var title = Label(header.transform, "Chess title", "III · The Chessboard Secret", 34, cream, true);
            Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(-170, 13), new Vector2(1000, 46));
            var instruction = Label(header.transform, "Chess instructions", "Click the white knight, then a destination. The shield must stand beside the king.", 18, cream, false);
            Rect(instruction.rectTransform, new Vector2(.5f, .5f), new Vector2(-170, -25), new Vector2(1000, 35));
            CloseButton(header.transform, new Vector2(1, .5f), new Vector2(-170, 0), "Leave board · Esc");
            var footer = Panel(modal.transform, "Chess footer", new Color(.07f, .045f, .025f, .94f));
            Rect(footer.rectTransform, new Vector2(.5f, 0), new Vector2(0, 61), new Vector2(1600, 122));
            feedback = Label(footer.transform, "Chess feedback", "", 24, cream, true);
            Rect(feedback.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1300, 100));
            SetFeedback(puzzle.Solved ? "The king is safe.\nPuzzle Solved! Third digit: 2" : "The rook threatens the king along the E-file. Find the parchment for guidance.", puzzle.Solved);
        }
        public void ShowChessClue()
        {
            NewModal();
            var veil = Panel(modal.transform, "Clue veil", new Color(.04f, .025f, .015f, .76f)); Stretch(veil.rectTransform);
            var edge = Panel(modal.transform, "Chess parchment brass edge", gold);
            Rect(edge.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1030, 754));
            var page = Panel(edge.transform, "Chess parchment", cream); page.sprite = paper;
            Rect(page.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1014, 738));
            var title = Label(page.transform, "Chess clue title", "The Chessboard Secret", 40, ink, true);
            Rect(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(940, 70));
            var clue = Label(page.transform, "Chess riddle", "The king stands in danger.\n\nMove the knight to shield his majesty.\n\nThe knight moves two squares in one direction, then one square perpendicular to that direction.\n\nOnly one move will silence the threat.", 25, ink, true);
            Rect(clue.rectTransform, new Vector2(.5f, .5f), new Vector2(-135, 20), new Vector2(625, 400));
            var rule = Label(page.transform, "Adjacent shield rule", "The shield must stand on a square next to the king.", 22, ink, true);
            Rect(rule.rectTransform, new Vector2(.5f, 0), new Vector2(0, 172), new Vector2(890, 72));
            // Generic diagram, deliberately without coordinates or a destination clue.
            var diagram = Panel(page.transform, "Knight L illustration", Color.clear);
            Rect(diagram.rectTransform, new Vector2(.5f, .5f), new Vector2(335, 28), new Vector2(190, 220));
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++)
            {
                var cell = Panel(diagram.transform, "Illustration square", (x+y)%2 == 0 ? new Color(.60f,.45f,.28f,.45f) : new Color(.92f,.83f,.64f));
                Rect(cell.rectTransform, new Vector2(.5f,.5f), new Vector2((x-1)*54,(y-1)*54), new Vector2(52,52));
                if (x == 0 || x == 1 && y == 2)
                {
                    string mark = x == 0 && y == 0 ? "N" : x == 1 ? "→" : "↑";
                    var step = Label(cell.transform, "Knight move step", mark, 29, ink, false); Stretch(step.rectTransform);
                }
            }
            var caption = Label(diagram.transform, "L illustration caption", "2 forward\n1 to the side", 18, ink, false);
            Rect(caption.rectTransform, new Vector2(.5f,0), new Vector2(0,-4), new Vector2(220,60));
            CloseButton(page.transform, new Vector2(.5f,0), new Vector2(0,65), "Fold parchment · Esc");
        }
        public void ShowPause()
        {
            NewModal();
            var dim = Panel(modal.transform, "Pause veil", new Color(.04f, .025f, .015f, .85f)); Stretch(dim.rectTransform);
            var title = Label(modal.transform, "Pause title", "A moment of silence", 42, cream, true);
            Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(700, 80));
            CloseButton(modal.transform, new Vector2(.5f, .5f), new Vector2(0, -30), "Return to the room   ·   Esc");
        }
        public void ShowPiano(SilentMelodyPiano piano)
        {
            NewModal();
            var header = Panel(modal.transform, "Piano header", new Color(.07f, .045f, .025f, .92f));
            Rect(header.rectTransform, new Vector2(.5f, 1), new Vector2(0, -53), new Vector2(1600, 106));
            var title = Label(header.transform, "Piano title", "I   ·   The Silent Melody", 34, cream, true);
            Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(-170, 13), new Vector2(900, 46));
            var instruction = Label(header.transform, "Piano instructions", "Click the real keys below. Find the letter, then play its four-note phrase.", 18, cream, false);
            Rect(instruction.rectTransform, new Vector2(.5f, .5f), new Vector2(-170, -25), new Vector2(1000, 35));
            CloseButton(header.transform, new Vector2(1, .5f), new Vector2(-170, 0), "Leave piano   ·   Esc");
            var footer = Panel(modal.transform, "Piano footer", new Color(.07f, .045f, .025f, .93f));
            Rect(footer.rectTransform, new Vector2(.5f, 0), new Vector2(0, 86), new Vector2(1600, 172));
            phrase = Label(footer.transform, "Entered phrase", "", 30, gold, true);
            Rect(phrase.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 36), new Vector2(1000, 44));
            feedback = Label(footer.transform, "Feedback", "", 22, cream, true);
            Rect(feedback.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -5), new Vector2(1200, 44));
            hovered = Label(footer.transform, "Hovered note", "", 17, gold, false);
            Rect(hovered.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -46), new Vector2(900, 30));
            SetFeedback(piano.Solved ? "Puzzle Solved! First digit: 7" : "Listen carefully. The letter holds the melody.", piano.Solved);
            noteMarkers = new GameObject("Keyboard note names", typeof(RectTransform)); noteMarkers.transform.SetParent(modal.transform, false); Stretch(noteMarkers.GetComponent<RectTransform>());
            markers.Clear();
            foreach (var key in piano.GetComponentsInChildren<PianoKey>())
            {
                if (key.midiNote < 60 || key.midiNote > 71 || key.note.Contains("#")) continue;
                var label = Label(noteMarkers.transform, key.note + " label", key.note, 16, gold, true);
                label.gameObject.AddComponent<Shadow>().effectColor = Color.black;
                markers.Add(new KeyValuePair<RectTransform, PianoKey>(label.rectTransform, key));
            }
        }
        void LateUpdate()
        {
            UpdateMasterpieceUI();
            if (noteMarkers == null || session.ActivePiano == null) return;
            noteMarkers.SetActive(!session.IsTransitioning);
            foreach (var item in markers)
            {
                var screen = session.player.view.WorldToScreenPoint(item.Value.transform.position + Vector3.up * .008f);
                item.Key.position = screen;
                item.Key.sizeDelta = new Vector2(24, 24);
            }
        }
        public void ShowColorCipher(ColorCipherPuzzle puzzle)
        {
            NewModal();
            var veil = Panel(modal.transform, "Sketchbook veil", new Color(.04f, .025f, .015f, .68f)); Stretch(veil.rectTransform);
            var frame = Panel(modal.transform, "Sketchbook brass edge", gold);
            Rect(frame.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1240, 754));
            var page = Panel(frame.transform, "Sketchbook parchment", cream); page.sprite = paper;
            Rect(page.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1224, 738));
            var illustration = Panel(page.transform, "Botanical illustration", Color.white);
            illustration.sprite = puzzle.botanicalStudy; illustration.preserveAspect = true;
            Rect(illustration.rectTransform, new Vector2(.5f, .5f), new Vector2(-340, 5), new Vector2(440, 620));
            var title = Label(page.transform, "Color cipher title", "II · The Color Cipher", 37, ink, true);
            Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(260, 281), new Vector2(620, 64));
            var clue = Label(page.transform, "Color cipher riddle", "The color that speaks the loudest holds the secret.", 28, ink, true);
            Rect(clue.rectTransform, new Vector2(.5f, .5f), new Vector2(260, 188), new Vector2(560, 110));
            var hint = Label(page.transform, "Artwork instructions", "Compare the painted blossoms.\nIgnore the parchment and written ink.", 18, ink, false);
            Rect(hint.rectTransform, new Vector2(.5f, .5f), new Vector2(260, 100), new Vector2(570, 60));
            var names = new[] { "Red", "Blue", "Yellow", "Green" };
            var digits = new[] { 2, 4, 6, 8 };
            var paints = new[] { new Color(.56f, .16f, .12f), new Color(.17f, .32f, .56f), new Color(.79f, .57f, .12f), new Color(.30f, .39f, .16f) };
            for (int i = 0; i < names.Length; i++)
            {
                string colorName = names[i];
                var swatch = Panel(page.transform, "Color " + colorName, new Color(.78f, .67f, .46f)); swatch.raycastTarget = true;
                Rect(swatch.rectTransform, new Vector2(.5f, .5f), new Vector2(128 + i % 2 * 264, 12 - i / 2 * 112), new Vector2(236, 94));
                var brush = Panel(swatch.transform, "Paint stroke", paints[i]); brush.sprite = puzzle.paintedSwatch;
                Rect(brush.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 12), new Vector2(200, 46));
                var text = Label(swatch.transform, "Color legend", colorName + " = " + digits[i], 21, ink, true);
                Rect(text.rectTransform, new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(230, 34));
                var button = swatch.gameObject.AddComponent<Button>(); button.targetGraphic = swatch;
                var tint = button.colors; tint.highlightedColor = new Color(1.12f, 1.07f, .94f); tint.pressedColor = new Color(.84f, .77f, .59f); button.colors = tint;
                button.onClick.AddListener(() => puzzle.SelectColor(colorName));
                colorSwatches.Add(colorName, button);
            }
            feedback = Label(page.transform, "Color cipher feedback", "", 24, ink, true);
            Rect(feedback.rectTransform, new Vector2(.5f, .5f), new Vector2(260, -210), new Vector2(580, 84));
            CloseButton(page.transform, new Vector2(.5f, .5f), new Vector2(260, -309), "Close sketchbook · Esc");
            SetFeedback(puzzle.Solved ? "Puzzle Solved! Second digit: 4" : "Select the color that dominates the illustration.", puzzle.Solved);
            // Dark ink stays readable on parchment, including after an answer changes.
            feedback.color = ink;
            if (puzzle.Solved) SetColorCipherSelection("Blue", true);
        }
        public void SetColorCipherSelection(string selected, bool solved)
        {
            foreach (var entry in colorSwatches)
            {
                entry.Value.interactable = !solved;
                var image = entry.Value.GetComponent<Image>();
                image.color = entry.Key == selected ? new Color(.89f, .77f, .51f) : new Color(.78f, .67f, .46f);
                if (entry.Key == selected) StartCoroutine(PulseSwatch(entry.Value.transform));
            }
        }
        IEnumerator PulseSwatch(Transform swatch)
        {
            for (float t = 0; t < .24f; t += Time.unscaledDeltaTime)
            {
                if (swatch == null) yield break;
                swatch.localScale = Vector3.one * (1 + Mathf.Sin(t / .24f * Mathf.PI) * .035f);
                yield return null;
            }
            if (swatch != null) swatch.localScale = Vector3.one;
        }
        public void SetPhrase(string value) { if (phrase != null) phrase.text = value; }
        public void SetFeedback(string value, bool solved)
        {
            CurrentFeedback = value;
            if (feedback != null) { feedback.text = value; feedback.color = session.ActiveColorCipher != null ? ink : solved ? gold : cream; }
        }
        public void SetHoveredKey(string value) { if (hovered != null) hovered.text = value == "" ? "Hover over a key to see its note" : "♪   " + value; }
        public void HideModal()
        {
            if (modal != null) { modal.SetActive(false); Destroy(modal); }
            if (reticleObject != null) reticleObject.SetActive(true);
            if (hintObject != null) hintObject.SetActive(true);
            markers.Clear(); noteMarkers = null; phrase = null; feedback = null; hovered = null;
            colorSwatches.Clear(); ClearMasterpieceUI();
        }
        void CloseButton(Transform parent, Vector2 anchor, Vector2 offset, string caption)
        {
            var image = Panel(parent, "Close button", new Color(.19f, .13f, .075f)); image.raycastTarget = true;
            Rect(image.rectTransform, anchor, offset, new Vector2(290, 48));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.25f, 1.14f, .9f); colors.pressedColor = new Color(.75f, .65f, .4f); button.colors = colors;
            button.onClick.AddListener(() => session.Close());
            var text = Label(image.transform, "Caption", caption, 18, cream, false); Stretch(text.rectTransform);
        }
        Text Label(Transform parent, string name, string value, int size, Color color, bool elegant)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>(); text.text = value; text.font = elegant ? serif : sans; text.fontSize = size < 12 ? size : Mathf.Max(20, size);
            text.color = color; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }
        static Image Panel(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
        }
        static void Rect(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
        { rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = offset; rect.sizeDelta = size; }
        static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
