/*  This file is part of the "Simple IAP System" project by Rebound Games.
 *  You are only allowed to use these resources if you've bought them from the Unity Asset Store.
 * 	You shall not license, sublicense, sell, resell, transfer, assign, distribute or
 * 	otherwise make available to any third party the Service or the Content. */

using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using ARZombieShooter;

namespace SIS
{
    /// <summary>
    /// Displays currency value in a text component.
    /// Also updates this value in case it changed.
    /// </summary>
    public class UpdateFunds : MonoBehaviour
    {
        /// <summary>
        /// Text reference for displaying the currency value.
        /// </summary>
        public Text label;
    
        /// <summary>
        /// Name of currency to display (set via IAP Settings editor).
        /// </summary>
        public string currency;
    
        /// <summary>
        /// Time for animating the current start to end value.
        /// </summary>
        public float duration = 2;

        public AudioClip audioClip;

        //cache current currency value for accessing it later
        private int curValue;
        private AudioSource audioSource;

        private void Start()
        {
            if( audioClip )
            {
                GameManager gameManager = Store.Get<GameManager>(Store.GameManager);
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.outputAudioMixerGroup = gameManager.gameMixer.FindMatchingGroups("UI")[0];
                audioSource.playOnAwake = false;
                audioSource.clip = audioClip;
            }
        }

        void OnEnable()
        {
    	    //subscribe to successful purchase/update event,
    	    //it could be that the player obtained currency
            IAPManager.purchaseSucceededEvent += UpdateValue;
            DBManager.updatedDataEvent += UpdateValue;
    
            //update currency display right away
            if (!DBManager.GetInstance()) return;
            //get current currency value
            int funds = DBManager.GetFunds(currency);
            //display value in the UILabel
            label.text = funds.ToString();
            //store value
            curValue = funds;
        }
    
    
        void OnDisable()
        {
    	    //unsubscribe from events
            IAPManager.purchaseSucceededEvent -= UpdateValue;
            DBManager.updatedDataEvent -= UpdateValue;
        }
    
    
        //overload for calling without parameter
        void UpdateValue() { UpdateValue(null); }

        //starts a coroutine with the desired target value
        void UpdateValue(string s)
        {
            int target = DBManager.GetFunds(currency);
            if( curValue != target )
            {
                if (audioClip && audioSource)
                {
                    audioSource.Stop();
                }
                //stop existing text animation routines,
                //we don't want to have two running at the same time
                StopCoroutine("CountTo");

                //if this gameobject is active and visible in our GUI,
                //start text animation to the current currency value
                //(if it isn't active, the value will be updated in OnEnable())
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine("CountTo", target);
                }
            }
        }
    
    
        //animates label value over time
        IEnumerator CountTo(int target)
        {
    	    //remember current value as starting position
            int start = curValue;

            //over the duration defined, lerp value from start to target value
            //and set the UILabel text to this value
            if (audioClip && audioSource) {
                audioSource.Play();
            }
            for (float timer = 0; timer < duration; timer += Time.unscaledDeltaTime)
            {
                float progress = timer / duration;
                curValue = (int)Mathf.Lerp(start, target, progress);
                label.text = curValue + "";
                yield return null;
            }
            if (audioClip && audioSource) {
                audioSource.Stop();
            }
            //once the duration is over, directly set the value and text
            //to the targeted value to avoid rounding issues or inconsistency
            curValue = target;
            label.text = curValue + "";
        }
    }
}