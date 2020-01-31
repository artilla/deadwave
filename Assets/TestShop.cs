using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SIS;

public class TestShop : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        List<string> allPurchased = DBManager.GetAllPurchased(true);
        Debug.Log("[Start] allPurchased: " + allPurchased);
        foreach (string item in allPurchased)
        {
            Debug.Log("item: " + item);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
