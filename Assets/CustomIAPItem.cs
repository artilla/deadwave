using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using SIS;

public class CustomIAPItem : MonoBehaviour
{
    public Text         title;
    public Image        icon;
    public Text         desc;
    public Text         locText;
    public Text         price;
    public GameObject   sold;

    public bool uppercase = false;

    [HideInInspector]
    public string productId;
    [HideInInspector]
    public string _name;
    [HideInInspector]
    public string _desc;
    [HideInInspector]
    public string _locText;
    [HideInInspector]
    public string _price;
    [HideInInspector]
    public string _group;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Init(IAPObject obj)
    {
        Debug.Log("[Init]");
        //cache
        _name = obj.title;
        _desc = obj.description.Replace("\\n", "\n");
        _locText = obj.req.labelText;

        //store the item id for later purposes
        productId = obj.id;

        Debug.Log("icon: ", icon);
        if (icon) icon.sprite = obj.icon;
        //when 'uppercase' has been checked,
        //convert title and description text to uppercase,
        //otherwise just keep and set them as they are
        if (uppercase)
        {
            _name = _name.ToUpper();
            _desc = _desc.ToUpper();
            _locText = _locText.ToUpper();
        }

        if (title) title.text = _name;
        if (desc) desc.text = _desc;

        if (obj.editorType != IAPType.Virtual)
        {
            //purchases for real money have only one price value,
            //so we just use the first entry of the price label array
            _price = obj.realPrice;
        }
        else if (obj.virtualPrice.Count > 0)
        {
            //purchases for virtual currency could have more than one price value,
            //so we loop over all entries and set the corresponding price label
            _price = obj.virtualPrice[0].amount.ToString();
        }

        //set locked label text in case a requirement has been set
        if (locText && !string.IsNullOrEmpty(obj.req.entry)
            && !string.IsNullOrEmpty(obj.req.labelText))
            locText.text = _locText;
    }

    /// <summary>
    /// Set this item to 'purchased' state (true), or unpurchased state (false) for fake purchases.
    /// </summary>
    public void Purchased(bool state)
    {
        //in case we restored an old purchase on a
        //locked item, we have to unlock it first
        Unlock();

        //back to unpurchased state, deselect
        if (!state) Deselect();
        //activate the select button
        //else if (selectButton) selectButton.SetActive(state);

        //initialize variables for a product with upgrades
        IAPObject obj = IAPManager.GetIAPObject(productId);
        bool hasUpgrade = false;
        string nextUpgrade = obj.req.nextId;

        //in case this good has upgrades, here we find the next upgrade
        //and replace displayed item data in the store with its upgrade details
        if (!string.IsNullOrEmpty(nextUpgrade))
        {
            hasUpgrade = true;
            Init(IAPManager.GetIAPObject(nextUpgrade));
        }

        //take upgrade state into account
        if (state && hasUpgrade)
            state = !hasUpgrade;

        //activate the sold gameobject
        if (sold) sold.SetActive(state);

        //hide both buy trigger and buy button, for ignoring further purchase clicks.
        //but don't do that for subscriptions, so that the user could easily renew it
        if ((int)obj.type > 1) return;
    }

    public void Unlock()
    {
        Debug.Log("[UnlockL]");
        //for (int i = 0; i < hideOnUnlock.Length; i++)
        //    hideOnUnlock[i].SetActive(false);

        //for (int i = 0; i < showOnUnlock.Length; i++)
        //    showOnUnlock[i].SetActive(true);
    }

    public void Deselect()
    {
        Debug.Log("[Deselect]");
        ////hide the deselect button and 'selected' state
        //deselectButton.SetActive(false);
        //if (selected) selected.SetActive(false);

        ////tell our checkbox component that this object isn't checked
        //if (selCheck) selCheck.isOn = false;
        ////tell our ShopManager to change the database entry accordingly
        //ShopManager.SetToDeselected(this);
        ////re-show the select button
        //selectButton.SetActive(true);
    }

    public void OnClicked()
    {
        CustomShopManager.GetInstance().ShowDetail(this);
    }
}
