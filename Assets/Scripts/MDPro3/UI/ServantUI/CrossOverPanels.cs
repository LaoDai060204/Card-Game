using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MDPro3.BattleSpirits;
using MDPro3.BattleSpirits.Core;
using MDPro3.Servant;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MDPro3.UI.ServantUI
{
    // Runtime children of the owning prefab inherit its Canvas, lifetime and navigation.
    internal sealed class CrossOverPanels : MonoBehaviour
    {
        private static readonly Color Navy = new Color32(9, 26, 43, 255);
        private static readonly Color Cyan = new Color32(0, 240, 255, 255);
        private static readonly Color Gold = new Color32(255, 215, 0, 255);
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private RectTransform page;
        private int selected;
        private static readonly string[] Opponents = {"Toya","Fiery Duelist","Techwear Duelist","Shadow Duelist","Tactical Duelist","Prismatic Duelist"};
        private static readonly int[] Recipes = {3,0,2,1,2,3};
        private static Texture2D Character(int slot) => Resources.Load<Texture2D>("CrossOverPortraits/"+slot);
        private bool shop;
        private string[] packs;
        private TMP_Text summary;
        private RawImage portrait;
        
        private Button primary;
        private DeckEditorUI editor;
        private int catalogPage, deckPage, focusId;
        private RectTransform details;
        private int previousDeckCount = -1;
        private bool focusedCollection = true;
        private int focusedIndex;
        private Button shelfSelection;
        internal bool DetailOpen => details != null && details.gameObject.activeSelf;
        internal void SelectShelf() => shelfSelection?.Select();
        internal void SelectShop() => primary?.Select();
        private DeckSelectorUI selector;
        private string currentDeck;
        internal void WatchDeck(DeckSelectorUI owner)
        {
            selector=owner;
            var panel=(RectTransform)transform;
            panel.anchorMin=new Vector2(.68f,.16f);
            panel.anchorMax=new Vector2(.98f,.76f);
            currentDeck=null;
        }
        private void Balance()
        {
            string key=Program.instance.deckSelector.lastSelectedDeckItem?.deckName;
            if(string.IsNullOrEmpty(key) || !selector.decks.TryGetValue(key,out var deck))
            { if(page!=null)page.gameObject.SetActive(false); currentDeck=null; return; }
            if(key==currentDeck)return;
            currentDeck=key; Begin(key);
            var cards=deck.Main.Select(code=> BattleCatalog.TryGet(code,out var card)?card:null)
                .Where(card=>card!=null).ToArray();
            Equipment(key,deck.Case,deck.Protector,deck.Field);
            if(cards.Length==0)return;
            float avg=(float)cards.Average(c=>c.cost);
            int spirits=cards.Count(c=>c.IsSpirit), skills=cards.Count(c=>!string.IsNullOrWhiteSpace(c.effectTextEn) && c.effectTextEn != "No printed effects.");
            Bar("Cost Balance  "+avg.ToString("0.0"),avg/Math.Max(1,cards.Max(c=>c.cost)),.73f);
            Bar("Card Balance  "+spirits+" Spirits",(float)spirits/cards.Length,.62f);
            Bar("Skill Balance  "+skills+" with effects",(float)skills/cards.Length,.51f);
        }
        private void Equipment(string deckName,int box,int sleeve,int mat)
        {
            var map=Rect(page,"Equipment diagram",.03f,.015f,.97f,.47f);
            string[] labels={"Deck case","Deck name","Character","Sleeve","Playmat"};
            Texture[] images={
                BattleCosmetics.LoadTexture(BattleCosmetics.GetPath(box.ToString(),Items.ItemType.Case)),
                null,Character(0),BattleCosmetics.LoadTexture(BattleCosmetics.GetPath(sleeve.ToString(),Items.ItemType.Protector)),
                BattleCosmetics.LoadTexture(BattleCosmetics.GetPath(mat.ToString(),Items.ItemType.Mat))
            };
            for(int i=0;i<labels.Length;i++)
            {
                float y=.82f-i*.19f;
                var source=Rect(map,labels[i]+" preview",.03f,y,.40f,y+.16f);
                if(images[i]!=null)
                {
                    var image=source.gameObject.AddComponent<RawImage>();
                    image.texture=images[i]; image.raycastTarget=false;
                }
                else Text(source,i==1?deckName:(i==0?box.ToString():labels[i]),18);
                var line=Rect(map,"Connector",.40f,y+.075f,.57f,y+.085f).gameObject.AddComponent<Image>();
                line.color=i==0?Gold:Cyan;line.raycastTarget=false;
                Text(Rect(map,"Equipment label",.57f,y,.98f,y+.16f),labels[i],20);
            }
        }
        private void Bar(string caption,float value,float y)
        {
            Text(Rect(page,"Metric",.06f,y+.018f,.94f,y+.10f),caption,25);
            Rect(page,"Bar",.08f,y,.08f+.84f*Mathf.Clamp01(value),y+.016f).gameObject.AddComponent<Image>().color=Gold;
        }

        internal static CrossOverPanels Mount(Transform parent, string title)
        {
            var existing = parent.Find(title);
            if (existing != null) return existing.GetComponent<CrossOverPanels>();
            var rect = Rect(parent, title, 0, 0, 1, 1);
            return rect.gameObject.AddComponent<CrossOverPanels>();
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float right, float top)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.layer = parent.gameObject.layer;
            var r = (RectTransform)obj.transform;
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(x,y); r.anchorMax = new Vector2(right,top);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static TMP_Text Text(RectTransform r, string value, float size)
        {
            var label = r.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value; label.fontSizeMax = size; label.fontSizeMin = 14;
            label.enableAutoSizing = true; label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white; label.raycastTarget = false;
            return label;
        }

        internal static Button ActionButton(Transform parent, string caption, float x, float y, float right, float top, Action click, Color color)
        {
            var r = Rect(parent, caption, x,y,right,top);
            var image = r.gameObject.AddComponent<CrossOverPlate>();
            image.color = Color.Lerp(Navy, color, .24f);
            var outline = r.gameObject.AddComponent<Outline>();
            outline.effectColor = color; outline.effectDistance = new Vector2(2,-2);
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => click());
            Text(Rect(r, "Label", .03f, .03f, .97f, .97f), caption, 32);
            return button;
        }

        private void Begin(string title)
        {
            if (page != null) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            ReleaseArt();
            page = Rect(transform, title, 0,0,1,1);
            page.gameObject.AddComponent<Image>().color = Navy;
            var lattice=Rect(page,"Triangular lattice",0,0,1,1).gameObject.AddComponent<CrossOverLattice>();
            lattice.color=new Color32(0,240,255,23); lattice.raycastTarget=false;
            Text(Rect(page,"Title",.04f,.87f,.95f,.98f),title,50);
        }

        private Texture2D ReadArt(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var image = new Texture2D(2,2);
            if (!image.LoadImage(File.ReadAllBytes(path), true)) { Destroy(image); return null; }
            var id=Path.GetFileNameWithoutExtension(path);
            if (BattleCatalog.TryGet(id,out var card) && string.Equals(card.artKind,"illustration",StringComparison.OrdinalIgnoreCase) &&
                string.Equals(BattleCatalog.CardImagePath(id),path,StringComparison.Ordinal))
            {
                var raw=image;
                try { image=CardBuilderBattleSpirits.Build(new BSCardData(card),raw); }
                finally { Destroy(raw); }
            }
            textures.Add(image);
            return image;
        }

        private void ReleaseArt()
        {
            foreach (var item in textures) if (item != null) Destroy(item);
            textures.Clear();
        }
        private void OnDestroy() => ReleaseArt();

        internal void FreeBattle()
        {
            shop = false; Begin("FREE BATTLE");
            var bots = SoloSelector.bots;
            portrait = Rect(page,"Opponent portrait",.05f,.25f,.37f,.86f).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            summary = Text(Rect(page,"Deck and difficulty",.03f,.08f,.39f,.25f),"",30);
            // Six character slots may share a legal 40-card recipe.
            var palette = new[] { Color.red, new Color(.75f,.3f,1), Color.green, Color.yellow, Color.blue, Color.white };
            for (int i=0; i<Opponents.Length && bots.Count>0; i++)
            {
                int index = i;
                float x = .42f + (i%3)*.185f, y = .52f - (i/3)*.23f;
                string title = Opponents[index];
                var tile=ActionButton(page,title,x,y,x+.17f,y+.20f,() => SelectBot(index),palette[i]);
                var tilePortrait=Rect(tile.transform,"Portrait",.10f,.23f,.90f,.98f).gameObject.AddComponent<RawImage>();
                tilePortrait.texture=Character(index); tilePortrait.raycastTarget=false;
                var label=tile.GetComponentInChildren<TMP_Text>(); label.rectTransform.anchorMax=new Vector2(.97f,.25f);
            }
            primary = ActionButton(page,"START BATTLE",.62f,.06f,.96f,.19f,
                () => Program.instance.solo.StartAIForSolo(Recipes[selected] % SoloSelector.bots.Count,false),Gold);
            primary.interactable = bots.Count > 0;
            if (primary.interactable) { SelectBot(Mathf.Clamp(selected,0,Opponents.Length-1)); primary.Select(); }
        }

        private void SelectBot(int index)
        {
            selected = index;
            var bot = SoloSelector.bots[Recipes[index] % SoloSelector.bots.Count];
            summary.text = Opponents[index] + "\n" + bot.name + "\n" + (bot.flags.Contains("Expert") ? "★★★★★" : "★★★☆☆");
            portrait.texture = Character(index);
            portrait.color = Color.white;
        }

        internal void BoosterShop()
        {
            shop = true;
            packs = BattleCatalog.Cards.Select(c => c.setId).Where(id => !string.IsNullOrEmpty(id)).Distinct().OrderBy(id => id).ToArray();
            if (packs.Length == 0) return;
            selected = Mathf.Clamp(selected,0,packs.Length-1);
            Begin("BOOSTER PACK");
            Text(Rect(page,"Select",.02f,.22f,.10f,.78f),"S\nE\nL\nE\nC\nT",32);
            for (int offset=-1;offset<=1;offset++)
            {
                int index = (selected+offset+packs.Length)%packs.Length;
                float x = .16f+(offset+1)*.25f;
                ActionButton(page,packs[index],x,.26f,x+.22f,.78f,() => { selected=index; BoosterShop(); },offset==0?Gold:Cyan);
            }
            primary = ActionButton(page,"OPEN 5 CARDS",.33f,.05f,.75f,.19f,OpenPack,Gold);
            primary.Select();
        }

        private void OpenPack()
        {
            if (!shop) return;
            var pool = BattleCatalog.Cards.Where(c => c.setId == packs[selected]).ToArray();
            if (pool.Length == 0) return;
            shop = false; Begin("PACK OPENING");
            for (int i=0;i<5;i++)
            {
                var card = pool[UnityEngine.Random.Range(0,pool.Length)];
                string key = "CrossOver.Collection."+card.id;
                PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(key)+1);
                float x = .02f+i*.195f;
                var rect = Rect(page,card.id,x,.26f,x+.18f,.78f);
                var face = rect.gameObject.AddComponent<RawImage>();
                face.texture = ReadArt(BattleCatalog.CardImagePath(card.id));
                var glow = rect.gameObject.AddComponent<Outline>();
                glow.effectColor = i==2?Gold:Cyan; glow.effectDistance = new Vector2(4,-4);
                Text(Rect(page,"Name",x,.18f,x+.18f,.26f),card.DisplayName,22);
            }
            PlayerPrefs.Save();
            primary = ActionButton(page,"RETURN TO PACKS",.34f,.04f,.73f,.15f,BoosterShop,Cyan);
            primary.Select();
        }

        internal void OpenShelves(DeckEditorUI owner)
        {
            editor = owner;
            var root = (RectTransform)transform;
            root.anchorMin = new Vector2(.01f,.1f);
            root.anchorMax = new Vector2(.99f,.86f);
            focusedCollection = true;
            focusedIndex = catalogPage * 8;
            RedrawDeck();
        }

        private void RedrawDeck()
        {
            shelfSelection = null;
            Begin("ALL CARDS");
            var codes = editor.DeckView.cards == null ? new List<int>() : editor.DeckView.GetAllCardCodes();
            previousDeckCount = codes.Count;
            catalogPage = Shelf(BattleCatalog.Cards.Select(c=>c.numericId).ToList(),catalogPage,true);
            deckPage = Shelf(codes,deckPage,false);
            Text(Rect(page,"Deck count",.04f,.39f,.30f,.49f),"DECK  "+codes.Count+"/40",30);
            Text(Rect(page,"Controls",.04f,.00f,.94f,.08f),"LB / RB   All Cards      ZL / ZR   Deck      Y   Detail",21);
            details = Rect(page,"Card details",0,.1f,.33f,.98f);
            details.gameObject.AddComponent<Image>().color = Navy;
            details.gameObject.SetActive(false);
            SelectShelf();
        }

        private int Shelf(List<int> codes, int index, bool collection)
        {
            const int perPage = 8;
            int max = Math.Max(0,(codes.Count-1)/perPage);
            index = Mathf.Clamp(index,0,max);
            float y = collection ? .52f : .11f;
            ActionButton(page,"‹",.005f,y,.045f,y+.27f,()=>MoveShelf(collection,-1),Cyan);
            ActionButton(page,"›",.955f,y,.995f,y+.27f,()=>MoveShelf(collection,1),Cyan);
            var viewport=Rect(page,collection?"All cards viewport":"Deck viewport",.05f,y,.95f,y+.29f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var inputSurface=viewport.gameObject.AddComponent<Image>();
            inputSurface.color=Color.clear;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;
            scroll.horizontal=true; scroll.vertical=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            int slots=Math.Max(perPage,codes.Count);
            var strip=Rect(viewport,"Cards",0,0,(float)slots/perPage,1);
            strip.pivot=new Vector2(0,.5f);
            scroll.content=strip;
            var faces=new RawImage[codes.Count];
            var definitions=new CardDefinition[codes.Count];
            for(int i=0;i<codes.Count;i++)
            {
                int code=codes[i];
                if(!BattleCatalog.TryGet(code,out var card)) continue;
                definitions[i]=card;
                float x=(float)i/slots;
                var btn=ActionButton(strip,card.DisplayName,x,.01f,x+.97f/slots,.99f,()=>
                {
                    focusId=code;
                    var native=MDPro3.Duel.YGOSharp.CardsManager.Get(code);
                    if(collection) editor.AddCard(native); else editor.RemoveCard(native);
                    RedrawDeck();
                },collection?Cyan:Gold);
                var art=Rect(btn.transform,"Face",.02f,.02f,.98f,.98f).gameObject.AddComponent<RawImage>();
                art.raycastTarget=false; art.color=Color.clear; faces[i]=art;
                int slot = i;
                if (collection == focusedCollection && slot == Mathf.Clamp(focusedIndex, 0, codes.Count-1)) shelfSelection = btn;
                btn.gameObject.AddComponent<CrossOverFocus>().OnFocus = () =>
                {
                    focusId = code;
                    focusedIndex = slot;
                    focusedCollection = collection;
                    shelfSelection = btn;
                    if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == btn.gameObject && codes.Count > perPage)
                    {
                        int first = Mathf.RoundToInt(scroll.horizontalNormalizedPosition * (codes.Count - perPage));
                        if (slot < first || slot >= first + perPage)
                        {
                            int visibleStart = Mathf.Clamp(slot < first ? slot : slot - perPage + 1, 0, codes.Count - perPage);
                            scroll.horizontalNormalizedPosition = (float)visibleStart / (codes.Count - perPage);
                        }
                    }
                };
            }
            void Visible(float normalized)
            {
                int first=Mathf.FloorToInt(Mathf.Clamp01(normalized)*Math.Max(0,codes.Count-perPage));
                for(int i=0;i<faces.Length;i++)
                {
                    var face=faces[i]; if(face==null)continue;
                    if(i<first-1||i>first+perPage)
                    {
                        if(face.texture is Texture2D old) { face.texture=null; textures.Remove(old); Destroy(old); }
                        face.color=Color.clear; continue;
                    }
                    if(face.texture==null) face.texture=ReadArt(BattleCatalog.CardImagePath(definitions[i].id));
                    face.color=face.texture==null?Color.clear:Color.white;
                }
            }
            Canvas.ForceUpdateCanvases();
            float position=codes.Count<=perPage?0:Mathf.Clamp01((float)(index*perPage)/(codes.Count-perPage));
            scroll.horizontalNormalizedPosition=position;
            Visible(position);
            scroll.onValueChanged.AddListener(v=>Visible(v.x));
            return index;
        }

        private void MoveShelf(bool collection,int delta)
        {
            int count = collection ? BattleCatalog.Cards.Count : previousDeckCount;
            int next = Mathf.Clamp((collection ? catalogPage : deckPage) + delta, 0, Mathf.Max(0, (count - 1) / 8));
            focusedCollection = collection || count == 0;
            focusedIndex = count == 0 ? catalogPage * 8 : next * 8;
            if(collection) catalogPage=next; else deckPage=next;
            RedrawDeck();
        }

        private void ToggleDetail()
        {
            if(DetailOpen) { details.gameObject.SetActive(false); SelectShelf(); return; }
            if(!BattleCatalog.TryGet(focusId,out var card)) card=BattleCatalog.Cards.FirstOrDefault();
            if(card==null)return;
            details.gameObject.SetActive(true);
            if (editor.CardDetailView != null)
            {
                var inspector = details.GetComponentInChildren<CardDetailView>(true);
                if (inspector == null)
                {
                    inspector = Instantiate(editor.CardDetailView, details, false);
                    var rect = (RectTransform)inspector.transform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    rect.localScale = Vector3.one;
                }
                inspector.gameObject.SetActive(true);
                inspector.ShowCard(MDPro3.Duel.YGOSharp.CardsManager.Get(card.numericId));
                return;
            }
            var label=details.GetComponentInChildren<TMP_Text>();
            if(label==null) label=Text(Rect(details,"Inspection",.04f,.05f,.96f,.95f),"",27);
            label.text=card.DisplayName+"\n"+card.id+"\n"+card.effectTextEn;
        }

        private void Update()
        {
            if(selector!=null) { Balance(); return; }
            if (editor != null && editor.DeckView.deckLoaded && editor.DeckView.cards != null &&
                editor.DeckView.cards.Count != previousDeckCount) RedrawDeck();
        }

        internal bool HandleDeckInput()
        {
            if (editor == null || !isActiveAndEnabled) return false;
            if (UserInput.WasGamepadButtonNorthPressed || (DetailOpen && UserInput.WasCancelPressed)) ToggleDetail();
            else if (DetailOpen) return true;
            else if (UserInput.WasLeftShoulderPressed) MoveShelf(true,-1);
            else if (UserInput.WasRightShoulderPressed) MoveShelf(true,1);
            else if (UserInput.WasLeftTriggerPressed) MoveShelf(false,-1);
            else if (UserInput.WasRightTriggerPressed) MoveShelf(false,1);
            else return false;
            return true;
        }

        internal bool HandleShopInput()
        {
            if (packs == null || packs.Length == 0 || !isActiveAndEnabled) return false;
            if (!shop)
            {
                if (!UserInput.WasCancelPressed && !UserInput.MouseRightDown) return false;
                BoosterShop();
                return true;
            }
            int delta = UserInput.WasLeftShoulderPressed ? -1 : UserInput.WasRightShoulderPressed ? 1 : 0;
            if (delta == 0) return false;
            selected = (selected + delta + packs.Length) % packs.Length;
            BoosterShop();
            return true;
        }
    }

    internal sealed class CrossOverFocus : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler, UnityEngine.EventSystems.IPointerEnterHandler
    {
        internal Action OnFocus;
        public void OnSelect(UnityEngine.EventSystems.BaseEventData data) => OnFocus?.Invoke();
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData data) => OnFocus?.Invoke();
    }
}
