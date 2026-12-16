using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class FrozenTimeInspection : Interactable
    {
        public FrozenTimePuzzle puzzle;
        public bool IsBook;
        public Transform closeup, lookAtTarget;
        public Collider interactionZone;
        GameplaySession session;
        public override string Prompt => IsBook ? "Press E to examine the mysterious book" : "Press E to examine the antique watch";
        public override void Interact(GameplaySession value) => value.OpenFrozenTime(this);
        public void BeginSession(GameplaySession value)
        {
            session = value; interactionZone.enabled = false;
            closeup.rotation = Quaternion.LookRotation(lookAtTarget.position - closeup.position, transform.forward);
        }
        public void EndSession() { interactionZone.enabled = true; session = null; }
        void LateUpdate()
        {
            if (session != null && session.ActiveFrozenTime == this && !session.IsTransitioning)
            {
                closeup.rotation = Quaternion.LookRotation(lookAtTarget.position - closeup.position, transform.forward);
                session.player.view.transform.SetPositionAndRotation(closeup.position, closeup.rotation);
            }
        }
    }
}
