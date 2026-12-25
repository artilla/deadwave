using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

using SIS;
using ARZombieShooter;
using ARFPS;

public class CustomShopManager : MonoBehaviour
{
    //public ItemModelData weaponModelData;
    //public ItemModelData ItemModelData;
    /// <summary>
    /// Instantiated shop items, ordered by their ID.
    /// </summary>
    [System.NonSerialized] public Dictionary<string, CustomIAPItem>    IAPItems = new Dictionary<string, CustomIAPItem>();
    public List<CustomIAPItem>                  ItemList = new List<CustomIAPItem>();
    
    public GameObject                           weaponScrollView;
    public CustomIAPItemDetail                  detailView; // WeaponShopManager 참조
    public GameObject                           itemScrollView;
    public GameObject                           coinScrollView;
    public Text                                 fundsView;
    public PopupViewModel                      _popupManager;

    [Header("Prefabs")]
    public GameObject                           IAPArmory;
    public GameObject                           IAPItem;

    private readonly Dictionary<string, CustomIAPItem> badges = new();
    internal DeadWave.CampFacilities facilities;
    private int returnTab = -1;
    private CustomIAPItem syncCard;
    private CustomIAPItem rewardCard;
    private bool shopOfferObserved;
    private Coroutine rewardRoutine;
    private static CustomShopManager instance;
    public static CustomShopManager GetInstance()
    {
        return instance;
    }

    private void Awake()
    {
        instance = this;
    }

    private void OnEnable()
    {
        RewardedAdManager.AvailabilityChanged += RefreshReward;
        rewardRoutine = StartCoroutine(PrepareReward());
        DBManager.updatedDataEvent += Refresh;
        IAPManager.purchaseSucceededEvent += OnPaid;
        RefreshOffers();
        IAPManager.purchaseFailedEvent += OnPurchaseFailed;
    }

    void OnDisable()
    {
        RewardedAdManager.AvailabilityChanged -= RefreshReward;
        if (rewardRoutine != null) StopCoroutine(rewardRoutine);
        rewardRoutine = null;
        DBManager.updatedDataEvent -= Refresh;
        IAPManager.purchaseSucceededEvent -= OnPaid;
        returnTab = -1;
        IAPManager.purchaseFailedEvent -= OnPurchaseFailed;
    }

