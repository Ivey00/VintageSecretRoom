using System.Collections;
using UnityEngine;

namespace VintageSecretRoom
{
    public sealed class PianoKey : MonoBehaviour
    {
        public SilentMelodyPiano piano;
        public string note = "C";
        public int midiNote = 60;
        public AudioClip sample;
        public Transform movingMesh;
        public Renderer feedback;
        Vector3 originalPosition;
        Coroutine press;
        void Awake() { if (movingMesh != null) originalPosition = movingMesh.localPosition; if (feedback != null) feedback.enabled = false; }
        public void Press()
        {
            if (press != null) StopCoroutine(press);
            press = StartCoroutine(Animate());
        }
        IEnumerator Animate()
        {
            if (feedback != null) feedback.enabled = true;
            for (float time = 0; time < .22f; time += GameplayClock.Delta)
            {
                float depth = Mathf.Sin(Mathf.Clamp01(time / .22f) * Mathf.PI) * .005f;
                if (movingMesh != null)
                    movingMesh.localPosition = originalPosition + movingMesh.parent.InverseTransformVector(transform.TransformVector(Vector3.down * depth));
                yield return null;
            }
            if (movingMesh != null) movingMesh.localPosition = originalPosition;
            if (feedback != null) feedback.enabled = false;
            press = null;
        }
        void OnDisable()
        {
            if (movingMesh != null) movingMesh.localPosition = originalPosition;
            if (feedback != null) feedback.enabled = false;
        }
    }
}
