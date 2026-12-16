using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class WatchHandController : MonoBehaviour
    {
        public Transform hourPivot, minutePivot;
        [SerializeField, Range(0, 11)] int hours = 10;
        [SerializeField, Range(0, 55)] int minutes = 40;
        public int Hours => hours;
        public int Minutes => minutes;
        public bool IsMoving { get; private set; }
        void Awake() => SnapToSettings();
        public void SnapToSettings()
        {
            if (hourPivot != null) hourPivot.localRotation = Quaternion.Euler(0, WatchTimeValidator.HourAngle(hours, minutes), 0);
            if (minutePivot != null) minutePivot.localRotation = Quaternion.Euler(0, WatchTimeValidator.MinuteAngle(minutes), 0);
        }
        public bool SetTime(int hour, int minute)
        {
            if (IsMoving) return false;
            hours = WatchTimeValidator.Wrap(hour, 12);
            minutes = WatchTimeValidator.Wrap(Mathf.RoundToInt(minute / 5f) * 5, 60);
            StartCoroutine(Animate()); return true;
        }
        IEnumerator Animate()
        {
            IsMoving = true;
            var h = hourPivot.localRotation; var m = minutePivot.localRotation;
            var endH = Quaternion.Euler(0, WatchTimeValidator.HourAngle(hours, minutes), 0);
            var endM = Quaternion.Euler(0, WatchTimeValidator.MinuteAngle(minutes), 0);
            for (float t = 0; t < .28f; t += GameplayClock.Delta)
            {
                float p = Mathf.SmoothStep(0, 1, t / .28f);
                hourPivot.localRotation = Quaternion.Slerp(h, endH, p); minutePivot.localRotation = Quaternion.Slerp(m, endM, p); yield return null;
            }
            hourPivot.localRotation = endH; minutePivot.localRotation = endM; IsMoving = false;
        }
    }
}
