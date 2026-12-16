using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace VintageSecretRoom
{
    public sealed class InventoryManager : MonoBehaviour
    {
        public GameplaySession session;
        public CollectibleItem[] catalog;
        readonly HashSet<string> collected=new HashSet<string>();
        readonly HashSet<string> placed=new HashSet<string>();
        readonly List<CollectibleItem> order=new List<CollectibleItem>();
        public event Action Changed;
        public const string KeyId="masterpiece-antique-key";
        public int FragmentCount=>catalog.Count(item=>item.fragment!=null&&Contains(item.itemId));
        public int PlacedCount=>placed.Count;
        public bool HasKey=>Contains(KeyId);
        public IReadOnlyList<CollectibleItem> DisplayOrder=>order;
        void Awake()
        {
            order.AddRange(catalog.Where(item=>item.fragment!=null));
            var random=new System.Random(Guid.NewGuid().GetHashCode());
            for(int i=order.Count-1;i>0;i--){int j=random.Next(i+1);var temp=order[i];order[i]=order[j];order[j]=temp;}
            if(order.Count==3&&order.Select(i=>i.fragment.index).SequenceEqual(new[]{0,1,2})){var temp=order[0];order[0]=order[1];order[1]=temp;}
        }
        public bool Contains(string id)=>!string.IsNullOrEmpty(id)&&collected.Contains(id);
        public bool IsPlaced(string id)=>placed.Contains(id);
        public bool IsAvailable(string id)=>Contains(id)&&!IsPlaced(id);
        public CollectibleItem Find(string id)=>catalog.FirstOrDefault(item=>item.itemId==id);
        public bool TryCollect(CollectibleItem item)
        {
            if(session!=null&&session.game!=null&&!session.game.WorldInputAllowed)return false;
            if(item==null||!catalog.Contains(item)||!item.CanCollect||!collected.Add(item.itemId))return false;
            Changed?.Invoke();return true;
        }
        public bool MarkPlaced(string id)
        {
            if(session!=null&&session.game!=null&&session.game.IsTerminal)return false;
            var item=Find(id);
            if(item==null||item.fragment==null||!Contains(id)||!placed.Add(id))return false;
            Changed?.Invoke();return true;
        }
    }
}
