using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ARFPS;
using com.ootii.Messages;
using System;
using ARZombieShooter;
using SIS;

namespace ARFPS
{
    internal static class DualPistolTrial
    {
        internal const string WeaponId = "pistol3";
        internal const int Rounds = 60;
        internal static bool Eligible => DBManager.Ready && IAPManager.GetIAPObject(WeaponId) != null
            && DBManager.GetPurchase(WeaponId) == 0;

        private static WeaponManager Manager => GameManager.instanceExists && GameManager.Player
            ? GameManager.Player.GetComponent<WeaponManager>() : null;

        internal static bool Active => Manager?.TrialWeapon != null;

        // Called on a fresh day/restart, never on Continue.
        internal static void SetForDay(bool enabled)
        {
            var manager = Manager;
            if (manager) manager.SetTrial(enabled && Eligible);
        }
    }
}

public enum WeaponType
{
    NoGun = 0,
    Pistol = 1,
    AssaultRifle = 2,
    ShotGun = 3,
    RocketLauncher = 4,
    MachineGun = 5,
    LaserGun = 6,
    Sniper = 7,
    Saw = 8,
    GrenadeRifle = 9,
    NurseSaliva = 10
}

/*
 * connect player inventory with ui, handle weapon change with animation
 */
public class WeaponManager: MonoBehaviour {
    //public Transform[] Weapons; // inventory와 list가 일치해야 한다
    public List<WeaponHandler>  Weapons;

    private PlayerInventory     m_Inventory;
    private PlayerHandler       m_PlayerHandler;
    private WeaponHandler       m_WeaponHandler;
    private bool changing;
    private ItemID beforeTrial;
    internal akimboShooter TrialWeapon { get; private set; }
    internal string ActiveId => m_WeaponHandler && m_WeaponHandler.m_WeaponID ? m_WeaponHandler.m_WeaponID.Id : null;

    private void Awake()
    {
        for (int i = 0; i < Weapons.Count; i++)
        {
            Weapons[i].gameObject.SetActive(false);
        }
        if (m_PlayerHandler == null) {
            m_PlayerHandler = GetComponent<PlayerHandler>();
        }
        if (m_Inventory == null) {
            m_Inventory = GetComponent<PlayerInventory>();
        }
    }

    public void SelectAvailableWeapon()
    {
        if (TrialWeapon) return;
        m_Inventory.SortWeapons(Weapons);
        int index = m_Inventory.GetAvailableWeaponIndex(Weapons);
        if( index != -1 )
        {
            SelectWeapon(index, true);
        } else
        {
            SelectWeapon(0, true);
        }
    }

    internal void SetTrial(bool enabled)
    {
        if (!enabled && !TrialWeapon) return;
        if (enabled && !TrialWeapon)
        {
            if (m_Inventory.Weapons.Count == 0 || m_Inventory.Weapons.Exists(w => w.Id == DualPistolTrial.WeaponId)) return;
            var dual = Weapons.Find(w => w && w.m_WeaponID && w.m_WeaponID.Id == DualPistolTrial.WeaponId) as akimboShooter;
            if (!dual) return;
            if (m_WeaponHandler)
                beforeTrial = m_WeaponHandler.m_WeaponID;
            else
            {
                m_Inventory.SortWeapons(Weapons);
                int index = m_Inventory.GetAvailableWeaponIndex(Weapons);
                beforeTrial = m_Inventory.Weapons[Mathf.Max(index, 0)];
            }
            TrialWeapon = dual;
            // Selectable for this day only. Never add a loan to the saved compartments.
            m_Inventory.Weapons.Add(dual.m_WeaponID);
        }

        // A delayed switch must not equip an expired loan or use a stale slot.
        bool interrupted = changing;
        if (interrupted)
        {
            StopAllCoroutines();
            changing = false;
        }
        var trial = TrialWeapon;
        trial.SetLoan(enabled);
        if (enabled)
        {
            int index = m_Inventory.Weapons.IndexOf(trial.m_WeaponID);
            if (m_WeaponHandler == trial) Equip(index, trial, true);
            else SelectWeapon(index, true);
            return;
        }

        m_Inventory.Weapons.Remove(trial.m_WeaponID);
        TrialWeapon = null;
        var restore = m_WeaponHandler && m_WeaponHandler != trial
            ? m_WeaponHandler.m_WeaponID : beforeTrial;
        beforeTrial = null;
        int slot = Mathf.Max(0, m_Inventory.Weapons.IndexOf(restore));
        var handler = GetWeaponHandler(m_Inventory.Weapons[slot]);
        if (!interrupted && m_WeaponHandler == handler && handler.gameObject.activeSelf)
        {
            m_Inventory.SelectWeapon(slot);
            PublishWeapon(slot, true);
        }
        else Equip(slot, handler, true);
    }

