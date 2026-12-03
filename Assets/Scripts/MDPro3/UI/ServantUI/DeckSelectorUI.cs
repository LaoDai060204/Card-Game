using MDPro3.BattleSpirits;
using System.CodeDom;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MDPro3.Servant;
using static MDPro3.Servant.DeckSelector;
using static UnityEngine.Rendering.DebugUI;
using System.Collections.Generic;
using MDPro3.Duel.YGOSharp;
using DG.Tweening;
using MDPro3.Net;
using System.Text;
using System;
using UnityEngine.AddressableAssets;
using System.IO;
using System.Linq;
using MDPro3.UI.PropertyOverride;

namespace MDPro3.UI.ServantUI
{
    public class DeckSelectorUI : ServantUI
    {
        private int printGeneration;

        #region Elements

        private const string LABEL_SR = "ScrollRect";
        private ScrollRect m_ScrollRect;
        private ScrollRect ScrollRect =>
            m_ScrollRect = m_ScrollRect != null ? m_ScrollRect
            : Manager.GetElement<ScrollRect>(LABEL_SR);

        private const string LABEL_IPT = "InputField";
        private TMP_InputField m_Input;
        private TMP_InputField Input =>
            m_Input = m_Input != null ? m_Input
            : Manager.GetElement<TMP_InputField>(LABEL_IPT);

        private const string LABEL_TXT_DECKNUMVALUE = "TextDeckNumValue";
        private TextMeshProUGUI m_TextDeckNumValue;
        private TextMeshProUGUI TextDeckNumValue =>
            m_TextDeckNumValue = m_TextDeckNumValue != null ? m_TextDeckNumValue
            : Manager.GetElement<TextMeshProUGUI>(LABEL_TXT_DECKNUMVALUE);

        private const string LABEL_STG_PICKUPCARD = "TogglePickupCard";
        private SelectionToggle m_TogglePickupCard;
        public SelectionToggle TogglePickupCard =>
            m_TogglePickupCard = m_TogglePickupCard != null ? m_TogglePickupCard
            : Manager.GetElement<SelectionToggle>(LABEL_STG_PICKUPCARD);

        private const string LABEL_SBN_ONLINE = "ButtonOnline";
        private SelectionButton m_ButtonOnline;
        public SelectionButton ButtonOnline =>
            m_ButtonOnline = m_ButtonOnline != null ? m_ButtonOnline
            : Manager.GetElement<SelectionButton>(LABEL_SBN_ONLINE);

        private const string LABEL_RT_HEADER = "Header";
        private RectTransform m_Header;
        private RectTransform Header => 
            m_Header = m_Header != null ? m_Header
            : Manager.GetElement<RectTransform>(LABEL_RT_HEADER);

        private const string LABEL_RT_FOOTER = "Footer";
        private RectTransform m_Footer;
        private RectTransform Footer =>
            m_Footer = m_Footer != null ? m_Footer
            : Manager.GetElement<RectTransform>(LABEL_RT_FOOTER);

        private const string LABEL_SBN_TYPE = "ButtonType";
        private SelectionButton m_ButtonType;
        public SelectionButton ButtonType =>
            m_ButtonType = m_ButtonType != null ? m_ButtonType
            : Manager.GetElement<SelectionButton>(LABEL_SBN_TYPE);

        private const string LABEL_SBN_DELETE = "ButtonDelete";
        private SelectionButton m_ButtonDelete;
        private SelectionButton ButtonDelete =>
            m_ButtonDelete = m_ButtonDelete != null ? m_ButtonDelete
            : Manager.GetElement<SelectionButton>(LABEL_SBN_DELETE);

        private const string LABEL_SBN_CANCEL = "ButtonCancel";
        private SelectionButton m_ButtonCancel;
        private SelectionButton ButtonCancel =>
            m_ButtonCancel = m_ButtonCancel != null ? m_ButtonCancel
            : Manager.GetElement<SelectionButton>(LABEL_SBN_CANCEL);

        private const string LABEL_SBN_CONFIRM = "ButtonConfirm";
        private SelectionButton m_ButtonConfirm;
        private SelectionButton ButtonConfirm =>
            m_ButtonConfirm = m_ButtonConfirm != null ? m_ButtonConfirm
            : Manager.GetElement<SelectionButton>(LABEL_SBN_CONFIRM);

