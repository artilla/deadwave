using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using SIS;
using TMPro;

public class CustomIAPItem : MonoBehaviour
{
    public TextMeshProUGUI  title;
    public Image            icon;
    public Text             desc;
    public Text             usage;
    public Text             locText;
    public Text             price;
    public GameObject       model;

    public bool uppercase = false;

    public GameObject[] hideOnUnlock;
    public GameObject[] showOnUnlock;

    [HideInInspector]
    public string productId;
    [HideInInspector]
    public string _name;
    [HideInInspector]
    public string _desc;
    [HideInInspector]
    public string _usage;
    [HideInInspector]
    public string _earnings;
    [HideInInspector]
    public string _locText;
    [HideInInspector]
    public string _price;
    [HideInInspector]
    public string _group;

    private VerticalLayoutGroup vlg;

    // Start is called before the first frame update
    void Start()
    {
        vlg = GetComponent<VerticalLayoutGroup>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Init(IAPObject obj)
    {
        //Debug.Log("[Init] obj.title: " + obj.title + ", gameObject.name: " + gameObject.name);
        //cache
        _name = obj.title;
        _usage = obj.usageCount.ToString();
        _desc = obj.description.Replace("\\n", "\n");
        _locText = obj.req.labelText;

        //store the item id for later purposes
        productId = obj.id;

        if (icon)
        {
            if(obj.icon)
            {
                icon.enabled = true;
                icon.sprite = obj.icon;
            } else {
                icon.enabled = false;
            }
        } 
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
        if (obj.editorType == IAPType.Virtual && usage) {
            usage.text = "x" + _usage;
        } else if (obj.editorType == IAPType.Currency && usage)
        {
            // unlock에서 설정하기 때문에 inactive로 만들 수 없다.
            usage.text = null;
        }
        if (obj.editorType != IAPType.Virtual)
        {
            //purchases for real money have only one price value,
            //so we just use the first entry of the price label array
            RefreshPrice();
        }
        else if (obj.virtualPrice.Count > 0)
        {
            //purchases for virtual currency could have more than one price value,
            //so we loop over all entries and set the corresponding price label
            price.text = obj.virtualPrice[0].amount.ToString();
            _price = obj.virtualPrice[0].amount.ToString();
        }

        //set locked label text in case a requirement has been set
        if (locText && !string.IsNullOrEmpty(obj.req.entry)
            && !string.IsNullOrEmpty(obj.req.labelText))
        {
            locText.gameObject.SetActive(true);
            locText.text = _locText;

        }
        SetUnlock(false);
    }

    /// <summary>
    /// Set this item to 'purchased' state (true), or unpurchased state (false) for fake purchases.
    /// </summary>
    public void RefreshPrice()
    {
#if UNITY_PURCHASING
        _price = IAPManager.StorePrice(productId);
#else
        _price = null;
#endif
        if (price) SetAction(string.IsNullOrEmpty(_price) ? "..." : _price, false);
        var button = GetComponentInChildren<Button>(true);
        if (button)
        {
            button.interactable = !string.IsNullOrEmpty(_price);
#if UNITY_PURCHASING
            if (IAPManager.Busy) button.interactable = false;
#endif
        }
        var pack = IAPManager.GetIAPObject(productId);
        if (pack?.editorType == IAPType.Currency)
        {
            bool bonus = DBManager.StarterAvailable;
            string label = bonus ? DBManager.PackCoins(pack) + " Coins" : _name;
            if (title) title.text = label;
            if (!title && usage) usage.text = label;
            if (desc) desc.text = bonus ? $"Includes +{DBManager.FirstPackBonus} & Aurora\nFirst pack only" : _desc;
        }
    }

    public void SetAction(string label, bool inCoins)
    {
        price.text = label;
        price.fontSize = label.Length > 9 ? 32 : 40;
        var group = price.transform.parent.GetComponent<VerticalLayoutGroup>();
        if (group) group.padding.left = inCoins ? 110 : 60;
        foreach (Transform child in price.transform) child.gameObject.SetActive(inCoins);
    }

    public void Purchased(bool state)
    {
        //in case we restored an old purchase on a
        //locked item, we have to unlock it first
        SetUnlock(true);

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
        //if (sold) sold.SetActive(state);

        //hide both buy trigger and buy button, for ignoring further purchase clicks.
        //but don't do that for subscriptions, so that the user could easily renew it
        if ((int)obj.type > 1) return;
    }

    public void SetUnlock(bool flag)
    {
        //Debug.Log("[SetUnlock] gameObject.activeSelf: " + gameObject.activeSelf + ", " + gameObject.activeInHierarchy);
        for (int i = 0; i < hideOnUnlock.Length; i++)
            hideOnUnlock[i].SetActive(!flag);

        for (int i = 0; i < showOnUnlock.Length; i++)
            showOnUnlock[i].SetActive(flag);

        if (icon)
        {
            if (flag)
            {
                var tempColor = icon.color;
                tempColor.a = 1f;
                icon.color = tempColor;
            }
            else
            {
                var tempColor = icon.color;
                tempColor.a = 0.05f;
                icon.color = tempColor;
            }
        }

        if ( gameObject.activeInHierarchy)
        {
            StartCoroutine(ExecuteAfterTime(0.01f));
        }
    }


    IEnumerator ExecuteAfterTime(float time)
    {
        yield return new WaitForSecondsRealtime(time);
        if (vlg) vlg.SetLayoutVertical();
        //vlg.enabled = false;
        //vlg.enabled = true;

    }

    public void Deselect()
    {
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