    public void TakeInWeapon()
    {
        m_WeaponHandler.Deactivate();
    }

    public void TakeOutWeapon()
    {
        m_WeaponHandler.ActivateTakeOut();
    }

    public void SelectWeapon(int index, bool refreshWeapons = false)
    {
        if (changing || index < 0 || index >= m_Inventory.Weapons.Count) return;
        if (m_Inventory.GetActiveIndex() != index) StartCoroutine(ChangeWeapon(index, refreshWeapons));
    }

    IEnumerator ChangeWeapon(int index, bool refreshWeapons = false)
    {
        ItemID weapon = m_Inventory.Weapons[index];
        //int ammo = m_Inventory.GetWeaponAmmo(weapon.Id);
        WeaponHandler handler = GetWeaponHandler(weapon);
        //Debug.Log("[Inventory] index: " + index + ", weapon: " + weapon + ", handler:" + handler);
        if (weapon && handler)
        {
            if (handler != m_WeaponHandler && m_WeaponHandler)
            {
                // Keep the previous slot selected until its reload can no longer
                // write to the new weapon's reserve.
                changing = true;
                yield return m_WeaponHandler.Deactivate();
                changing = false;
                index = m_Inventory.Weapons.IndexOf(weapon);
                if (index < 0) yield break;
                // Normally pistol and dual share the same pool. For a loan leave
                // both loaded magazines in place, even across repeated swaps.
                if (m_WeaponHandler != TrialWeapon && handler != TrialWeapon)
                {
                    m_WeaponHandler.ReserveClip(m_Inventory);
                    m_Inventory.SelectWeapon(index);
                    handler.RestoreClip(m_Inventory);
                }
            }
            Equip(index, handler, refreshWeapons);
        }
    }

    internal int ActiveTier { get; private set; }

    internal void RefreshMastery()
    {
        ActiveTier = DeadWave.WeaponMastery.Tier(GameManager.PlayerData?.Headshots(ActiveId) ?? 0);
        if (m_WeaponHandler) DeadWave.WeaponFinish.Apply(m_WeaponHandler.gameObject, ActiveTier);
    }

    private void Equip(int index, WeaponHandler handler, bool refreshWeapons)
    {
        m_Inventory.SelectWeapon(index);
        m_WeaponHandler = handler;
        handler.Owner = m_PlayerHandler;
        handler.ActivateTakeOut();
        RefreshMastery();
        PublishWeapon(index, refreshWeapons);
    }

    private void PublishWeapon(int index, bool refreshWeapons)
    {
        MessageDispatcher.SendMessage(null, "Weapon",
            new Tuple<List<ItemID>, int>(refreshWeapons ? m_Inventory.Weapons : null, index), 0);
    }

    private WeaponHandler GetWeaponHandler(ItemID weapon)
    {
        return Weapons.Find(item => item.m_WeaponID.Id == weapon.Id);
    }

    public void UpdateWeaponAmmon(ItemInfo item)
    {
        if (!m_WeaponHandler || m_WeaponHandler == TrialWeapon) return;
        if (item.Id == m_WeaponHandler.m_WeaponID.RefId )
        {
            m_WeaponHandler.m_Ammo.Set(item.Usage);
        }
    }

    public void UpdateWeapons()
    {
        m_Inventory.SortWeapons(Weapons);
        if (!m_WeaponHandler) return;
        int idx = m_Inventory.Weapons.FindIndex(item => item.Id == m_WeaponHandler.m_WeaponID.Id);
        if (idx < 0) return;
        m_Inventory.SelectWeapon(idx);
        PublishWeapon(idx, true);
    }

    internal void SelectNextWeapon()
    {
        SelectWeapon(m_Inventory.GetNextWeaponIndex(), false);
    }

    //IEnumerator RoutineSelectNextWeapon()
    //{
    //    SelectWeapon(m_Inventory.GetNextWeaponIndex(), false);
    //    yield return null;
    //}
    //public void UpdateCurrentWeaponAmmo(int v)
    //{
    //    if(m_WeaponHandler.m_Ammo.m_Value != -1 )
    //    {
    //        m_WeaponHandler.m_Ammo += v;
    //    }
    //}
}