        #endregion

        public SuperScrollView superScrollView;
        public string deckType = string.Empty;
        private string selectedType;
        public Dictionary<string, Deck> decks = new();
        public bool buttonLayoutSwitching;
        public static string deckInUse;

        public override void ShowEvent()
        {
            base.ShowEvent();
            CrossOverPanels.Mount(transform,"CrossOver Deck Balance").WatchDeck(this);

            switch (condition)
            {
                case Condition.ForEdit:
                    ButtonOnline.gameObject.SetActive(true);
                    Title.text = InterString.Get("DECK");
                    break;
                case Condition.ForDuel:
                    ButtonOnline.gameObject.SetActive(false);
                    Title.text = InterString.Get("Select Deck");
                    break;
                case Condition.ForSolo:
                    ButtonOnline.gameObject.SetActive(false);
                    Title.text = InterString.Get("Select Deck");
                    break;
                case Condition.MyCard:
                    ButtonOnline.gameObject.SetActive(false);
                    Title.text = InterString.Get("Select Deck");
                    break;
            }

            ShowDefaultButtons();
        }

        public override void AfterShowEvent()
        {
            base.AfterShowEvent();
            RefreshList();
        }

        protected override void AfterHideEvent()
        {
            base.AfterHideEvent();
            printGeneration++;

            Config.Save();
            TogglePickupCard.SetToggleOff();
            superScrollView?.Clear();
        }

        public void RefreshList()
        {
            BattleDeckStorage.EnsureInitialized();
            if (!Directory.Exists(GetCurrentTypePath())) deckType = string.Empty;
            decks.Clear();
            ShowDefaultButtons();
            TogglePickupCard.SetToggleOff();
            ButtonType.SetButtonText(GetTypeName());

            if (!Directory.Exists(BattleDeckStorage.DeckDirectory))
                Directory.CreateDirectory(BattleDeckStorage.DeckDirectory);
            var path = GetCurrentTypePath();
            var files = Directory.GetFiles(path, "*.ydk");
            var fileList = files.ToList();
            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                fileName = fileName[..^4];
                if (fileName == Config.GetConfigDeckName(false))
                {
                    fileList.Remove(file);
                    fileList.Insert(0, file);
                    break;
                }
            }
            foreach (var deck in fileList)
            {
                var name = Path.GetFileName(deck);
                name = name[..^4];
                decks.Add(name, new Deck(deck));
            }

            Print(Input.text);
        }

        public void ActivateInputField()
        {
            Input.ActivateInputField();
        }

