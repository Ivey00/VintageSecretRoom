using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;
namespace VintageSecretRoom
{
    public sealed partial class VintageUI
    {
        Sprite lensCircle;
        Sprite CircleSprite()
        {
            if (lensCircle != null) return lensCircle;
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var pixels = new Color[128 * 128];
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(64, 64));
                pixels[y * 128 + x] = new Color(1, 1, 1, Mathf.Clamp01(64 - distance));
            }
            texture.SetPixels(pixels); texture.Apply();
            lensCircle = Sprite.Create(texture, new UnityEngine.Rect(0, 0, 128, 128), new Vector2(.5f, .5f)); return lensCircle;
        }
        void MagnifierIcon(Transform parent, Vector2 position)
        {
            bool found = boundInventory.Contains(FrozenTimePuzzle.MagnifierId);
            var area = Panel(parent, "Magnifying glass inventory icon", Color.clear);
            Rect(area.rectTransform, new Vector2(.5f, 0), position, new Vector2(160, 54));
            var ring = Panel(area.transform, "Loupe brass ring", found ? gold : new Color(.45f, .38f, .25f)); ring.sprite = CircleSprite();
            Rect(ring.rectTransform, new Vector2(.5f, .5f), new Vector2(-57, 7), new Vector2(28, 28));
            var glass = Panel(ring.transform, "Lens opening", cream); glass.sprite = CircleSprite(); Rect(glass.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(20, 20));
            var handle = Panel(area.transform, "Loupe handle", found ? gold : ink); Rect(handle.rectTransform, new Vector2(.5f, .5f), new Vector2(-46, -10), new Vector2(7, 20)); handle.transform.localRotation = Quaternion.Euler(0, 0, 35);
            var label = Label(area.transform, "Loupe inventory state", found ? "Loupe\nFound" : "Loupe\nMissing", 17, ink, true);
            Rect(label.rectTransform, new Vector2(.5f, .5f), new Vector2(18, 0), new Vector2(100, 54));
        }
        Button TimeButton(Transform parent, string caption, Vector2 offset, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var image = Panel(parent, caption, new Color(.19f, .13f, .075f)); image.raycastTarget = true;
            Rect(image.rectTransform, new Vector2(.5f, .5f), offset, size);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(1.35f, 1.2f, .82f); colors.pressedColor = new Color(.7f, .6f, .4f); button.colors = colors;
            button.onClick.AddListener(action);
            var text = Label(image.transform, "Caption", caption, 21, cream, true); Stretch(text.rectTransform); return button;
        }
        public void ShowFrozenWatch(FrozenTimePuzzle puzzle)
        {
            NewModal();
            var header = Panel(modal.transform, "Watch header", new Color(.07f, .045f, .025f, .94f));
            Rect(header.rectTransform, new Vector2(.5f, 1), new Vector2(0, -53), new Vector2(1600, 106));
            var title = Label(header.transform, "Watch title", "V · The Frozen Time", 34, cream, true);
            Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(-180, 14), new Vector2(950, 45));
            var instruction = Label(header.transform, "Watch instructions", "Turn each hand, then confirm. The book holds the forgotten hour.", 19, cream, false);
            Rect(instruction.rectTransform, new Vector2(.5f, .5f), new Vector2(-180, -26), new Vector2(990, 35));
            CloseButton(header.transform, new Vector2(1, .5f), new Vector2(-170, 0), "Leave watch · Esc");
            var footer = Panel(modal.transform, "Watch controls", new Color(.07f, .045f, .025f, .95f));
            Rect(footer.rectTransform, new Vector2(.5f, 0), new Vector2(0, 105), new Vector2(1600, 210));
            var hourLabel = Label(footer.transform, "Hour hand label", "SHORT HAND", 18, gold, true); Rect(hourLabel.rectTransform, new Vector2(.5f, .5f), new Vector2(-430, 73), new Vector2(300, 34));
            var minuteLabel = Label(footer.transform, "Minute hand label", "LONG HAND", 18, gold, true); Rect(minuteLabel.rectTransform, new Vector2(.5f, .5f), new Vector2(430, 73), new Vector2(300, 34));
            TimeButton(footer.transform, "− Hour", new Vector2(-520, 24), new Vector2(165, 48), () => puzzle.AdjustHour(-1));
            TimeButton(footer.transform, "+ Hour", new Vector2(-340, 24), new Vector2(165, 48), () => puzzle.AdjustHour(1));
            TimeButton(footer.transform, "− Five minutes", new Vector2(310, 24), new Vector2(220, 48), () => puzzle.AdjustMinute(-1));
            TimeButton(footer.transform, "+ Five minutes", new Vector2(550, 24), new Vector2(220, 48), () => puzzle.AdjustMinute(1));
            TimeButton(footer.transform, "Confirm the time", new Vector2(0, 24), new Vector2(280, 54), () => puzzle.Confirm());
            feedback = Label(footer.transform, "Watch feedback", "", 24, cream, true); Rect(feedback.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -63), new Vector2(1400, 60));
            SetFeedback(puzzle.Solved ? "Puzzle Solved! Fifth digit: 6" : "The watch is stopped. Restore the forgotten hour.", puzzle.Solved);
        }
        public void ShowFrozenBook(FrozenTimePuzzle puzzle)
        {
            NewModal();
            var veil = Panel(modal.transform, "Book room veil", new Color(.035f, .02f, .01f, .65f)); Stretch(veil.rectTransform);
            var edge = Panel(modal.transform, "Book brass border", gold); Rect(edge.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1060, 754));
            var page = Panel(edge.transform, "Frozen time parchment", cream); page.sprite = paper;
            Rect(page.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1044, 738));
            var title = Label(page.transform, "Book title", "The hour the world forgot", 36, ink, true); Rect(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -55), new Vector2(940, 65));
            var tiny = Label(page.transform, "Tiny inscription", FrozenTimePuzzle.Inscription, 8, new Color(.20f, .14f, .09f, .28f), true); Rect(tiny.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 18), new Vector2(740, 400));
            var lens = Panel(page.transform, "Moving magnifying glass", gold); lens.sprite = CircleSprite(); Rect(lens.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 18), new Vector2(252, 252));
            var handle = Panel(lens.transform, "Magnifier handle", new Color(.23f, .13f, .045f)); Rect(handle.rectTransform, new Vector2(.5f, .5f), new Vector2(112, -126), new Vector2(24, 94)); handle.transform.localRotation = Quaternion.Euler(0, 0, 42);
            var aperture = Panel(lens.transform, "Circular lens aperture", cream); aperture.sprite = CircleSprite(); Rect(aperture.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(238, 238)); aperture.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var revealed = Label(aperture.transform, "Magnified inscription", FrozenTimePuzzle.Inscription, 25, ink, true); Rect(revealed.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 410));
            var inspection = page.gameObject.AddComponent<MagnifyingGlassInspection>(); inspection.page = page.rectTransform; inspection.lens = lens.rectTransform; inspection.readableText = revealed.rectTransform; inspection.inscriptionAnchor = new Vector2(0, 18); inspection.puzzle = puzzle;
            lens.gameObject.SetActive(false);
            var hint = Label(page.transform, "Book readability message", puzzle.HasMagnifier ? "Use the magnifying glass, then move it across the inscription." : "The inscription is too small to read. Find a magnifying glass.", 23, ink, true);
            Rect(hint.rectTransform, new Vector2(.5f, 0), new Vector2(0, 142), new Vector2(940, 75));
            var activate = TimeButton(page.transform, "Use magnifying glass", new Vector2(-220, -290), new Vector2(300, 48), () => inspection.Activate()); activate.interactable = puzzle.HasMagnifier;
            CloseButton(page.transform, new Vector2(.5f, 0), new Vector2(220, 79), "Close book · Esc");
        }
    }
}
