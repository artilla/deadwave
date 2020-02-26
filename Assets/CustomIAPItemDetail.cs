using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using SIS;
using UnityEngine;
using UnityEngine.UI;

public class CustomIAPItemDetail : MonoBehaviour
{
    public GameObject   modelView;
    public Text         desc;
    public Text         price;
    public GameObject[] showInCanBuy;
    public GameObject[] hideInCanBuy;
    public GameObject   primaryButton;
    public Text         primaryText;

    [HideInInspector]
    public string       productId;

    private GameManager gameManager;

    private void Start()
    {
        gameManager = Store.Get<GameManager>(Store.GameManager);
    }

    private void OnDestroy()
    {
        Binder<IGameManager>.Unbind();
    }

    public void SetDetail(string productId, string title, string description, string lockText, string cost,  bool isPurchased, GameObject model)
    {
        this.productId = productId;

        if (desc) {
            desc.text = description;
        }
        if (price)
        {
            if( cost.Equals("0") )
            {
                price.text = "Free";
            } else
            {
                price.text = cost;
            }
        }
        bool isPrimary = (productId == gameManager.PlayerData.primaryWeapon) ? true : false;
        this.SetPurchased(isPurchased);
        this.SetPrimary(isPrimary);
        this.SetModel(model);
    }
    
    public void SetPurchased(bool state)
    {
        bool canBuy = !state;
        Debug.Log("[SetPurchased] canBuy: " + canBuy);
        for (int i = 0; i < showInCanBuy.Length; i++)
            showInCanBuy[i].SetActive(canBuy);

        for (int i = 0; i < hideInCanBuy.Length; i++)
            hideInCanBuy[i].SetActive(!canBuy);
    }

    public void SetPrimary(bool isPrimary)
    {
        if (isPrimary)
        {
            if (primaryButton)
            {
                primaryButton.GetComponent<Button>().enabled = false;
                primaryButton.GetComponent<Image>().enabled = false;
                if (primaryText)
                {
                    primaryText.text = "Primary Weapon";
                }
            }
        }
        else
        {
            if (primaryButton)
            {
                primaryButton.GetComponent<Button>().enabled = true;
                primaryButton.GetComponent<Image>().enabled = true;
                if (primaryText)
                {
                    primaryText.text = "Set Primary";
                }
            }
        }
    }

    public void SetModel(GameObject model)
    {
        if (modelView)
        {
            foreach (Transform child in modelView.transform)
            {
                Destroy(child.gameObject);
            }

            if (model)
            {
                GameObject go = Instantiate(model);
                go.transform.SetParent(modelView.transform, false);      
            }
        }
    }

    public void OnBuyClicked()
    {
        IAPManager.PurchaseProduct(this.productId);
    }

    public void OnSetPrimaryClicked()
    {
        Debug.Log("[OnSetPrimaryClicked]");
        gameManager.PlayerData.primaryWeapon = this.productId;
        gameManager.SavePlayerData();
        this.SetPrimary(true);
    }
}
