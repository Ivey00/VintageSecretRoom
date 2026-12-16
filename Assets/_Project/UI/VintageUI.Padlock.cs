using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;
namespace VintageSecretRoom
{
    public sealed partial class VintageUI
    {
        readonly Text[] padlockDigits = new Text[5];
        public void ShowPadlock(FinalPadlockPuzzle puzzle)
        {
            NewModal();
            var header = Panel(modal.transform, "Padlock header", new Color(.07f, .045f, .025f, .95f)); Rect(header.rectTransform, new Vector2(.5f, 1), new Vector2(0, -53), new Vector2(1600, 106));
            var title = Label(header.transform, "Padlock title", "The final mechanism", 34, cream, true); Rect(title.rectTransform, new Vector2(.5f, .5f), new Vector2(-160, 17), new Vector2(900, 48)); CloseButton(header.transform, new Vector2(1, .5f), new Vector2(-170, 0), "Leave padlock · Esc");
            var footer = Panel(modal.transform, "Padlock controls", new Color(.07f, .045f, .025f, .95f)); Rect(footer.rectTransform, new Vector2(.5f, 0), new Vector2(0, 112), new Vector2(1600, 224));
            for (int i = 0; i < 5; i++) { int index = i; float x = (i - 2) * 180; TimeButton(footer.transform, "+", new Vector2(x, 70), new Vector2(112, 32), () => puzzle.Adjust(index, 1)); padlockDigits[i] = Label(footer.transform, "Wheel " + (i + 1), "0", 36, gold, true); Rect(padlockDigits[i].rectTransform, new Vector2(.5f, .5f), new Vector2(x, 20), new Vector2(112, 52)); TimeButton(footer.transform, "−", new Vector2(x, -30), new Vector2(112, 32), () => puzzle.Adjust(index, -1)); }
            TimeButton(footer.transform, "Confirm combination", new Vector2(0, -78), new Vector2(380, 46), () => puzzle.Confirm()); feedback = Label(header.transform, "Padlock feedback", "", 21, cream, true); Rect(feedback.rectTransform, new Vector2(.5f, .5f), new Vector2(-160, -29), new Vector2(1000, 32));
            RefreshPadlock(puzzle); SetFeedback(puzzle.IsUnlocked ? "The lock is open." : "Five secrets. One way out.", puzzle.IsUnlocked);
        }
        public void RefreshPadlock(FinalPadlockPuzzle puzzle) { for (int i = 0; i < 5; i++) if (padlockDigits[i] != null) padlockDigits[i].text = puzzle.Digit(i).ToString(); }
    }
}