        public void Print(string search = "")
        {
            int generation = ++printGeneration;
            var matchingDecks = decks.Where(deck => deck.Key.IndexOf(search ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            SwitchToDefaultLayout();

            superScrollView?.Clear();

            var handle = Addressables.LoadAssetAsync<GameObject>("UI/ItemDeck.prefab");
            handle.Completed += (result) =>
            {
                if (this == null || generation != printGeneration || !gameObject.activeInHierarchy || result.Result == null)
                {
                    Addressables.Release(handle);
                    return;
                }
                var itemWidth = PropertyOverrider.NeedMobileLayout() ? 336f : 260f;
                var itemHeight = PropertyOverrider.NeedMobileLayout() ? 300f : 232f;
                var space = PropertyOverrider.NeedMobileLayout() ? 30f : 24f;
                var bottomPadding = (PropertyOverrider.NeedMobileLayout() ? 196f : 150f) - space;
                superScrollView = new SuperScrollView(
                    -1,
                    itemWidth + space,
                    itemHeight + space,
                    10,
                    bottomPadding,
                    result.Result,
                    ItemOnListRefresh,
                    Manager.GetElement<ScrollRect>("ScrollRect"));
                List<string[]> tasks = new() { new string[8] { string.Empty, "0", "0", "0", "0", "0", "0", string.Empty } };
                foreach (var deck in matchingDecks)
                {
                    var task = new string[8]
                    {
                        deck.Key,
                        deck.Value.Case.ToString(),
                        "0", "0", "0",
                        deck.Value.Protector.ToString(),
                        "0",//For Delete
                        deck.Value.deckId
                    };
                    if (deck.Value.Pickup.Count > 0)
                        task[2] = deck.Value.Pickup[0].ToString();
                    if (deck.Value.Pickup.Count > 1)
                        task[3] = deck.Value.Pickup[1].ToString();
                    if (deck.Value.Pickup.Count > 2)
                        task[4] = deck.Value.Pickup[2].ToString();
                    tasks.Add(task);
                }
                superScrollView.Print(tasks);
                Program.instance.deckSelector.lastSelectedDeckItem = superScrollView.items.Count > 0
                    ? superScrollView.GetItemByIndex(0) as SelectionToggle_Deck : null;
                if (Cursor.lockState == CursorLockMode.Locked)
                    Program.instance.deckSelector.Select();
                UpdateDeckNum();
            };
        }

        private void ItemOnListRefresh(string[] task, GameObject item)
        {
            var handler = item.GetComponent<SelectionToggle_Deck>();
            handler.deckName = task[0];
            handler.deckCase = int.Parse(task[1]);
            handler.card0 = int.Parse(task[2]);
            handler.card1 = int.Parse(task[3]);
            handler.card2 = int.Parse(task[4]);
            handler.protector = task[5];
            handler.isOn = task[6] != "0";
            handler.Refresh();
        }

        public bool PickupShowing
        {
            get { return m_pickupShowing; }
            set
            {
                m_pickupShowing = value;
                DeckHover();
            }
        }
        private bool m_pickupShowing = false;
        public void DeckHover()
        {
            if (superScrollView == null)
                return;

            foreach (var item in superScrollView.items)
            {
                if (item.gameObject == null)
                    continue;
                var handler = item.gameObject.GetComponent<SelectionToggle_Deck>();

                if (PickupShowing)
                    handler.ShowPickup(true);
                else
                    handler.HidePickup(true);
            }
        }

        public void DeckCreate()
        {
            SwitchToDefaultLayout();
            var selections = new List<string>()
            {
                "Enter a Battle Spirits deck name. A Battle Spirits deck JSON in your clipboard will be imported.",
                string.Empty
            };
            UIManager.ShowPopupInput(selections, DeckCheck, null, TmpInputValidation.ValidationType.Path);
        }

        private void DeckCheck(string deckName)
        {
            var path = GetDeckPath(deckName);

            if (File.Exists(path))
            {
                deckInUse = deckName;
                List<string> tasks = new()
                {
                    InterString.Get("Deck name already exists"),
                    InterString.Get("A file with this deck name already exists. Overwrite it?"),
                    InterString.Get("Overwrite"),
                    InterString.Get("Cancel")
                };
                DOTween.To(v => { }, 0, 0, 0.6f).OnComplete(() =>
                {
                    UIManager.ShowPopupYesOrNo(tasks, DeckFileCreateWithName, null);
                });
            }
            else
                DeckFileCreate(deckName);
        }

        private void DeckFileCreateWithName()
        {
            DeckFileCreate(deckInUse);
        }

        private void DeckFileCreate(string deckName)
        {
            try
            {
                var native = new Deck { type = deckType };
                var clipboard = GUIUtility.systemCopyBuffer;
                if (!string.IsNullOrWhiteSpace(clipboard) && clipboard.TrimStart().StartsWith("{", StringComparison.Ordinal))
                {
                    var imported = JsonUtility.FromJson<MDPro3.BattleSpirits.Core.DeckDefinition>(clipboard);
                    if (imported != null && imported.cards != null)
                        foreach (var id in imported.cards)
                            if (BattleCatalog.TryGet(id, out _)) native.Main.Add(BattleCatalog.GetNumericId(id));
                }
                if (!native.Save(deckName, DateTime.UtcNow)) throw new IOException("Could not save Battle Spirits deck.");
                Config.SetConfigDeck(deckName, true);
                RefreshList();
            }
            catch (Exception e) { Debug.LogException(e); MessageManager.Cast("Could not create Battle Spirits deck."); }
        }

        private void DeleteOnlineDecks(List<string> ids)
        {
            // Local Battle Spirits decks never use the former YGO account service.
        }

        public void OnOnlineDeckView()
        {
            MessageManager.Toast("Battle Spirits decks are stored locally on this device.");
        }

        public void OnShowPickup()
        {
            PickupShowing = true;
        }

        public void OnHidePickup()
        {
            PickupShowing = false;
        }

        #region Deck Type

        public void OnType()
        {
            var folders = GetAllDeckTypes();
            var types = new List<string>
            {
                InterString.Get("Deck Grouping"),
                InterString.Get("Colored options are function options; white options are deck groups."),
                "g:" + InterString.Get("Create New Group"),
                "r:" + InterString.Get("Delete Group"),
                "b:" + InterString.Get("Rename Group"),
                "b:" + InterString.Get("Move to Group"),
                "b:" + InterString.Get("Copy to Group"),
                InterString.Get("Default Group")
            };
            types.AddRange(folders);

            UIManager.ShowPopupSelection(types, OnTypeChange, null);
        }

        private void OnTypeChange()
        {
            var button = UnityEngine.EventSystems.EventSystem.current.
                currentSelectedGameObject.GetComponent<SelectionButton>();
            var color = button.GetButtonTextColor();
            string selected = button.GetButtonText();

            if(color != Color.white)
            {
                if (selected == InterString.Get("Create New Group"))
                    AddDeckType();
                if (selected == InterString.Get("Delete Group"))
                    RemoveDeckType();
                if (selected == InterString.Get("Rename Group"))
                    RenameDeckType();
                if (selected == InterString.Get("Move to Group"))
                    MoveToType();
                if (selected == InterString.Get("Copy to Group"))
                    CopyToType();
                return;
            }

            var type = selected;
            if(selected == InterString.Get("Default Group"))
                type = string.Empty;
            deckType = type;
            RefreshList();
        }

        private void AddDeckType()
        {
            var selections = new List<string>()
                {
                    InterString.Get("Add New Deck Group"),
                    string.Empty
                };
            UIManager.ShowPopupInput(selections, AddDeckType, null, TmpInputValidation.ValidationType.Path);
        }

        private void AddDeckType(string type)
        {
            if(type == string.Empty)
                return;

            var path = BattleDeckStorage.DeckDirectory + type + "/";
            if (Directory.Exists(path))
            {
                MessageManager.Cast(InterString.Get("This group already exists!"));
                return;
            }
            Directory.CreateDirectory(path);
            deckType = type;
            RefreshList();
        }

        private void RemoveDeckType()
        {
            var folders = GetAllDeckTypes();
            var types = new List<string>
            {
                InterString.Get("Delete Group"),
                string.Empty,
            };
            types.AddRange(folders);
            UIManager.ShowPopupSelection(types, DeleteDeckType, null);
        }

        private void DeleteDeckType()
        {
            var type = UnityEngine.EventSystems.EventSystem.current.
                currentSelectedGameObject.GetComponent<SelectionButton>().GetButtonText();
            var path = BattleDeckStorage.DeckDirectory + type + "/";
            if (!Directory.Exists(path))
                return;
            var files = Directory.GetFiles(path, "*.ydk");
            if(files.Length > 0)
            {
                var selections = new List<string>
                {
                    InterString.Get("Delete Group"),
                    InterString.Get("This deck category contains [?] decks. Are you sure you want to delete it?", files.Length.ToString()),
                    InterString.Get("Confirm"),
                    InterString.Get("Cancel")
                };
                UIManager.ShowPopupYesOrNo(selections, () => DeleteDeckType(type), null);
            }
            else
            {
                DeleteDeckType(type);
            }
        }

        private void DeleteDeckType(string type)
        {
            var path = BattleDeckStorage.DeckDirectory + type + "/";
            DeleteOnlineDecks(GetAllDeckIds(path));
            var files = Directory.GetFiles(path, "*.ydk");
            foreach (var file in files)
                File.Delete(file);
            Directory.Delete(path);
            if (deckType == type)
                deckType = string.Empty;
            RefreshList();
        }

        private List<string> GetAllDeckIds(string dir)
        {
            var value = new List<string>();
            var files = Directory.GetFiles(dir, "*.ydk");
            foreach (var file in files)
            {
                var deck = new Deck(file);
                value.Add(deck.deckId);
                Debug.Log("--: " + deck.deckId);
            }

            return value;
        }

        private void RenameDeckType()
        {
            var folders = GetAllDeckTypes();
            var types = new List<string>
            {
                InterString.Get("Rename Group"),
                string.Empty,
            };
            types.AddRange(folders);
            UIManager.ShowPopupSelection(types, RenameType, null);
        }

        private void RenameType()
        {
            selectedType = UnityEngine.EventSystems.EventSystem.current.
                currentSelectedGameObject.GetComponent<SelectionButton>().GetButtonText();
            var selections = new List<string>()
                {
                    InterString.Get("Rename Group"),
                    selectedType
                };
            UIManager.ShowPopupInput(selections, CheckRenamedDeckType, null, TmpInputValidation.ValidationType.Path);
        }

        private void CheckRenamedDeckType(string newType)
        {
            if (newType == selectedType)
                return;
            var allTypes = GetAllDeckTypes();
            bool exists = allTypes.Any(type=> type != selectedType && type == newType);
            if (exists)
            {
                MessageManager.Cast(InterString.Get("This group already exists!"));
                return;
            }

            var path = BattleDeckStorage.DeckDirectory + selectedType;
            var newPath = BattleDeckStorage.DeckDirectory + newType;
            Directory.Move(path, newPath);
            var files = Directory.GetFiles(newPath, "*.ydk");

            foreach (var file in files)
            {
                var deck = new Deck(file)
                {
                    type = newType
                };
                deck.Save(Path.GetFileNameWithoutExtension(file), DateTime.UtcNow, true, false);
            }

            deckType = newType;
            RefreshList();
        }

        private void MoveToType()
        {
            var folders = GetAllDeckTypes(deckType);
            var types = new List<string>
            {
                InterString.Get("Move to Group"),
                string.Empty
            };
            if (deckType != string.Empty)
                types.Add(InterString.Get("Default Group"));
            types.AddRange(folders);
            UIManager.ShowPopupSelection(types, OnMoveToType, null);
        }

        private void CopyToType()
        {
            var folders = GetAllDeckTypes(deckType);
            var types = new List<string>
            {
                InterString.Get("Copy to Group"),
                string.Empty
            };
            if (deckType != string.Empty)
                types.Add(InterString.Get("Default Group"));
            types.AddRange(folders);
            UIManager.ShowPopupSelection(types, OnCopyToType, null);
        }

        private string GetCurrentTypePath()
        {
            if (deckType == string.Empty)
                return BattleDeckStorage.DeckDirectory;
            else
                return BattleDeckStorage.DeckDirectory + deckType + "/";
        }

        private string GetTypeName(string type)
        {
            if(type == string.Empty)
                return InterString.Get("Default Group");
            else
                return type;
        }

        private string GetTypeName()
        {
            return GetTypeName(deckType);
        }

        private string GetTypePath(string type)
        {
            if (type == string.Empty)
                return BattleDeckStorage.DeckDirectory;
            else
                return BattleDeckStorage.DeckDirectory + $"{type}/";
        }

        private string GetDeckPath(string deckName, string type)
        {
            return GetTypePath(type) + deckName + Program.EXPANSION_YDK;
        }

        private string GetDeckPath(string deckName)
        {
            return GetDeckPath(deckName, deckType);
        }

        private string[] GetAllDeckTypes(string excludeType = null)
        {
            var folders = Directory.GetDirectories(BattleDeckStorage.DeckDirectory);
            var types = folders.Select(f => Path.GetFileName(f)).ToArray();
            if(excludeType != null)
                types = types.Where(t => t != excludeType).ToArray();
            return types;
        }

        #endregion

        #region Delete Deck

        public void OnDelete()
        {
            if (buttonLayoutSwitching) return;
            SwitchButtonLayouts(LayoutType.Delete);
        }

        private void OnDeleteConfirm()
        {
            if (buttonLayoutSwitching) return;

            var deleteIndexs = new List<int>();
            var deleteIds = new List<string>();
            for (int i = 0; i < superScrollView.items.Count; i++)
                if (superScrollView.items[i].args[6] != "0")
                {
                    File.Delete(GetDeckPath(superScrollView.items[i].args[0]));
                    deleteIndexs.Add(i);
                    deleteIds.Add(superScrollView.items[i].args[7]);
                }
            var lastSelect = Program.instance.deckSelector.lastSelectedDeckItem != null ? Program.instance.deckSelector.lastSelectedDeckItem.index : 0;
            int removedCount = 0;
            for (int i = 0; i < deleteIndexs.Count; i++)
            {
                superScrollView.RemoveAt(deleteIndexs[i] - removedCount);
                removedCount++;
            }
            Program.instance.deckSelector.lastSelectedDeckItem = superScrollView.GetItemByIndex(Mathf.Clamp(lastSelect, 0, superScrollView.items.Count - 1)) as SelectionToggle_Deck;
            if (Cursor.lockState == CursorLockMode.Locked)
                Program.instance.deckSelector.Select();
            DeleteOnlineDecks(deleteIds);

            SwitchToDefaultLayout();
            UpdateDeckNum();
        }

        #endregion

        #region Move Deck to Type

        private void OnMoveToType()
        {
            if (buttonLayoutSwitching) return;
            selectedType = UnityEngine.EventSystems.EventSystem.current.
                currentSelectedGameObject.GetComponent<SelectionButton>().GetButtonText();
            if(selectedType == InterString.Get("Default Group"))
                selectedType = string.Empty;
            SwitchButtonLayouts(LayoutType.MoveToType);
        }

        private void OnMoveToTypeConfirm()
        {
            if (buttonLayoutSwitching) return;

            var moveIndexs = new List<int>();
            for (int i = 0; i < superScrollView.items.Count; i++)
                if (superScrollView.items[i].args[6] != "0")
                {
                    var filePath = GetDeckPath(superScrollView.items[i].args[0]);
                    var newPath = GetDeckPath(superScrollView.items[i].args[0], selectedType);
                    if(File.Exists(newPath))
                    {
                        MessageManager.Cast(InterString.Get("Operation failed: a deck with the same name already exists in the target group: \"[?]\".", superScrollView.items[i].args[0]));
                        continue;
                    }

                    var deck = new Deck(filePath)
                    {
                        type = selectedType
                    };
                    if (!deck.Save(superScrollView.items[i].args[0], DateTime.UtcNow, true, false)) continue;
                    File.Delete(filePath);
                    moveIndexs.Add(i);
                }
            var lastSelect = Program.instance.deckSelector.lastSelectedDeckItem != null ? Program.instance.deckSelector.lastSelectedDeckItem.index : 0;
            int removedCount = 0;
            for (int i = 0; i < moveIndexs.Count; i++)
            {
                superScrollView.RemoveAt(moveIndexs[i] - removedCount);
                removedCount++;
            }
            Program.instance.deckSelector.lastSelectedDeckItem = superScrollView.GetItemByIndex(Mathf.Clamp(lastSelect, 0, superScrollView.items.Count - 1)) as SelectionToggle_Deck;
            if (Cursor.lockState == CursorLockMode.Locked)
                Program.instance.deckSelector.Select();

            SwitchToDefaultLayout();
            UpdateDeckNum();
        }

        #endregion

        #region Copy Deck to Type

        private void OnCopyToType()
        {
            if (buttonLayoutSwitching) return;
            selectedType = UnityEngine.EventSystems.EventSystem.current.
                currentSelectedGameObject.GetComponent<SelectionButton>().GetButtonText();
            if (selectedType == InterString.Get("Default Group"))
                selectedType = string.Empty;
            SwitchButtonLayouts(LayoutType.CopyToType);
        }

        private void OnCopyToTypeConfirm()
        {
            if (buttonLayoutSwitching) return;

            for (int i = 0; i < superScrollView.items.Count; i++)
                if (superScrollView.items[i].args[6] != "0")
                {
                    var filePath = GetDeckPath(superScrollView.items[i].args[0]);
                    var newPath = GetDeckPath(superScrollView.items[i].args[0], selectedType);
                    if (File.Exists(newPath))
                    {
                        MessageManager.Cast(InterString.Get("Operation failed: a deck with the same name already exists in the target group: \"[?]\".", superScrollView.items[i].args[0]));
                        continue;
                    }

                    var deck = new Deck(filePath)
                    {
                        deckId = string.Empty,
                        type = selectedType
                    };
                    deck.Save(superScrollView.items[i].args[0], DateTime.UtcNow, true, false);
                }
            if (Cursor.lockState == CursorLockMode.Locked)
                Program.instance.deckSelector.Select();
            SwitchToDefaultLayout();
        }

        #endregion

        #region Switch Layout

        private enum LayoutType
        {
            Default,
            Delete,
            MoveToType,
            CopyToType
        }

        private LayoutType layoutType;

        private void ShowDefaultButtons()
        {
            ButtonDelete.gameObject.SetActive(true);
            ButtonCancel.gameObject.SetActive(false);
            ButtonOnline.gameObject.SetActive(true);
            ButtonConfirm.gameObject.SetActive(false);
            Input.gameObject.SetActive(true);
            ButtonType.gameObject.SetActive(true);
        }

        private void ShowDeleteButtons()
        {
            ButtonDelete.gameObject.SetActive(false);
            ButtonCancel.gameObject.SetActive(true);
            ButtonOnline.gameObject.SetActive(false);
            ButtonConfirm.gameObject.SetActive(true);
            Input.gameObject.SetActive(false);
            ButtonType.gameObject.SetActive(false);

            ButtonCancel.ShowIcon(true);
            ButtonConfirm.SetButtonText(InterString.Get("Confirm Delete"));
        }

        private void ShowMoveOrCopyButtons()
        {
            ButtonDelete.gameObject.SetActive(false);
            ButtonCancel.gameObject.SetActive(true);
            ButtonOnline.gameObject.SetActive(false);
            ButtonConfirm.gameObject.SetActive(true);
            Input.gameObject.SetActive(false);
            ButtonType.gameObject.SetActive(false);

            ButtonCancel.ShowIcon(false);
            ButtonConfirm.SetButtonText(InterString.Get("Confirm"));
        }

        private void UpdateDeckNum()
        {
            TextDeckNumValue.text = decks.Count.ToString();
        }

        private void SwitchToDefaultLayout()
        {
            HideAllToggles();
            SwitchButtonLayouts(LayoutType.Default);
        }

        private void SwitchButtonLayouts(LayoutType layoutType)
        {
            if (this.layoutType == layoutType)
                return;
            buttonLayoutSwitching = true;
            this.layoutType = layoutType;

            var header = Manager.GetElement<RectTransform>("Header");
            var footer = Manager.GetElement<RectTransform>("Footer");
            UIManager.HideExitButton(0.2f);

            DOTween.Sequence()
                .Append(header.DOAnchorPosY(PropertyOverrider.NeedMobileLayout() ? 130f : 120f, 0.2f).OnComplete(() =>
                {
                    if (layoutType == LayoutType.Default)
                        ShowDefaultButtons();
                    else if (layoutType == LayoutType.Delete)
                        ShowDeleteButtons();
                    else
                        ShowMoveOrCopyButtons();
                    UIManager.ShowExitButton(0.3f, Ease.OutQuart);
                    if (layoutType != LayoutType.Default)
                        foreach (var item in superScrollView.items)
                        {
                            if (item.gameObject == null)
                                continue;
                            item.gameObject.GetComponent<SelectionToggle_Deck>().ShowToggle();
                        }
                    Title.text = layoutType switch
                    {
                        LayoutType.MoveToType => InterString.Get("Move to Group") + $" [{GetTypeName(selectedType)}]",
                        LayoutType.CopyToType => InterString.Get("Copy to Group") + $" [{GetTypeName(selectedType)}]",
                        LayoutType.Delete => InterString.Get("Delete Deck"),
                        _ => InterString.Get("DECK")
                    };
                }))
                .Join(footer.DOAnchorPosY(PropertyOverrider.NeedMobileLayout() ? -186f : -140f, 0.2f))
                .Append(header.DOAnchorPosY(0f, 0.3f).SetEase(Ease.OutQuart))
                .Join(footer.DOAnchorPosY(0f, 0.3f).SetEase(Ease.OutQuart)).OnComplete(() =>
                {
                    buttonLayoutSwitching = false;
                });
        }

        private void HideAllToggles()
        {
            if (superScrollView == null || superScrollView.items == null)
                return;

            foreach (var item in superScrollView.items)
                item.args[6] = "0";
            foreach (var item in superScrollView.items)
            {
                if (item.gameObject == null)
                    continue;
                item.gameObject.GetComponent<SelectionToggle_Deck>().HideToggle();
            }
        }

        public void OnConfirm()
        {
            if (layoutType == LayoutType.Delete)
                OnDeleteConfirm();
            else if (layoutType == LayoutType.MoveToType)
                OnMoveToTypeConfirm();
            else if (layoutType == LayoutType.CopyToType)
                OnCopyToTypeConfirm();
        }

        public void OnCancel()
        {
            if (buttonLayoutSwitching) return;
            SwitchToDefaultLayout();
        }

        #endregion

    }
}