    public void Init()
    {
        //get list of all shop groups from IAPManager
        List<IAPGroup> list = IAPManager.GetInstance().IAPs;
        int index = 0;
        foreach (Transform child in weaponScrollView.transform)
        {
            Destroy(child.gameObject);
        }
        foreach (Transform child in itemScrollView.transform)
        {
            Destroy(child.gameObject);
        }
        foreach (Transform child in coinScrollView.transform)
        {
            Destroy(child.gameObject);
        }
        IAPItems.Clear();
        ItemList.Clear();
        badges.Clear();
        returnTab = -1;

        //loop over groups
        for (int i = 0; i < list.Count; i++)
        {
            //cache current group
            IAPGroup group = list[i];
            // ShopContainer container = GetContainer(group.id);
            //
            // //skip group if prefab or parent wasn't set
            // if (container == null || container.prefab == null || container.parent == null)
            // {
            //     continue;
            // }

            //loop over items
            for (int j = 0; j < group.items.Count; j++)
            {
                //cache item
                IAPObject obj = group.items[j];
                //Debug.Log("obj: " + obj.id + " , " + obj.title + " , " + obj.icon + " , " + obj.description + " , " + obj.req.labelText);
                //the item has already been placed in the scene manually
                //dont instantiate it in a container then
                if (IAPItems.ContainsKey(obj.id)) {
                    continue;
                }

                //instantiate shop item in the scene and attach it to the defined parent transform
                GameObject cell = null;
                if (group.name.Equals("Armory"))
                {
                    cell = Instantiate(IAPArmory);
                    cell.transform.SetParent(weaponScrollView.transform, false);
                    cell.GetComponent<Button>().onClick.AddListener(delegate () { OnArmoryClicked(obj.id); });
                } else if (group.name.Equals("Items"))
                {
                    cell = Instantiate(IAPItem);
                    cell.transform.SetParent(itemScrollView.transform, false);
                    cell.transform.GetComponentInChildren<Button>(true).onClick.AddListener(delegate () { OnItemClicked(obj.id); });
                } else if (group.name.Equals("IAP"))
                {
                    cell = Instantiate(IAPItem);
                    cell.transform.SetParent(coinScrollView.transform, false);
                    cell.transform.GetComponentInChildren<Button>(true).onClick.AddListener(delegate () { OnItemClicked(obj.id); });
                }
                cell.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                //rename item to force ordering as set in the IAP Settings editor
                cell.name = "IAPItem " + string.Format("{0:000}", index + j);
                CustomIAPItem item = cell.GetComponent<CustomIAPItem>();
                if (item == null) continue;

                //add IAPItem to dictionary for later lookup
                IAPItems.Add(obj.id, item);

                if (group.name.Equals("Items"))
                {
                    ItemList.Add(item);
                }
                //upgrades overwrite, an IAP Item gets replaced with its current level
                // List<string> upgrades = IAPManager.GetIAPUpgrades(obj.id);
                // if (upgrades != null && upgrades.Count > 0)
                // {
                //     for (int k = 0; k < upgrades.Count; k++)
                //         IAPItems.Add(upgrades[k], item);
                //
                //     string currentUpgrade = IAPManager.GetNextUpgrade(obj.id);
                //
                //     if (!string.IsNullOrEmpty(currentUpgrade))
                //         obj = IAPManager.GetIAPObject(currentUpgrade);
                // }

                //initialize and set up item properties based on the associated IAPObject
                //they could get overwritten by online data later
                item.Init(obj);
                item._group = group.name;
                ItemID itemModel;
                GameManager.GameConfig.items.TryGetValue(item.productId, out itemModel);
                // armory일 경우 icon item일 경우 model
                if( itemModel != null && item.model != null )
                {
                    foreach (Transform child in item.model.transform)
                    {
                        if( child.gameObject.name != "IconLock" ) {
                            Destroy(child.gameObject);
                        }   
                    }
                    GameObject go = Instantiate(itemModel.Model);
                    go.transform.SetParent(item.model.transform, false);
                }
            }

            index += group.items.Count;
        }

        rewardCard = ActionCard("+" + DBManager.RewardCoins + " Coins", "", RewardedAdManager.Show);
        rewardCard.icon.sprite = IAPManager.GetIAPObject(DBManager.StarterProduct)?.icon;
        rewardCard.icon.enabled = rewardCard.icon.sprite != null;
        rewardCard.SetAction("Watch ad", false);
        rewardCard.transform.SetSiblingIndex(1);
        foreach (var name in WaveBadge.Styles.Keys)
        {
            if (name is "Laurel" or "Comet") continue; // Weekly rewards never have a store price.
            var card = ActionCard(name, "Profile & results", () =>
            {
                if (!DBManager.EquipBadge(name) && DBManager.Ready && !SaveRecovery.Blocked)
                    OpenCoins();
            });
            WaveBadge.Create(card.model.transform, name, 174);
            badges.Add(name, card);
        }
#if UNITY_PURCHASING
        syncCard = ActionCard("Sync", "Check unfinished purchases", IAPManager.SyncPending);
        syncCard.SetAction("Check", false);
        WaveBadge.Create(syncCard.model.transform, "Classic", 112);
#endif
        //refresh all products initially
        RefreshAll();
        RefreshOffers();
        shopOfferObserved = false;
        DeadWave.PlayMetrics.Event("shop_open");
    }

    CustomIAPItem ActionCard(string name, string description, UnityEngine.Events.UnityAction click)
    {
        var card = Instantiate(IAPItem, coinScrollView.transform, false).GetComponent<CustomIAPItem>();
        card.name = name;
        card.SetUnlock(true);
        card.icon.enabled = false;
        if (card.title) card.title.text = name;
        if (card.usage) card.usage.text = card.title ? "" : name;
        card.desc.text = description;
        card.GetComponentInChildren<Button>(true).onClick.AddListener(click);
        return card;
    }

