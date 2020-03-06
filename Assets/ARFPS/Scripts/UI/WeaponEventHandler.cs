using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;
using UnityEngine.UI.Extensions;
using ARFPS;
using System;
using DanielLochner.Assets.SimpleScrollSnap;
using TMPro;

public class WeaponEventHandler : MonoBehaviour
{
    [Header("Weapon")]
    [SerializeField] private Text               weaponName;
    [SerializeField] private Sprite             weaponImage;
    [SerializeField] private Image              _weaponUIImage;
    [SerializeField] private SimpleScrollSnap   weaponScrollSnap;
    [SerializeField] private List<GameObject>   weaponScrollItems;
    [SerializeField] private GameObject         UIItem;

    [Space(4)]
    [Header("Ammo")]
    [SerializeField] private TextMeshProUGUI    bulletCount;
    [SerializeField] private TextMeshProUGUI    ammoCount;

    [Space(4)]
    [Header("Genade")]
    [SerializeField] private TextMeshProUGUI grenadeCount;
    
    #region Cache
    private int             lastHealth;
    private int             lastWeapon;
    private List<ItemID>    _weapons;
    private int             _weaponIndex;
    #endregion

    //private PlayerInventory inventory;

    #region MonoBehaviour

    private void OnEnable()
    {
        MessageDispatcher.AddListener("Weapon", OnWeaponChanged, true);
        MessageDispatcher.AddListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.AddListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
        MessageDispatcher.AddListener("Grenade", OnGrenadeUpdated, true);
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener("Weapon", OnWeaponChanged, true);
        MessageDispatcher.RemoveListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.RemoveListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
        MessageDispatcher.RemoveListener("Grenade", OnGrenadeUpdated, true);
    }

    // Start is called before the first frame update
    void Start()
    {
        SafelySubscribe();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    protected void OnDestroy()
    {
        SafelyUnsubscribe();
    }

    #endregion

    #region Message Handler

    void OnAmmoUpdated(IMessage rMessage)
    {
        //Debug.Log("OnAmmoUpdated" + rMessage.Data);
        float data = (float)rMessage.Data;
        if ((int)data == -1)
        {
            ammoCount.text = "0";
            bulletCount.text = "0";
        }
        else
        {
            string clip = rMessage.Data.ToString();
            ammoCount.text = clip;
        }
        //bulletCount.text = (string)rMessage.Data.bulletCount;
        //clipCount.text = (string)rMessage.Data.clipCount;
    }

    void OnCurrentAmmoUpdated(IMessage rMessage)
    {
        //Debug.Log("[OnCurrentAmmoUpdated] count: " + rMessage.Data);
        bulletCount.text = rMessage.Data.ToString();
        //clipCount.text = (string)rMessage.Data.clipCount;
    }

    void OnGrenadeUpdated(IMessage rMessage)
    {
        //Debug.Log("[OnCurrentAmmoUpdated] count: " + rMessage.Data);
        grenadeCount.text = rMessage.Data.ToString();
        //clipCount.text = (string)rMessage.Data.clipCount;
    }


    private void OnWeaponChanged(IMessage rMessage)
    {
        Tuple<List<ItemID>, int > data = (Tuple<List<ItemID>, int>)rMessage.Data;
        //for (int i = 0; i < weaponScrollItems.Count; i++)
        //{
        //    weaponScrollItems[i].SetActive(false);
        //}
        if(data != null)
        {
            if( data.Item1 != null )
            {
                _weapons = data.Item1;
                //weaponScrollSnap.RemoveAll();
                //for (int i = 0; i < data.Item1.Count; i++)
                //{
                //    //Debug.Log(i + ", " + weaponScrollItems.Count + ", " + data.Item1[i]);
                //    //if (data.Item1[i] != null)
                //    //{
                //    //    weaponScrollItems[i].SetActive(true);
                //    //    weaponScrollItems[i].GetComponentsInChildren<Image>()[1].sprite = data.Item1[i].Image;
                //    //}
                //    UIItem.GetComponentsInChildren<Image>()[0].sprite = data.Item1[i].Image;
                //    weaponScrollSnap.Add(UIItem, i);
                //}
            }
            //Debug.Log("[inventory] data.Item2: " + data.Item2);
            //weaponScrollSnap.GoToPanel(data.Item2);
        }
        _weaponIndex = data.Item2;
        if (_weapons != null && _weaponIndex < _weapons.Count)
        {
            _weaponUIImage.sprite = _weapons[_weaponIndex].Image;
        }
        //weaponScrollSnap.UpdateListItemsSize();
        //weaponScrollSnap.ChangePage(data.Item2);
    }
    #endregion

    /// <summary>
    /// Ensure that <see cref="LevelManager" /> events are unsubscribed from when necessary
    /// </summary>
    protected void SafelySubscribe()
    {
        //inventory.OnWeaponStateChanged += OnWeaponStateChanged;
        //weaponScrollSnap.onPageChange += OnWeaponPageChanged;
        weaponScrollSnap.onPanelChanged.AddListener(OnWeaponPageChanged);
    }

    /// <summary>
    /// Ensure that <see cref="LevelManager" /> events are unsubscribed from when necessary
    /// </summary>
    protected void SafelyUnsubscribe()
    {
        //weaponScrollSnap.onPageChange -= OnWeaponPageChanged;
        //inventory.OnWeaponStateChanged -= OnWeaponStateChanged;
        weaponScrollSnap.onPanelChanged.RemoveListener(OnWeaponPageChanged);
    }

    #region ScrollSnap
    // ScrollSnap calls multiple times
    void OnWeaponPageChanged()
    {
        int page = weaponScrollSnap.CurrentPanel;
        Debug.Log("[snap] [OnWeaponPageChanged] page: " + page);
        if (lastWeapon != page)
        {
            //inventory.SelectWeapon(page);
            Debug.Log("SendMessages: " + page);
            MessageDispatcher.SendMessage(null, "WeaponSelect", "Player", page, 0);
            lastWeapon = page;
        }
    }
    #endregion
}
