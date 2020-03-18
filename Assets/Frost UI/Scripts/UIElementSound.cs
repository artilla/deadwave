using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ARZombieShooter;
using DeadWave;

namespace Michsky.UI.Frost
{
    public class UIElementSound : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
    {
        [Header("RESOURCES")]
        public UISfxConfig config;
        public AudioClip hoverSound;
        public AudioClip clickSound;
        public AudioClip notificationSound;

        [Header("SETTINGS")]
        public bool enableHoverSound    = true;
        public bool enableClickSound    = true;
        public bool isNotification      = false;
        public bool ignoreListenerPause = false;
        public bool useAudioManager     = false;

        private AudioSource HoverSource { get { return GetComponent<AudioSource>(); } }
        private AudioSource ClickSource { get { return GetComponent<AudioSource>(); } }
        private AudioSource NotificationSource { get { return GetComponent<AudioSource>(); } }

        void Start()
        {
            if (config)
            {
                hoverSound = config.hoverSound;
                clickSound = config.clickSound;
                notificationSound = config.notificationSound;
            }

            GameManager gameManager = Store.Get<GameManager>(Store.GameManager);

            if (!useAudioManager)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = gameManager.gameMixer.FindMatchingGroups("UI")[0];
                source.ignoreListenerPause = ignoreListenerPause;

                HoverSource.clip = hoverSound;
                ClickSource.clip = clickSound;

                HoverSource.playOnAwake = false;
                ClickSource.playOnAwake = false;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (enableHoverSound == true)
            {
                if (!useAudioManager)
                {
                    HoverSource.ignoreListenerPause = ignoreListenerPause;
                    HoverSource.PlayOneShot(hoverSound);
                }
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (enableClickSound == true)
            {
                if( useAudioManager)
                {
                    AudioManager.instance.PlayOneShotSound("UI", clickSound, transform.position, 0.5f, 0.0f, 128);
                } else
                {

                    ClickSource.ignoreListenerPause = ignoreListenerPause;
                    ClickSource.PlayOneShot(clickSound);
                }
            }
        }

        public void Notification()
        {
            if (isNotification == true)
            {
                if (!useAudioManager)
                {
                    NotificationSource.ignoreListenerPause = ignoreListenerPause;
                    NotificationSource.PlayOneShot(notificationSound);
                }
            }
        }
    }
}