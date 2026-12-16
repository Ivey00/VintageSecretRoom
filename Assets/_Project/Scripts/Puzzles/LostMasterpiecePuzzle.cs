using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace VintageSecretRoom
{
    public sealed class LostMasterpiecePuzzle : Interactable
    {
        public const string PuzzleId="lost-masterpiece";
        public InventoryManager inventory;
        public PaintingSlot[] slots;
        public Transform closeup,lookAtTarget;
        public Collider interactionZone;
        public AudioSource audioSource;
        public AudioClip placementSound,completionSound;
        public Transform restorationGlow;
        public string SelectedItemId { get; private set; }
        public bool IsMoving { get; private set; }
        public bool Solved=>inventory.session.progress.IsSolved(PuzzleId);
        public bool AcceptingInput=>inventory.session.PuzzleInputAllowed&&inventory.session.ActiveMasterpiece==this&&!inventory.session.IsTransitioning&&!IsMoving&&!Solved;
        public override string Prompt=>"Press E to restore the masterpiece";
        public override void Interact(GameplaySession session){session.OpenMasterpiece(this);}
        public void BeginSession()
        {
            SelectedItemId=null;interactionZone.enabled=false;
            closeup.rotation=Quaternion.LookRotation(lookAtTarget.position-closeup.position,transform.up);
        }
        public void EndSession(){SelectedItemId=null;interactionZone.enabled=true;}
        void LateUpdate()
        {
            // Keep the inspected view attached to its spatial rig after the shared transition.
            // This also follows a relocated assembly root while the player controls are frozen.
            var session=inventory.session;
            if(session.ActiveMasterpiece==this&&!session.IsTransitioning)
                session.player.view.transform.SetPositionAndRotation(closeup.position,closeup.rotation);
        }
        void Update()
        {
            if(!AcceptingInput||Mouse.current==null||!Mouse.current.leftButton.wasPressedThisFrame)return;
            if(EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject())return;
            TryClick(inventory.session.player.view.ScreenPointToRay(Mouse.current.position.ReadValue()));
        }
        public bool SelectFragment(string id)
        {
            if(!AcceptingInput||!inventory.IsAvailable(id)||inventory.Find(id)?.fragment==null)return false;
            SelectedItemId=id;inventory.session.ui.SetMasterpieceSelection(id);Feedback("Select an empty part of the frame.");return true;
        }
        public bool TryClick(Ray ray)
        {
            if(!AcceptingInput||!Physics.Raycast(ray,out var hit,4,~(1<<2),QueryTriggerInteraction.Collide))return false;
            var slot=hit.collider.GetComponent<PaintingSlot>();return slot!=null&&slot.puzzle==this&&TryPlace(slot);
        }
        public bool TryPlace(PaintingSlot slot)
        {
            if(!AcceptingInput||slot==null||slot.puzzle!=this)return false;
            if(slot.IsPlaced){Feedback("This part of the painting is already restored.");return false;}
            if(string.IsNullOrEmpty(SelectedItemId)){Feedback("Select a collected fragment first.");return false;}
            if(!inventory.IsAvailable(SelectedItemId))return false;
            if(SelectedItemId!=slot.expectedItemId)
            {
                inventory.session.game?.ReportIncorrect(PuzzleId);Feedback("This fragment does not fit here.");inventory.session.ui.PulseMasterpieceCard(SelectedItemId);return false;
            }
            string id=SelectedItemId;SelectedItemId=null;IsMoving=true;inventory.session.ui.SetMasterpieceSelection(null);StartCoroutine(Place(slot,id));return true;
        }
        IEnumerator Place(PaintingSlot slot,string id)
        {
            var visual=slot.placedVisual;visual.gameObject.SetActive(true);
            Vector3 end=visual.localPosition;Quaternion endRotation=visual.localRotation;Vector3 endScale=visual.localScale;
            Vector3 start=end+new Vector3(0,-.18f,-.18f);visual.localPosition=start;
            for(float t=0;t<.60f;t+=GameplayClock.Delta)
            {
                float p=Mathf.SmoothStep(0,1,t/.60f);visual.localPosition=Vector3.Lerp(start,end,p);visual.localRotation=Quaternion.Slerp(Quaternion.Euler(0,-10,4),endRotation,p);visual.localScale=endScale*Mathf.Lerp(.42f,1,p);yield return null;
            }
            visual.localPosition=end;visual.localRotation=endRotation;visual.localScale=endScale;
            inventory.MarkPlaced(id);if(placementSound!=null)audioSource.PlayOneShot(placementSound,.24f);
            if(inventory.PlacedCount==3)
            {
                if(inventory.session.progress.Complete(PuzzleId,9)&&completionSound!=null)audioSource.PlayOneShot(completionSound,.28f);
                Feedback("Puzzle Solved! Fourth digit: 9");
                if(restorationGlow!=null)
                {
                    restorationGlow.gameObject.SetActive(true);
                    for(float t=0;t<.65f;t+=GameplayClock.Delta){restorationGlow.localScale=new Vector3(Mathf.Lerp(.04f,1.02f,t/.65f),1,1);yield return null;}
                    restorationGlow.gameObject.SetActive(false);
                }
            }
            else Feedback("The fragment settles into place.");
            IsMoving=false;
        }
        void Feedback(string text){if(inventory.session.ActiveMasterpiece==this)inventory.session.ui.SetFeedback(text,Solved);}
    }
}
