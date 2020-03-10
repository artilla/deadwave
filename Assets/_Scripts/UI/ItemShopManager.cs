using UnityEngine;
using com.ootii.Messages;

public class ItemShopManager : MonoBehaviour
{
    public GameObject listView;
    public string GroupName;

    void Start()
    {
        listView.SetActive(false);
    }

    private void OnEnable()
    {
        Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
        MessageDispatcher.AddListener("ItemShop", "OnShow", OnShow, true);
    }

    private void OnDisable()
    {
        Debug.Log(this.name + " [OnEnable] " + "RemoveListener(GameState)");
        MessageDispatcher.RemoveListener("ItemShop", "OnShow", OnShow, true);
    }

    public void OnShow(IMessage rMessage)
    {
        bool flag = (bool)rMessage.Data;
        Debug.Log("[ItemShopManager] [OnShow] " + flag);
        if (listView)
        {
            listView.SetActive(flag);
        }
    }
}
