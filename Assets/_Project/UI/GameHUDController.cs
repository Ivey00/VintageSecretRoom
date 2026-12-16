using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace VintageSecretRoom
{
    public sealed class GameHUDController : MonoBehaviour
    {
        public GameManager game;
        public VintageUI legacy;
        public bool subtitlesEnabled = true;
        GameObject hud;
        TMP_Text objective, timerText, prompt, controls, reticle;
        readonly TMP_Text[] digits = new TMP_Text[5];
        FinalPadlockPuzzle padlock;
        public KeeperDialoguePresenter keeperDialogue;
        float reservedTop = -1;
        public static readonly Color Night = new Color32(25, 23, 19, 244), Wood = new Color32(48, 37, 28, 255), Gold = new Color32(180, 152, 96, 255), Paper = new Color32(231, 216, 181, 255), Red = new Color32(168, 76, 69, 255);
        public static RectTransform Area(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = offset; r.sizeDelta = size; return r;
        }
        public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Color color, bool block = false)
        {
            var r = Area(name, parent, anchor, offset, size); var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = block; return image;
        }
        public TMP_Text Text(string name, Transform parent, string caption, int size, Color color, Vector2 anchor, Vector2 offset, Vector2 dimensions, bool title = false)
        {
            var r = Area(name, parent, anchor, offset, dimensions); var text = r.gameObject.AddComponent<TextMeshProUGUI>(); text.font = title ? legacy.TitleFont : legacy.BodyFont; text.fontSize = size; text.color = color; text.text = caption; text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Ellipsis; text.raycastTarget = false; return text;
        }
        public static void Layer(GameObject go, int order)
        {
            var c = go.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = order; go.AddComponent<GraphicRaycaster>();
        }
        void Start()
        {
            padlock = FindAnyObjectByType<FinalPadlockPuzzle>();
            hud = Area("Game HUD", transform, Vector2.zero, Vector2.zero, Vector2.zero).gameObject; Stretch(hud.GetComponent<RectTransform>()); Layer(hud, 20);
            var panel = Panel("Objective panel", hud.transform, new Vector2(0, 1), new Vector2(258, -80), new Vector2(452, 112), Night);
            Text("Objective heading", panel.transform, "THE ROOM REMEMBERS", 19, Gold, new Vector2(.5f, .5f), new Vector2(0, 34), new Vector2(412, 27), true);
            objective = Text("Current objective", panel.transform, "", 22, Paper, new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(412, 65)); objective.textWrappingMode = TextWrappingModes.Normal;
            var clock = Panel("Countdown panel", hud.transform, new Vector2(.5f, 1), new Vector2(0, -80), new Vector2(242, 112), Night);
            Text("Timer heading", clock.transform, "TIME REMAINING", 16, Gold, new Vector2(.5f, .5f), new Vector2(0, 35), new Vector2(220, 24));
            timerText = Text("Countdown", clock.transform, "15:00", 52, Gold, new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(230, 70), true);
            string[] roman = { "I", "II", "III", "IV", "V" };
            for (int i = 0; i < 5; i++)
            {
                var slot = Panel("Code slot " + roman[i], hud.transform, new Vector2(1, 1), new Vector2(-82 - (4 - i) * 100, -80), new Vector2(90, 112), Night);
                Text("Slot label " + roman[i], slot.transform, roman[i], 18, Gold, new Vector2(.5f, .5f), new Vector2(0, 34), new Vector2(80, 24), true);
                digits[i] = Text("Digit " + roman[i], slot.transform, "?", 44, Paper, new Vector2(.5f, .5f), new Vector2(0, -11), new Vector2(80, 67), true);
            }
            prompt = Text("Contextual prompt", hud.transform, "", 27, Paper, new Vector2(.5f, 0), new Vector2(0, 172), new Vector2(1550, 50));
            controls = Text("Controls reminder", hud.transform, "WASD / ZQSD  Move    E  Examine    Tab  Inventory    Esc  Pause", 18, Gold, new Vector2(.5f, 0), new Vector2(0, 25), new Vector2(1600, 30));
            reticle = Text("First-person reticle", hud.transform, "·", 42, Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
            keeperDialogue = GetComponent<KeeperDialoguePresenter>();
            if (keeperDialogue == null) keeperDialogue = gameObject.AddComponent<KeeperDialoguePresenter>();
            keeperDialogue.Initialize(this);
        }
        public static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        public void SetSubtitle(string value) { if (keeperDialogue != null) keeperDialogue.Synchronize(); }
        void LateUpdate()
        {
            float space = keeperDialogue == null ? 0 : keeperDialogue.ReservedTop;
            if (!Mathf.Approximately(space, reservedTop))
            {
                reservedTop = space; prompt.rectTransform.anchoredPosition = new Vector2(0, Mathf.Max(172, space + 44));
                legacy.SetNarratorNoticeOffset(Mathf.Max(244, space + 116));
            }
            legacy.SuppressLegacyHUD(); if (hud == null) return;
            bool active = game.State == GameState.Playing || game.State == GameState.PuzzleInspection; hud.SetActive(active);
            if (!active) return;
            int seconds = Mathf.CeilToInt(game.timer.Remaining); timerText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            timerText.color = seconds <= 60 ? Color.Lerp(Red, Paper, .12f + .10f * Mathf.Sin(Time.unscaledTime * 3)) : seconds <= 300 ? new Color32(204, 151, 78, 255) : Gold;
            for (int i = 0; i < 5; i++) digits[i].text = game.session.progress.TryGetDigit(GameManager.PuzzleIds[i], out int d) ? d.ToString() : "?";
            objective.text = (game.AllPuzzlesSolved ? padlock != null && padlock.IsUnlocked ? "Open the exit door" : "Examine the final mechanism" : "Explore and follow the clues") + "\nPuzzles completed: " + game.session.progress.SolvedCount + "/5";
            bool world = game.WorldInputAllowed; prompt.text = world ? legacy.CurrentPrompt : ""; controls.gameObject.SetActive(world && (keeperDialogue == null || !keeperDialogue.IsVisible)); reticle.gameObject.SetActive(world);
        }
    }
}