    public void SyncStatus(int count)
    {
        if (facilities) facilities.SyncStatus(count);
        if (syncCard) syncCard.desc.text = count == 0 ? "No pending purchases" : "Checking orders";
    }

    void OnPaid(string id)
    {
        if (IAPManager.GetIAPObject(id)?.editorType != IAPType.Currency) return;
        RefreshOffers();
        if (syncCard) syncCard.desc.text = "Wallet updated";
        var tabs = coinScrollView.GetComponentInParent<Michsky.UI.Frost.TopPanelManager>(true);
        if (tabs && returnTab >= 0 && coinScrollView.transform.IsChildOf(tabs.panels[tabs.currentPanelIndex].transform))
            tabs.PanelAnim(returnTab);
        returnTab = -1;
    }

    public void OpenCoins(bool returnAfterPurchase = false)
    {
        var tabs = coinScrollView.GetComponentInParent<Michsky.UI.Frost.TopPanelManager>(true);
        if (!tabs) return;
        int index = tabs.panels.FindIndex(p => coinScrollView.transform.IsChildOf(p.transform));
        if (index < 0) return;
        if (tabs.currentPanelIndex != index) returnTab = returnAfterPurchase ? tabs.currentPanelIndex : -1;
        tabs.PanelAnim(index);
        var scroll = coinScrollView.GetComponentInParent<ScrollRect>(true);
        if (scroll) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1; scroll.horizontalNormalizedPosition = 0; }
        RefreshOffers();
    }

    IEnumerator PrepareReward()
    {
        // Panels fade out without disabling the manager.
        var groups = coinScrollView.GetComponentsInParent<CanvasGroup>(true);
        var delay = new WaitForSecondsRealtime(1);
        while (isActiveAndEnabled)
        {
            if (rewardCard && coinScrollView.activeInHierarchy &&
                !groups.Any(group => group && group.enabled && group.alpha <= 0f))
            {
                RewardedAdManager.Prepare();
                RefreshReward();
            }
            yield return delay;
        }
    }

    // The shop can stay active while faded out, on another tab, or scrolled past the card.
    void LateUpdate()
    {
        if (shopOfferObserved || !rewardCard || !rewardCard.price.isActiveAndEnabled) return;
        var label = rewardCard.price;
        var renderer = label.canvasRenderer;
        if (renderer.cull || renderer.GetInheritedAlpha() <= 0f) return;
        var scroll = label.GetComponentInParent<ScrollRect>();
        if (scroll)
        {
            var viewport = scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform;
            var center = label.rectTransform.TransformPoint(label.rectTransform.rect.center);
            if (!viewport.rect.Contains(viewport.InverseTransformPoint(center))) return;
        }
        if (!RewardedAdManager.Available) return;
        shopOfferObserved = true;
        RewardedAdManager.ObserveShopOffer();
    }

    void RefreshReward()
    {
        if (!rewardCard) return;
        bool available = RewardedAdManager.Available;
        if (available)
            rewardCard.desc.text = "Finish an ad\n" + DBManager.AdsRemaining + " left today";
        rewardCard.gameObject.SetActive(available);
    }

    public void RefreshOffers()
    {
        if (!this) return;
        if (facilities) facilities.RefreshStore();
        RefreshReward();
        foreach (var item in IAPItems.Values)
            if (item && item._group == "IAP") item.RefreshPrice();
        foreach (var pair in badges)
        {
            var card = pair.Value;
            var name = pair.Key;
            bool owned = DBManager.OwnsBadge(name);
            card.gameObject.SetActive(name != "Aurora" || owned);
            bool active = name == DBManager.ActiveBadge || (name == "Classic" && string.IsNullOrEmpty(DBManager.ActiveBadge));
            card.SetAction(owned ? (active ? "Equipped" : "Equip") : WaveBadge.Styles[name].cost.ToString(), !owned);
            card.GetComponentInChildren<Button>(true).interactable = !active;
        }
    }

    public void RefreshAll()
    {
        RefreshFunds();

        foreach (string key in IAPItems.Keys)
            RefreshItem(key);
        CustomIAPItem item = IAPItems.Values.ToList<CustomIAPItem>().Find(t => t._group.Equals("Armory"));
        if( item )
        {
            ShowDetail(item);
        }
    }

    public void RefreshItemList()
    {
        foreach (CustomIAPItem item in ItemList)
        {
            RefreshItem(item.productId);
        }
    }

    /// <summary>
    /// Refreshes the visual representation of a specific shop item.
    /// This is called automatically because of subscribing to the DBManager update event.
    /// It also means saving performance due to not refreshing all items every time.
    /// </summary>
    public void Refresh(string id)
    {
        //this method is based on data from the database,
        //so if we don't have a DBManager instance don't continue
        if (!DBManager.GetInstance()) return;

        RefreshFunds();

        RefreshOffers();
        RefreshItem(id);

        RefreshItemList();
    }

    private void RefreshItem(string id)
    {
        IAPObject obj = IAPManager.GetIAPObject(id);
        CustomIAPItem item = IAPItems.ContainsKey(id) ? IAPItems[id] : null;
        if (obj == null || item == null || item.productId != id) return;

        bool isSelected = DBManager.GetSelected(id);
        bool isPurchased = DBManager.GetPurchase(id) > 0;

        //double check that selected items are actually owned
        //if not, correct the entry by setting it to deselected
        if (isSelected && !isPurchased)
        {
            DBManager.SetDeselected(id);
            isSelected = false;
        }

        if (isPurchased)
        {
            item.Purchased(true);

            if (item.productId.Equals(detailView.productId))
            {
                detailView.SetPurchased(true);
            }
            //in case the item has been selected before, but also auto-select one item per group
            //more items per group can be pre-selected manually e.g. on app launch
            //if (isSelected || (item.selectButton && !item.deselectButton
            //                                     && DBManager.GetSelectedGroup(IAPManager.GetIAPObjectGroupName(id)).Count == 0))
            //{
            //    item.IsSelected(true);
            //}
        }
        else if (string.IsNullOrEmpty(obj.req.entry) ||
                (!string.IsNullOrEmpty(obj.req.entry) && DBManager.isRequirementMet(obj.req)))
        {
            //check if a requirement is set up for this item,
            //then unlock if the requirement has been met
            if (IAPManager.isDebug) Debug.Log("requirement met for: " + obj.id);
            item.SetUnlock(true);
        }
    }
    
    public void ShowDetail(CustomIAPItem item)
    {
        //Debug.Log("[ShowDetail] id: " + item.productId);
        if (detailView != null)
        {
            bool isPurchased = DBManager.GetPurchase(item.productId) > 0;
            ItemID weapon;
            GameManager.GameConfig.items.TryGetValue(item.productId, out weapon);
            detailView.SetDetail(item.productId, item._name, item._desc, item._locText, item._price, isPurchased, weapon?.Model);
        }
    }

    private void RefreshFunds()
    {
        if (fundsView)
        {
            int funds = DBManager.GetFunds("coins");
            //display value in the UILabel
            fundsView.text = funds.ToString();
        }
    }

    private void OnArmoryClicked(string id)
    {
        ShowDetail(IAPItems[id]);
    }

    private void OnItemClicked(string id)
    {
        IAPManager.PurchaseProduct(id);
    }

    private void OnPurchaseFailed(string reason)
    {
        Debug.Log("reason : [" + reason + "]");
        if (facilities && facilities.isActiveAndEnabled) { facilities.PurchaseFailed(reason); return; }
        if (reason == "Insufficient funds.") { OpenCoins(true); return; }
        if (!_popupManager || reason == "UserCancelled") return;
        _popupManager.Show(reason switch
        {
            "Product already owned." => "You already own this item.",
            "Purchase pending" => "Purchase pending. Check your balance before buying again.",
            "Product unavailable." => "This item is unavailable right now.",
            "Storage unavailable" => "Restore your save before purchasing.",
            _ => "Purchase failed. Check your connection and try again."
        });
    }
}
