using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

using SIS;

public class CustomShopManager : MonoBehaviour
{
    public WeaponModelData weaponModelData;
    /// <summary>
    /// Instantiated shop items, ordered by their ID.
    /// </summary>
    public Dictionary<string, CustomIAPItem> IAPItems = new Dictionary<string, CustomIAPItem>();

    public GameObject scrollView;
    public CustomIAPItemDetail detailView;
    public Text fundsView;

    public GameObject IAPItem;
    
    private static CustomShopManager instance;

    public static CustomShopManager GetInstance()
    {
        return instance;
    }
    
    // Start is called before the first frame update
    void Start()
    {
        Init();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnDisable()
    {
        DBManager.updatedDataEvent -= Refresh;
    }


    public void Init()
    {
        instance = this;
        DBManager.updatedDataEvent += Refresh;

        //get list of all shop groups from IAPManager
        List<IAPGroup> list = IAPManager.GetInstance().IAPs;
        int index = 0;

        Debug.Log("list: " + list);
        //loop over groups
        for (int i = 0; i < list.Count; i++)
        {
            //cache current group
            IAPGroup group = list[i];
     		Debug.Log("group: " + group);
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
				Debug.Log("obj: " + obj.id + " , " + obj.title + " , " +obj.icon + " , " + obj.description + " , " + obj.req.labelText);
                //the item has already been placed in the scene manually
                //dont instantiate it in a container then
                if (IAPItems.ContainsKey(obj.id))
                {
                    continue;   
                }

                //instantiate shop item in the scene and attach it to the defined parent transform
                GameObject cell = Instantiate(IAPItem);
                cell.transform.SetParent(scrollView.transform, false);
                cell.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                //rename item to force ordering as set in the IAP Settings editor
                cell.name = "IAPItem " + string.Format("{0:000}", index + j);
                CustomIAPItem item = cell.GetComponent<CustomIAPItem>();
                if (item == null) continue;

                //add IAPItem to dictionary for later lookup
                IAPItems.Add(obj.id, item);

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
            }

            index += group.items.Count;
        }

        //refresh all products initially
        RefreshAll();       
    }
    
    public void RefreshAll()
    {
        foreach (string key in IAPItems.Keys)
            Refresh(key);

        ShowDetail(IAPItems.First().Value);
        if( fundsView )
        {
            int funds = DBManager.GetFunds("coins");
            //display value in the UILabel
            fundsView.text = funds.ToString();
        }
    }
    
    /// <summary>
    /// Refreshes the visual representation of a specific shop item.
    /// This is called automatically because of subscribing to the DBManager update event.
    /// It also means saving performance due to not refreshing all items every time.
    /// </summary>
    public void Refresh(string id)
    {
        Debug.Log("[Refresh] id: " + id);
        //this method is based on data from the database,
        //so if we don't have a DBManager instance don't continue
        if (!DBManager.GetInstance()) return;

        IAPObject obj = IAPManager.GetIAPObject(id);
        CustomIAPItem item = IAPItems.ContainsKey(id) ? IAPItems[id] : null;
        if (obj == null || item == null || item.productId != id) return;

        bool isSelected = DBManager.GetSelected(id);
        bool isPurchased = DBManager.GetPurchase(id) > 0;

        //double check that selected items are actually owned
        //if not, correct the entry by setting it to deselected
        if(isSelected && !isPurchased)
        {
            DBManager.SetDeselected(id);
            isSelected = false;
        }

        if(isPurchased)
        {
            item.Purchased(true);

            if( item.productId.Equals(detailView.productId) )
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
        else if (!string.IsNullOrEmpty(obj.req.entry) && DBManager.isRequirementMet(obj.req))
        {
            //check if a requirement is set up for this item,
            //then unlock if the requirement has been met
            if (IAPManager.isDebug) Debug.Log("requirement met for: " + obj.id);
            item.Unlock();
        }
    }
    
    public void ShowDetail(CustomIAPItem item)
    {
        Debug.Log("[ShowDetail] id: " + item.productId);
        if (detailView != null)
        {
            bool isPurchased = DBManager.GetPurchase(item.productId) > 0;
            WeaponModel weapon = weaponModelData.Find(item.productId);
            detailView.SetDetail(item.productId, item._name, item._desc, item._locText, item._price, isPurchased, weapon?.model);
        }
    }
}
