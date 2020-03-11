using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ARZombieShooter;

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
        public bool enableHoverSound = true;
        public bool enableClickSound = true;
        public bool isNotification = false;
        public bool ignoreListenerPause = false;

        private AudioSource HoverSource { get { return GetComponent<AudioSource>(); } }
        private AudioSource ClickSource { get { return GetComponent<AudioSource>(); } }
        private AudioSource NotificationSource { get { return GetComponent<AudioSource>(); } }

        private GameManager gameManager;

        void Awake()
        {
            if ( config )
            {
                hoverSound = config.hoverSound;
                clickSound = config.clickSound;
                notificationSound = config.notificationSound;
            }
        }

        private void OnDestroy()
        {
            gameManager = null;
        }

        void Start()
        {
            gameManager = Store.Get<GameManager>(Store.GameManager);

            AudioSource source = gameObject.AddComponent<AudioSource>();
            
            source.outputAudioMixerGroup = gameManager.gameMixer.FindMatchingGroups("UI")[0];
            source.ignoreListenerPause = ignoreListenerPause;
            HoverSource.clip = hoverSound;
            ClickSource.clip = clickSound;

            HoverSource.playOnAwake = false;
            ClickSource.playOnAwake = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (enableHoverSound == true)
            {
                HoverSource.ignoreListenerPause = ignoreListenerPause;
                HoverSource.PlayOneShot(hoverSound);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (enableClickSound == true)
            {
                ClickSource.ignoreListenerPause = ignoreListenerPause;
                ClickSource.PlayOneShot(clickSound);
            }
        }

        public void Notification()
        {
            if (isNotification == true)
            {
                NotificationSource.ignoreListenerPause = ignoreListenerPause;
                NotificationSource.PlayOneShot(notificationSound);
            }
        }
    }
}