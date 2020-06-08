using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Michsky.UI.Frost;

namespace DeadWave
{
    public class TopPanelHandler : MonoBehaviour
    {
        public bool _initOnStart = true;

        [Header("PANEL LIST")]
        public List<GameObject> panels = new List<GameObject>();

        // [Header("PANEL ANIMS")]
        private string panelFadeIn = "Panel In";
        private string panelFadeOut = "Panel Out";

        [Header("SETTINGS")]
        public int currentPanelIndex = 0;

        private GameObject      currentPanel;
        private GameObject      nextPanel;
        private Animator        currentPanelAnimator;
        private Animator        nextPanelAnimator;

        void Start()
        {
            if(_initOnStart) {
                Init();
            }
        }

        public void Init()
        {
            foreach(var panel in panels)
            {
                Animator animator = panel.GetComponent<Animator>();
                animator.Play(panelFadeOut);
            }
            currentPanel = panels[currentPanelIndex];
            SetCurrentPanel(currentPanel);
            if (IsInTargetShop(currentPanel, "Weapons", 0))
            {
                MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 0.5f);
            } else if (IsInTargetShop(currentPanel, "Item", 1) || IsInTargetShop(currentPanel, "Coins", 2))
            {
                MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", true, 0.5f);
            }

        }

        public void Hide()
        {
            currentPanel = panels[currentPanelIndex];
            currentPanelAnimator = currentPanel.GetComponent<Animator>();
            currentPanelAnimator.Play(panelFadeOut);
            if (IsInTargetShop(currentPanel, "Weapons", 0))
            {
                MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0f);
            }
            if (IsInTargetShop(currentPanel, "Items", 1) || IsInTargetShop(currentPanel, "Coins", 2))
            {
                MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", false, 0f);
            }
        }

        public void PanelAnim(int newPanel)
        {
            //Debug.Log("[PanelAnim] name:" + gameObject.name + ", panels.Count:" + panels.Count);
            //Debug.Log("[PanelAnim] newPanel:" + newPanel + ", currentPanelIndex: " + currentPanelIndex);
            if (newPanel != currentPanelIndex)
            {
                currentPanel = panels[currentPanelIndex];
                currentPanelAnimator = currentPanel.GetComponent<Animator>();
                currentPanelAnimator.Play(panelFadeOut);

                currentPanelIndex = newPanel;
                nextPanel = panels[currentPanelIndex];
                SetCurrentPanel(nextPanel);
                
                if (IsInTargetShop(currentPanel, "Weapons", 0))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0f);
                } else if(IsInTargetShop(nextPanel, "Weapons", 0))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 0.5f);
                }

                if (IsInTargetShop(currentPanel, "Items", 1) || IsInTargetShop(currentPanel, "Coins", 2))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", false, 0f);
                }
                else if (IsInTargetShop(nextPanel, "Items", 1) || IsInTargetShop(currentPanel, "Coins", 2))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", true, 0.5f);
                }
            }
        }

        private void SetCurrentPanel(GameObject panel)
        {
            //Debug.Log("[TopPanelManager] panel.name: " + panel.name + ", " + panelFadeIn);
            currentPanelAnimator = panel.GetComponent<Animator>();
            currentPanelAnimator.Play(panelFadeIn);
            TopPanelManager _topPanelManager = panel.GetComponent<TopPanelManager>();
            if (_topPanelManager)
            {
                _topPanelManager.Init();
            }
            if (panel.name.Equals("Shop"))
            {
                CustomShopManager.GetInstance().Init();
            }
        }

        private bool IsInTargetShop(GameObject panel, string target, int index)
        {
            if (panel.name.Equals("Shop"))
            {
                TopPanelManager manager = panel.GetComponent<TopPanelManager>();
                if (manager && manager.currentPanelIndex == index)
                {
                    return true;
                }
            }
            else if (panel.name.Equals(target))
            {
                return true;
            }
            return false;
        }
    }
}