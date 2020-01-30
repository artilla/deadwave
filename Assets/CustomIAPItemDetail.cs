using System.Collections;
using System.Collections.Generic;
using SIS;
using UnityEngine;
using UnityEngine.UI;

public class CustomIAPItemDetail : MonoBehaviour
{
    public GameObject modelView;
    public Text desc;
    public Text price;
    public GameObject[] showInCanBuy;
    public GameObject[] hideInCanBuy;

    [HideInInspector]
    public string productId;
    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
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
        this.SetPurchased(isPurchased);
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
}
