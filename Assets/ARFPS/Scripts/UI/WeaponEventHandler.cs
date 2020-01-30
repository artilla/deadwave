using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;
using UnityEngine.UI.Extensions;
using ARFPS;

public class WeaponEventHandler : MonoBehaviour
{
    [SerializeField] private Text weaponName;
    [SerializeField] private Sprite weaponImage;
    [SerializeField] private ScrollSnap weaponScrollSnap;
    [SerializeField] private List<GameObject> weaponScrollItems;

    #region Cache
    private int lastHealth;
    private int lastWeapon;
    #endregion

    //private PlayerInventory inventory;

    #region MonoBehaviour

    private void OnEnable()
    {
        MessageDispatcher.AddListener("Weapon", OnWeaponChanged, true);
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener("Weapon", OnWeaponChanged, true);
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

    #region ScrollSnap
    // ScrollSnap calls multiple times
    private void OnWeaponPageChanged(int page)
    {
        Debug.Log("page: " + page);
        if (lastWeapon != page)
        {
            //inventory.SelectWeapon(page);
            Debug.Log("SendMessages: " + page);
            MessageDispatcher.SendMessage(null, "WeaponSelect", "Player", page, 0);
            lastWeapon = page;
        }
    }
    #endregion

    private void OnWeaponChanged(IMessage rMessage)
    {
        List<WeaponID> compartments = (List<WeaponID>) rMessage.Data;
        for (int i = 0; i < weaponScrollItems.Count; i++)
        {
            weaponScrollItems[i].SetActive(false);
        }
        for (int i = 0; i < compartments.Count; i++)
        {
            Debug.Log(i + ", " + weaponScrollItems.Count + ", " + compartments[i]);
            if (compartments[i] != null)
            {
                weaponScrollItems[i].SetActive(true);
                weaponScrollItems[i].GetComponentsInChildren<Image>()[1].sprite = compartments[i].Image;
            }
        }
    }

    /// <summary>
    /// Ensure that <see cref="LevelManager" /> events are unsubscribed from when necessary
    /// </summary>
    protected void SafelySubscribe()
    {
        //inventory.OnWeaponStateChanged += OnWeaponStateChanged;
        weaponScrollSnap.onPageChange += OnWeaponPageChanged;
    }

    /// <summary>
    /// Ensure that <see cref="LevelManager" /> events are unsubscribed from when necessary
    /// </summary>
    protected void SafelyUnsubscribe()
    {
        weaponScrollSnap.onPageChange -= OnWeaponPageChanged;
        //inventory.OnWeaponStateChanged -= OnWeaponStateChanged;
    }
}
