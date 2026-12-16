using System.Collections;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class CollectibleItem : Interactable
    {
        public string itemId;
        public PaintingFragment fragment;
        public InventoryManager inventory;
        public AntiqueChestInteraction requiredChest;
        public AudioSource audioSource;
        public AudioClip pickupSound;
        public string customPrompt;
        public string collectionNotice;
        public bool CanCollect=>!busy&&(requiredChest==null||requiredChest.IsOpen&&!requiredChest.IsAnimating);
        public bool Collected=>inventory!=null&&inventory.Contains(itemId);
        public override string Prompt=>!string.IsNullOrEmpty(customPrompt)?customPrompt:fragment!=null?"Press E to collect the painting fragment":"Press E to collect the antique key";
        bool busy;
        public override void Interact(GameplaySession session)
        {
            if((session.game!=null&&!session.game.WorldInputAllowed)||session.IsModal||!CanCollect||Collected||!inventory.TryCollect(this))return;
            busy=true;
            foreach(var collider in GetComponentsInChildren<Collider>())collider.enabled=false;
            if(audioSource!=null&&pickupSound!=null)audioSource.PlayOneShot(pickupSound,.22f);
            session.ui.ShowNotice(!string.IsNullOrEmpty(collectionNotice)?collectionNotice:fragment!=null?"Painting fragment collected. "+inventory.FragmentCount+"/3":"Antique key collected.");
            StartCoroutine(Pickup());
        }
        IEnumerator Pickup()
        {
            var rest=transform.localPosition;var scale=transform.localScale;
            for(float t=0;t<.28f;t+=GameplayClock.Delta)
            {
                float p=Mathf.SmoothStep(0,1,t/.28f);transform.position=transform.parent==null?rest:transform.parent.TransformPoint(rest);
                transform.position+=Vector3.up*.045f*p;transform.localScale=scale*(1-.85f*p);yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
