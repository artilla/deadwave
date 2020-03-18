using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

namespace Michsky.UI.Frost
{
    public class TopPanelManager : MonoBehaviour
    {
        [Header("PANEL LIST")]
        public List<GameObject> panels = new List<GameObject>();

        [Header("BUTTON LIST")]
        public List<GameObject> buttons = new List<GameObject>();

        // [Header("PANEL ANIMS")]
        private string panelFadeIn = "Panel In";
        private string panelFadeOut = "Panel Out";

        // [Header("BUTTON ANIMS")]
        private string buttonFadeIn = "Hover to Pressed";
        private string buttonFadeOut = "Pressed to Normal";

        private GameObject currentPanel;
        private GameObject nextPanel;

        private GameObject currentButton;
        private GameObject nextButton;

        [Header("SETTINGS")]
        public int currentPanelIndex = 0;
        private int currentButtonlIndex = 0;

        private Animator currentPanelAnimator;
        private Animator nextPanelAnimator;

        private Animator currentButtonAnimator;
        private Animator nextButtonAnimator;

        //void Start()
        //{
        //    Debug.Log("[Start]" + this.gameObject.name);
        //    currentButton = buttons[currentPanelIndex];
        //    currentButtonAnimator = currentButton.GetComponent<Animator>();
        //    currentButtonAnimator.Play(buttonFadeIn);

        //    currentPanel = panels[currentPanelIndex];
        //    currentPanelAnimator = currentPanel.GetComponent<Animator>();
        //    currentPanelAnimator.Play(panelFadeIn);

        //    Debug.Log("[TopPanelManager] currentPanel.name:" + currentPanel.name);
        //    //if(IsInWeapons(currentPanel))
        //    //{
        //    //    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 1.5f);
        //    //}
        //}

        public void Init()
        {
            Debug.Log("[Init]" + this.gameObject.name);
            currentButton = buttons[currentPanelIndex];
            currentButtonAnimator = currentButton.GetComponent<Animator>();
            currentButtonAnimator.Play(buttonFadeIn);

            currentPanel = panels[currentPanelIndex];
            currentPanelAnimator = currentPanel.GetComponent<Animator>();
            currentPanelAnimator.Play(panelFadeIn);

            //Debug.Log("[TopPanelManager] currentPanel.name:" + currentPanel.name + ", panelFadeIn: " + panelFadeIn);
        }

        public void PanelAnim(int newPanel)
        {
            //Debug.Log("[PanelAnim] name:" + gameObject.name + ", panels.Count:" + panels.Count);
            //Debug.Log("[PanelAnim] newPanel:" + newPanel + ", currentPanelIndex: " + currentPanelIndex);
            if (newPanel != currentPanelIndex)
            {
                currentPanel = panels[currentPanelIndex];
                currentButton = buttons[currentButtonlIndex];

                currentPanelIndex = newPanel;
                currentButtonlIndex = newPanel;
                nextPanel = panels[currentPanelIndex];
                nextButton = buttons[currentButtonlIndex];

                currentPanelAnimator = currentPanel.GetComponent<Animator>();
                nextPanelAnimator = nextPanel.GetComponent<Animator>();

                currentPanelAnimator.Play(panelFadeOut);
                nextPanelAnimator.Play(panelFadeIn);

                currentButtonAnimator = currentButton.GetComponent<Animator>();
                nextButtonAnimator = nextButton.GetComponent<Animator>();

                currentButtonAnimator.Play(buttonFadeOut);
                nextButtonAnimator.Play(buttonFadeIn);
                //Debug.Log("[PanelAnim] buttonFadeIn:" + buttonFadeIn);

                if (IsInWeapons(currentPanel))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0f);
                } else if(IsInWeapons(nextPanel))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 0.1f);
                }

                if (IsInTargetShop(currentPanel, "Items", 1))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", false, 0f);
                }
                else if (IsInTargetShop(nextPanel, "Items", 1))
                {
                    MessageDispatcher.RemoveMessage("OnShow", "ItemShop");
                    MessageDispatcher.SendMessage(null, "OnShow", "ItemShop", true, 0.1f);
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