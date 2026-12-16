using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class AntiqueChestInteraction : Interactable
    {
        public InventoryManager inventory;
        // Kept for serialized legacy diagnostics; the preserved cabinet is not animated.
        public Transform drawer;
        public Vector3 openOffset=new Vector3(0,0,10.614f);
        public Transform lidPivot;
        [Range(90,110)] public float openingAngle=100;
        [Min(.1f)] public float openingSeconds=.95f;
        public CollectibleItem hiddenFragment;
        public AudioSource audioSource;
        public AudioClip unlockSound;
        public bool IsOpen { get; private set; }
        public bool IsAnimating { get; private set; }
        public override string Prompt=>IsOpen?"The chest is open":IsAnimating?"The lock is turning...":"Press E to examine the antique chest";
        Quaternion closedRotation;
        void Awake()
        {
            if(lidPivot!=null)closedRotation=lidPivot.localRotation;
            if(hiddenFragment!=null)hiddenFragment.gameObject.SetActive(false);
        }
        public override void Interact(GameplaySession session)
        {
            if((session.game!=null&&!session.game.WorldInputAllowed)||session.IsModal||IsOpen||IsAnimating)return;
            if(!inventory.HasKey){session.ui.ShowNotice("The chest is locked. Find the key.");return;}
            if(lidPivot==null||hiddenFragment==null)
            {
                Debug.LogError("Chest opening rig is incomplete; the chest remains locked.",this);return;
            }
            IsAnimating=true;session.ui.ShowNotice("The old lock yields. The chest opens.");
            if(audioSource!=null&&unlockSound!=null)audioSource.PlayOneShot(unlockSound,.26f);
            StartCoroutine(Open());
        }
        IEnumerator Open()
        {
            yield return new WaitForSecondsRealtime(.15f);
            var openRotation=closedRotation*Quaternion.AngleAxis(-openingAngle,Vector3.right);
            for(float elapsed=0;elapsed<openingSeconds;elapsed+=GameplayClock.Delta)
            {
                lidPivot.localRotation=Quaternion.Slerp(closedRotation,openRotation,Mathf.SmoothStep(0,1,elapsed/openingSeconds));
                yield return null;
            }
            lidPivot.localRotation=openRotation;
            Physics.SyncTransforms();
            IsOpen=true;IsAnimating=false;hiddenFragment.gameObject.SetActive(true);
            if(audioSource!=null&&unlockSound!=null)audioSource.PlayOneShot(unlockSound,.18f);
        }
    }
}
