using System;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class CountdownTimer : MonoBehaviour
    {
        public float Remaining { get; private set; }
        public float Elapsed { get; private set; }
        public bool Running { get; private set; }
        public event Action Expired;
        public void Begin(float seconds) { Remaining = Mathf.Max(.01f, seconds); Elapsed = 0; Running = true; }
        public void Stop() => Running = false;
        public void Tick(float seconds)
        {
            if (!Running || seconds <= 0) return;
            Elapsed += Mathf.Min(seconds, Remaining); Remaining = Mathf.Max(0, Remaining - seconds); CheckExpiry();
        }
        public void Penalize(float seconds) { if (!Running) return; Remaining = Mathf.Max(0, Remaining - Mathf.Max(0, seconds)); CheckExpiry(); }
        void CheckExpiry() { if (Remaining > 0 || !Running) return; Running = false; Expired?.Invoke(); }
    }
    public static class GameplayClock
    {
        public static float Delta => GameManager.Active != null && GameManager.Active.State == GameState.Paused ? 0 : Mathf.Min(Time.unscaledDeltaTime, .05f);
    }
}
