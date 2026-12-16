using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
namespace VintageSecretRoom
{
    public sealed class AudioDirector : MonoBehaviour
    {
        public GameManager game;
        public NarratorManager narrator;
        public AudioMixer mixer;
        public AudioMixerGroup narratorGroup, musicGroup, ambienceGroup, sfxGroup;
        public AudioClip roomAmbience, calmMusic, tensionMusic, heartbeat, victoryEvent, defeatEvent;
        public AudioSource lowMusic, highMusic, ambience, heart, ending;
        readonly Dictionary<AudioSource, float> sfxVolumes = new Dictionary<AudioSource, float>();
        float duck = 1;
        void Start()
        {
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                if (source != narrator.source && source != lowMusic && source != highMusic && source != ambience && source != heart && source != ending) { sfxVolumes[source] = source.volume; source.outputAudioMixerGroup = sfxGroup; }
            narrator.source.outputAudioMixerGroup = narratorGroup;
            lowMusic.outputAudioMixerGroup = highMusic.outputAudioMixerGroup = musicGroup; ambience.outputAudioMixerGroup = ambienceGroup; heart.outputAudioMixerGroup = ending.outputAudioMixerGroup = sfxGroup;
            game.StateChanged += StateChanged; Apply();
        }
        void OnDestroy() { if (game != null) game.StateChanged -= StateChanged; }
        static void Loop(AudioSource source, AudioClip clip, bool enabled)
        {
            if (clip == null || !enabled) { if (source.isPlaying) source.Stop(); return; }
            if (source.clip != clip) { source.clip = clip; source.loop = true; } if (!source.isPlaying) source.Play();
        }
        void Update() => Apply();
        public void Apply()
        {
            var settings = GameSettings.Current; bool active = game.State == GameState.Playing || game.State == GameState.PuzzleInspection || game.State == GameState.Escaping;
            duck = Mathf.MoveTowards(duck, narrator.IsSpeaking ? .28f : 1, Time.unscaledDeltaTime * 2.5f);
            float tension = 1 - game.timer.Remaining / Mathf.Max(1, game.initialDuration);
            foreach (var entry in sfxVolumes) if (entry.Key != null) entry.Key.volume = entry.Value * settings.master * settings.sfx;
            narrator.source.volume = settings.master * settings.narrator; lowMusic.volume = settings.master * settings.music * duck * (1 - tension * .7f); highMusic.volume = settings.master * settings.music * duck * tension;
            ambience.volume = settings.master * settings.music * .35f * duck; heart.volume = settings.master * settings.sfx * .28f; ending.volume = settings.master * settings.sfx;
            if (game.State == GameState.Paused) return;
            Loop(lowMusic, calmMusic, active); Loop(highMusic, tensionMusic, active); Loop(ambience, roomAmbience, active); Loop(heart, heartbeat, active && game.timer.Remaining <= 60);
        }
        void StateChanged(GameState state)
        {
            foreach (var source in new[] { lowMusic, highMusic, ambience, heart }) { if (state == GameState.Paused) source.Pause(); else source.UnPause(); }
            if (state == GameState.Victory || state == GameState.GameOver) { ending.clip = state == GameState.Victory ? victoryEvent : defeatEvent; if (ending.clip != null) ending.Play(); }
        }
    }
}
