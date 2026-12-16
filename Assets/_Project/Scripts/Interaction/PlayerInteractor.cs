using UnityEngine;
using UnityEngine.InputSystem;

namespace VintageSecretRoom
{
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public GameplaySession session;
        public LayerMask sightMask = ~0;
        public float maximumDistance = 3f;
        public Interactable Focused { get; private set; }
        public bool Scan()
        {
            Focused = null;
            if (session.game != null && !session.game.WorldInputAllowed) { session.ui.SetPrompt(""); return false; }
            var camera = session.player.view;
            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit,
                maximumDistance, sightMask, QueryTriggerInteraction.Collide))
            {
                var candidate = hit.collider.GetComponentInParent<Interactable>();
                if (candidate != null && hit.distance <= candidate.interactionDistance) Focused = candidate;
            }
            session.ui.SetPrompt(Focused == null ? "" : Focused.Prompt);
            return Focused != null;
        }
        void Update()
        {
            if (session == null || session.IsModal) { if (session != null) session.ui.SetPrompt(""); return; }
            Scan();
            if (Focused != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                Focused.Interact(session);
        }
    }
}
