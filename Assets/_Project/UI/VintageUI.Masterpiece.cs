using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;
namespace VintageSecretRoom
{
    public sealed partial class VintageUI
    {
        sealed class InventoryCard
        {
            public CollectibleItem item;
            public Button button;
            public Image thumbnail,background;
            public Text caption;
        }
        readonly Dictionary<string,InventoryCard> inventoryCards=new Dictionary<string,InventoryCard>();
        readonly List<KeyValuePair<RectTransform,PaintingSlot>> paintingLabels=new List<KeyValuePair<RectTransform,PaintingSlot>>();
        InventoryManager boundInventory;
        Text inventoryHud,inventoryProgress,notice;
        Coroutine noticeRoutine;
        float narratorNoticeY = 244;
        public void SetNarratorNoticeOffset(float y)
        {
            narratorNoticeY = y;
            if (notice != null) notice.rectTransform.anchoredPosition = new Vector2(0, y);
        }
        bool assemblyCards;
        void BindInventory(InventoryManager inventory)
        {
            if(inventory==null||boundInventory==inventory)return;
            UnbindInventory();boundInventory=inventory;inventory.Changed+=RefreshInventoryState;
            inventoryHud=Label(transform,"Restoration inventory HUD","",17,gold,true);
            Rect(inventoryHud.rectTransform,new Vector2(0,1),new Vector2(245,-36),new Vector2(470,40));RefreshInventoryState();
        }
        void UnbindInventory(){if(boundInventory!=null)boundInventory.Changed-=RefreshInventoryState;boundInventory=null;}
        public void ShowNotice(string message)
        {
            if(notice==null){notice=Label(transform,"Collection notice","",22,cream,true);notice.gameObject.AddComponent<Shadow>().effectColor=Color.black;Rect(notice.rectTransform,new Vector2(.5f,0),new Vector2(0,narratorNoticeY),new Vector2(1100,64));}
            if(noticeRoutine!=null)StopCoroutine(noticeRoutine);notice.text=message;notice.color=cream;noticeRoutine=StartCoroutine(FadeNotice());
        }
        IEnumerator FadeNotice()
        {
            yield return new WaitForSecondsRealtime(2.4f);
            for(float t=0;t<.35f;t+=Mathf.Min(Time.unscaledDeltaTime,.05f)){if(notice==null)yield break;notice.color=new Color(cream.r,cream.g,cream.b,1-t/.35f);yield return null;}
            if(notice!=null)notice.text="";noticeRoutine=null;
        }
        string InventorySummary()=>"Fragments "+boundInventory.FragmentCount+"/3   ·   Restored "+boundInventory.PlacedCount+"/3   ·   Key "+(boundInventory.HasKey?"found":"missing")+(boundInventory.Contains(FrozenTimePuzzle.MagnifierId)?"   ·   Loupe found":"");
        void RefreshInventoryState()
        {
            if(boundInventory==null)return;
            if(inventoryHud!=null)inventoryHud.text=InventorySummary();if(inventoryProgress!=null)inventoryProgress.text=InventorySummary();
            foreach(var card in inventoryCards.Values)
            {
                bool found=boundInventory.Contains(card.item.itemId),placed=boundInventory.IsPlaced(card.item.itemId);
                card.thumbnail.enabled=found;card.thumbnail.color=placed?new Color(1,1,1,.40f):Color.white;
                card.caption.text=!found?"Not found":placed?"Already restored":"Available";
                card.background.color=placed?new Color(.27f,.21f,.13f):new Color(.34f,.25f,.14f);
            }
        }
        void InventoryCards(Transform parent, bool assembly)
        {
            assemblyCards=assembly;int i=0;
            foreach(var item in boundInventory.DisplayOrder)
            {
                string id=item.itemId;var background=Panel(parent,"Stored painting fragment",new Color(.34f,.25f,.14f));background.raycastTarget=true;
                Rect(background.rectTransform,new Vector2(.5f,.5f),new Vector2((i-1)*(assembly?250:260),assembly?5:0),new Vector2(assembly?220:225,assembly?140:360));
                var art=Panel(background.transform,"Original fragment thumbnail",Color.white);art.sprite=item.fragment.thumbnail;art.preserveAspect=true;
                Rect(art.rectTransform,new Vector2(.5f,.5f),new Vector2(0,assembly?10:12),new Vector2(assembly?95:176,assembly?108:290));
                var caption=Label(background.transform,"Stored fragment state","",assembly?16:20,cream,true);
                Rect(caption.rectTransform,new Vector2(.5f,0),new Vector2(0,assembly?13:23),new Vector2(215,30));
                var button=background.gameObject.AddComponent<Button>();button.targetGraphic=background;
                var colors=button.colors;colors.highlightedColor=new Color(1.25f,1.15f,.93f);colors.pressedColor=new Color(.82f,.73f,.50f);colors.disabledColor=Color.white;button.colors=colors;
                button.onClick.AddListener(()=>{if(session.ActiveMasterpiece!=null)session.ActiveMasterpiece.SelectFragment(id);});
                inventoryCards.Add(id,new InventoryCard{item=item,button=button,background=background,thumbnail=art,caption=caption});i++;
            }
            RefreshInventoryState();
        }
        void KeyIcon(Transform parent,Vector2 offset)
        {
            var icon=Panel(parent,"Antique key icon",Color.clear);Rect(icon.rectTransform,new Vector2(.5f,0),offset,new Vector2(150,55));
            Color tint=boundInventory.HasKey?gold:new Color(.42f,.36f,.27f);
            // Code-native brass key silhouette; no unrelated texture atlas is used as an icon.
            var ring=Panel(icon.transform,"Key bow",tint);Rect(ring.rectTransform,new Vector2(.5f,.5f),new Vector2(-44,0),new Vector2(30,30));
            var hole=Panel(ring.transform,"Key bow opening",new Color(.25f,.18f,.10f));Rect(hole.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(15,15));
            var shaft=Panel(icon.transform,"Key shaft",tint);Rect(shaft.rectTransform,new Vector2(.5f,.5f),new Vector2(-10,0),new Vector2(49,7));
            for(int i=0;i<2;i++){var tooth=Panel(icon.transform,"Key tooth",tint);Rect(tooth.rectTransform,new Vector2(.5f,.5f),new Vector2(5-i*12,-7),new Vector2(7,15));}
            var label=Label(icon.transform,"Key state",boundInventory.HasKey?"Found":"Missing",18,ink,true);Rect(label.rectTransform,new Vector2(.5f,.5f),new Vector2(50,0),new Vector2(80,40));
        }
        public void ShowInventory(InventoryManager inventory)
        {
            BindInventory(inventory);NewModal();
            var veil=Panel(modal.transform,"Inventory veil",new Color(.04f,.025f,.015f,.76f));Stretch(veil.rectTransform);
            var edge=Panel(modal.transform,"Inventory brass edge",gold);Rect(edge.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1000,720));
            var page=Panel(edge.transform,"Inventory parchment",cream);page.sprite=paper;Rect(page.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(984,704));
            var title=Label(page.transform,"Inventory title","Collected curiosities",40,ink,true);Rect(title.rectTransform,new Vector2(.5f,1),new Vector2(0,-57),new Vector2(900,70));
            inventoryProgress=Label(page.transform,"Collection progress","",21,ink,true);Rect(inventoryProgress.rectTransform,new Vector2(.5f,1),new Vector2(0,-111),new Vector2(930,50));
            var cards=Panel(page.transform,"Inventory cards",Color.clear);Rect(cards.rectTransform,new Vector2(.5f,.5f),new Vector2(0,0),new Vector2(900,380));InventoryCards(cards.transform,false);
            KeyIcon(page.transform,new Vector2(-250,70));MagnifierIcon(page.transform,new Vector2(-35,70));CloseButton(page.transform,new Vector2(.5f,0),new Vector2(230,70),"Close inventory · Tab / Esc");
        }
        public void ShowMasterpiece(LostMasterpiecePuzzle puzzle)
        {
            BindInventory(puzzle.inventory);NewModal();
            var header=Panel(modal.transform,"Masterpiece header",new Color(.07f,.045f,.025f,.94f));Rect(header.rectTransform,new Vector2(.5f,1),new Vector2(0,-53),new Vector2(1600,106));
            var title=Label(header.transform,"Restoration title","IV · The Lost Masterpiece",34,cream,true);Rect(title.rectTransform,new Vector2(.5f,.5f),new Vector2(-170,13),new Vector2(1000,46));
            var instructions=Label(header.transform,"Restoration instructions","Select a found fragment below, then click an empty part of the frame.",18,cream,false);Rect(instructions.rectTransform,new Vector2(.5f,.5f),new Vector2(-170,-25),new Vector2(1000,35));
            CloseButton(header.transform,new Vector2(1,.5f),new Vector2(-170,0),"Leave painting · Esc");
            var footer=Panel(modal.transform,"Restoration footer",new Color(.07f,.045f,.025f,.95f));Rect(footer.rectTransform,new Vector2(.5f,0),new Vector2(0,105),new Vector2(1600,210));
            var cards=Panel(footer.transform,"Available fragments",Color.clear);Rect(cards.rectTransform,new Vector2(.5f,.5f),new Vector2(0,8),new Vector2(900,150));InventoryCards(cards.transform,true);
            inventoryProgress=Label(footer.transform,"Restoration progress","",17,gold,true);Rect(inventoryProgress.rectTransform,new Vector2(.5f,1),new Vector2(0,-14),new Vector2(1200,25));
            feedback=Label(footer.transform,"Restoration feedback","",21,cream,true);Rect(feedback.rectTransform,new Vector2(.5f,0),new Vector2(0,21),new Vector2(1350,38));
            foreach(var slot in puzzle.slots)
            {
                var label=Label(modal.transform,"Unrestored canvas label","Empty canvas",17,gold,true);label.gameObject.AddComponent<Shadow>().effectColor=Color.black;paintingLabels.Add(new KeyValuePair<RectTransform,PaintingSlot>(label.rectTransform,slot));
            }
            RefreshInventoryState();SetFeedback(puzzle.Solved?"Puzzle Solved! Fourth digit: 9":"The empty frame awaits its missing pieces.",puzzle.Solved);
        }
        public void SetMasterpieceSelection(string id)
        {
            foreach(var entry in inventoryCards)entry.Value.background.color=entry.Key==id?new Color(.61f,.46f,.24f):new Color(.34f,.25f,.14f);
            if(id!=null)PulseMasterpieceCard(id);
        }
        public void PulseMasterpieceCard(string id){if(inventoryCards.TryGetValue(id,out var card))StartCoroutine(PulseSwatch(card.button.transform));}
        void UpdateMasterpieceUI()
        {
            foreach(var card in inventoryCards.Values)card.button.interactable=assemblyCards&&session.ActiveMasterpiece!=null&&session.ActiveMasterpiece.AcceptingInput&&boundInventory.IsAvailable(card.item.itemId);
            foreach(var label in paintingLabels)
            {
                bool visible=session.ActiveMasterpiece!=null&&!session.IsTransitioning&&!label.Value.IsPlaced;
                label.Key.gameObject.SetActive(visible);if(!visible)continue;
                var screen=session.player.view.WorldToScreenPoint(label.Value.transform.position);label.Key.position=screen;label.Key.sizeDelta=new Vector2(130,35);
            }
        }
        void ClearMasterpieceUI(){inventoryCards.Clear();paintingLabels.Clear();inventoryProgress=null;assemblyCards=false;}
        public void ShowMasterpieceClue()
        {
            NewModal();var veil=Panel(modal.transform,"Restoration note veil",new Color(.04f,.025f,.015f,.76f));Stretch(veil.rectTransform);
            var edge=Panel(modal.transform,"Restoration note brass",gold);Rect(edge.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(850,690));
            var page=Panel(edge.transform,"Restoration parchment",cream);page.sprite=paper;Rect(page.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(834,674));
            var title=Label(page.transform,"Restoration note title","The Lost Masterpiece",40,ink,true);Rect(title.rectTransform,new Vector2(.5f,1),new Vector2(0,-66),new Vector2(760,75));
            var text=Label(page.transform,"Restoration riddle","The masterpiece was torn into three pieces.\n\nTwo fragments remain hidden within this room.\n\nThe last rests inside a locked chest.\n\nFind the key, reunite the fragments, and the painting shall reveal its secret.",26,ink,true);Rect(text.rectTransform,new Vector2(.5f,.5f),new Vector2(0,0),new Vector2(720,390));
            CloseButton(page.transform,new Vector2(.5f,0),new Vector2(0,62),"Fold the note · Esc");
        }
    }
}
