using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace VintageSecretRoom
{
    public sealed class MenuController : MonoBehaviour
    {
        public GameManager game;
        public GameHUDController hud;
        RectTransform root, window;
        Image curtain;
        string page = "";
        float stateTime;
        Vector3 initialPosition;
        Quaternion initialRotation;
        void Start()
        {
            root = GameHUDController.Area("Game menus", transform, Vector2.zero, Vector2.zero, Vector2.zero); GameHUDController.Stretch(root); GameHUDController.Layer(root.gameObject, 40);
            initialPosition = game.session.player.view.transform.position; initialRotation = game.session.player.view.transform.rotation;
            GameSettings.Load(); ApplySettings(); GameSettings.Changed += ApplySettings; game.StateChanged += ShowState; game.EscapeRequested += Back; ShowState(game.State);
        }
        void OnDestroy() { GameSettings.Changed -= ApplySettings; if (game != null) { game.StateChanged -= ShowState; game.EscapeRequested -= Back; } }
        void ApplySettings() { game.session.player.mouseSensitivity = GameSettings.Current.sensitivity; hud.subtitlesEnabled = GameSettings.Current.subtitles; if (!hud.subtitlesEnabled) hud.SetSubtitle(""); }
        void Clear() { foreach (Transform child in root) { child.gameObject.SetActive(false); Destroy(child.gameObject); } curtain = null; window = null; }
        TMP_Text Text(string caption, int size, Vector2 position, Vector2 dimensions, bool heading = false)
        {
            var text = hud.Text(caption, window, caption, size, heading ? GameHUDController.Gold : GameHUDController.Paper, new Vector2(.5f, .5f), position, dimensions, heading); text.textWrappingMode = TextWrappingModes.Normal; return text;
        }
        void Frame(string title, string detail, float width = 860, float height = 780)
        {
            Clear(); root.gameObject.SetActive(true);
            curtain = GameHUDController.Panel("Cinematic veil", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080), new Color(.025f, .02f, .014f, .74f), true);
            var edge = GameHUDController.Panel("Antique gold frame", root, new Vector2(.5f, .5f), new Vector2(0, 48), new Vector2(width, height), GameHUDController.Gold, true);
            window = GameHUDController.Panel("Dark wood menu", edge.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(width - 6, height - 6), GameHUDController.Night, true).rectTransform;
            Text(title, 48, new Vector2(0, height * .5f - 82), new Vector2(width - 70, 88), true);
            if (!string.IsNullOrEmpty(detail)) Text(detail, 25, new Vector2(0, height * .5f - 172), new Vector2(width - 90, 90));
        }
        Button Button(string caption, float y, Action action, float x = 0, float width = 560)
        {
            var image = GameHUDController.Panel(caption, window, new Vector2(.5f, .5f), new Vector2(x, y), new Vector2(width, 64), GameHUDController.Wood, true);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; var colors = button.colors; colors.highlightedColor = new Color(1.45f, 1.3f, 1.08f); colors.pressedColor = new Color(.8f, .7f, .5f); button.colors = colors;
            hud.Text("Caption", image.transform, caption, 27, GameHUDController.Paper, new Vector2(.5f, .5f), Vector2.zero, new Vector2(width - 30, 58), true);
            button.onClick.AddListener(() => action()); return button;
        }
        public void ShowState(GameState state)
        {
            if (root == null) return; stateTime = Time.unscaledTime;
            if (state == GameState.MainMenu) MainMenu();
            else if (state == GameState.Introduction)
            {
                page = "intro"; Clear(); root.gameObject.SetActive(true);
                curtain = GameHUDController.Panel("Introduction fade", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080), Color.black, true);
                window = root;
                hud.Text("Creator credit", root, "Vintage Secret Room — Firdaous Bakkali", 26, GameHUDController.Gold, new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(1500, 70), true);
                var skip = Button("Skip Introduction", 0, () => game.FinishIntroduction(), 0, 330);
                var rect = skip.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(1, 1); rect.anchoredPosition = new Vector2(-200, -50);
            }
            else if (state == GameState.Paused) PauseMenu();
            else if (state == GameState.Victory || state == GameState.GameOver) Terminal(state);
            else if (state == GameState.Escaping) { Clear(); root.gameObject.SetActive(true); curtain = GameHUDController.Panel("Escape fade", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080), new Color(0, 0, 0, 0), true); }
            else { Clear(); root.gameObject.SetActive(false); if (page == "intro") game.session.player.view.transform.SetPositionAndRotation(initialPosition, initialRotation); page = ""; }
        }
        public void MainMenu()
        {
            page = "main"; Frame("Vintage Secret Room", "A room of memories. Five secrets. One chance to leave.", 980, 900);
            Button("New Game", 100, () => game.BeginIntroduction()); Button("How to Play", 8, HowToPlay); Button("Settings", -84, Settings); Button("Quit Game", -176, Quit);
        }
        public void PauseMenu()
        {
            page = "pause"; Frame("A moment of silence", "The clock is paused.");
            Button("Resume", 70, () => game.Resume()); Button("Settings", -20, Settings); Button("Restart", -110, () => Confirm(true)); Button("Main Menu", -200, () => Confirm(false));
        }
        void HowToPlay()
        {
            page = "help"; Frame("How to Play", "Explore the room and uncover five independent secrets.");
            Text("WASD / ZQSD · Move\nE · Examine or collect the object in view\nMouse · Interact during close-up inspections\nTab · Inventory     Escape · Close / Pause\n\nThe clock continues during puzzles and inventory.\nOnly the Pause menu stops time.\nRecord the digits and return to the locked exit.", 26, new Vector2(0, -20), new Vector2(740, 360)); Button("Back", -280, Back);
        }
        void Confirm(bool restart)
        {
            page = "confirm"; Frame(restart ? "Begin again?" : "Leave this attempt?", "Your current puzzle and inventory progress will be lost.", 860, 540);
            Button(restart ? "Restart" : "Main Menu", -100, () => game.Reload(restart), -180, 300); Button("Cancel", -100, Back, 180, 300);
        }
        void Terminal(GameState state)
        {
            page = "terminal"; bool victory = state == GameState.Victory;
            Frame(victory ? "Escape successful." : "Time has claimed you.", victory ? "The room releases its final secret." : "The room keeps what time has taken.", 960, 880);
            Text((victory ? "Completion time: " : "Time survived: ") + Format(game.timer.Elapsed) + "\nRemaining time: " + Format(game.timer.Remaining) + "\nPuzzles solved: " + game.session.progress.SolvedCount + "/5\nIncorrect attempts: " + game.IncorrectAttempts, 29, new Vector2(0, -8), new Vector2(800, 250));
            Button(victory ? "Play Again" : "Try Again", -210, () => game.Reload(true)); Button("Main Menu", -300, () => game.Reload(false));
        }
        static string Format(float seconds) { int value = Mathf.Max(0, Mathf.CeilToInt(seconds)); return (value / 60).ToString("00") + ":" + (value % 60).ToString("00"); }
        public void Back() { if (game.State == GameState.Paused) { if (page == "pause") game.Resume(); else PauseMenu(); } else MainMenu(); }
        void Quit() { if (Application.isEditor) { Text("Quit is available in a standalone build.", 22, new Vector2(0, -330), new Vector2(760, 60)); } else Application.Quit(); }
        void Slider(string caption, float y, float value, float min, float max, Action<float> changed)
        {
            var label = Text(caption, 23, new Vector2(-235, y), new Vector2(290, 46));
            var track = GameHUDController.Panel(caption + " slider", window, new Vector2(.5f, .5f), new Vector2(115, y), new Vector2(390, 26), GameHUDController.Wood, true);
            var fill = GameHUDController.Panel("Fill", track.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(390, 8), GameHUDController.Gold);
            fill.rectTransform.sizeDelta = new Vector2(0, 8);
            var handle = GameHUDController.Panel("Handle", track.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(22, 34), GameHUDController.Paper, true);
            var slider = track.gameObject.AddComponent<UnityEngine.UI.Slider>(); slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle; slider.minValue = min; slider.maxValue = max; slider.SetValueWithoutNotify(value); slider.onValueChanged.AddListener(v => { changed(v); GameSettings.Save(); });
        }
        public void Settings()
        {
            page = "settings"; Frame("Settings", "Sound, sight and a steady hand.", 1040, 900); var s = GameSettings.Current;
            Slider("Master volume", 135, s.master, 0, 1, v => s.master = v); Slider("Narrator volume", 55, s.narrator, 0, 1, v => s.narrator = v); Slider("Music volume", -25, s.music, 0, 1, v => s.music = v); Slider("Sound effects", -105, s.sfx, 0, 1, v => s.sfx = v); Slider("Mouse sensitivity", -185, s.sensitivity, .01f, .30f, v => s.sensitivity = v);
            Button("Graphics", -278, GraphicsSettings, -175, 300);
            Button("Subtitles: " + (s.subtitles ? "On" : "Off"), -278, () => { s.subtitles = !s.subtitles; GameSettings.Save(); Settings(); }, 175, 300); Button("Back", -365, Back);
        }
        public void GraphicsSettings()
        {
            page = "graphics"; var s = GameSettings.Current;
            Frame("Graphics", "Choose a balance of detail and responsiveness.\nLOW is recommended for integrated graphics.", 1040, 900);
            string[] names = { "LOW — Integrated GPU", "MEDIUM — Balanced", "HIGH — Cinematic" };
            for (int i = 0; i < names.Length; i++)
            {
                int selected = i;
                Button((s.graphicsQuality == i ? "(Selected) " : "") + names[i], 110 - i * 90, () => { s.graphicsQuality = selected; GameSettings.Save(); GraphicsSettings(); }, 0, 790);
            }
            Button("Frame limit: " + s.frameRateLimit + " FPS", -170, () => { s.frameRateLimit = s.frameRateLimit >= 60 ? 30 : 60; GameSettings.Save(); GraphicsSettings(); }, 0, 790);
            Text("30 FPS reduces GPU load. Choose 60 only if smooth.\nDisplay size changes in the standalone game.", 23, new Vector2(0, -260), new Vector2(900, 90));
            Button("Back", -365, Settings);
        }
        void Update()
        {
            if (curtain != null && game.State == GameState.Introduction) curtain.color = new Color(0, 0, 0, 1 - Mathf.SmoothStep(0, 1, (Time.unscaledTime - stateTime) / 3));
            if (curtain != null && game.State == GameState.Escaping) curtain.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (Time.unscaledTime - stateTime) / .85f));
            if (game.State == GameState.MainMenu) game.session.player.view.transform.localRotation = Quaternion.Euler(2, Mathf.Sin(Time.unscaledTime * .08f) * 4, 0);
        }
    }
}
