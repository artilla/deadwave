using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Michsky.UI.Frost;

namespace DeadWave
{
    public class TopPanelHandler : MonoBehaviour
    {
        [Header("PANEL LIST")]
        public List<GameObject> panels = new List<GameObject>();

        // [Header("PANEL ANIMS")]
        private string panelFadeIn = "Panel In";
        private string panelFadeOut = "Panel Out";

        private GameObject currentPanel;
        private GameObject nextPanel;

        [Header("SETTINGS")]
        public int currentPanelIndex = 0;

        private Animator currentPanelAnimator;
        private Animator nextPanelAnimator;

        void Start()
        {
            Debug.Log("[Start]" + this.gameObject.name);

            currentPanel = panels[currentPanelIndex];
            currentPanelAnimator = currentPanel.GetComponent<Animator>();
            currentPanelAnimator.Play(panelFadeIn);

            Debug.Log("[TopPanelManager] currentPanel.name:" + currentPanel.name);
            //if(IsInWeapons(currentPanel))
            //{
            //    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 1.5f);
            //}
        }

        public void PanelAnim(int newPanel)
        {
            Debug.Log("[PanelAnim] name:" + gameObject.name + ", panels.Count:" + panels.Count);
            Debug.Log("[PanelAnim] newPanel:" + newPanel + ", currentPanelIndex: " + currentPanelIndex);
            if (newPanel != currentPanelIndex)
            {
                currentPanel = panels[currentPanelIndex];

                currentPanelIndex = newPanel;
                nextPanel = panels[currentPanelIndex];

                currentPanelAnimator = currentPanel.GetComponent<Animator>();
                nextPanelAnimator = nextPanel.GetComponent<Animator>();

                currentPanelAnimator.Play(panelFadeOut);
                nextPanelAnimator.Play(panelFadeIn);

                if (IsInWeapons(currentPanel))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0f);
                } else if(IsInWeapons(nextPanel))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 0.5f);
                }

                if (IsInTargetShop(currentPanel, "Item", 1))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", false, 0f);
                }
                else if (IsInTargetShop(nextPanel, "Item", 1))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", true, 0.5f);
                }
            }
        }

        private bool IsInWeapons(GameObject panel)
        {
            if (panel.name.Equals("Shop"))
            {
                TopPanelManager manager = panel.GetComponent<TopPanelManager>();
                if (manager && manager.currentPanelIndex == 0)
                {
                    return true;
                }
            }
            else if (panel.name.Equals("Weapons"))
            {
                return true;
            }
            return false;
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