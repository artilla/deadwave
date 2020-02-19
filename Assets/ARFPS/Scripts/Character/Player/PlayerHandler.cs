using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;
using System;
using Random = UnityEngine.Random;

namespace ARFPS
{
    public class PlayerHandler : Dispatcher
    {
        public PlayerInventory              m_Inventory;
        // Weapons under FPSCamera
        //public GameObject[] FPSWeapons;
        [SerializeField] private AudioClip  m_HitSound;
        [SerializeField] private AudioClip  m_DeadSound;

        [SerializeField] private GameObject _meleeZoneTrigger;

        private ARFPSController m_FpsController;
        private PlayerInventory m_PlayerInventory;
        private WeaponManager   m_WeaponManager;
        private AudioSource     m_AudioSource;
        //private PainFader m_PainFader;s
        private Health          m_Health;
        // Use this for initialization
        private KillCam         m_KillCam;

        private ILevelManager levelManager;

        private bool isDead = false;

        private void OnEnable()
        {
            MessageDispatcher.AddListener("Player", "WeaponSelect", OnSelectWeapon, true);
            Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
            MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
        }

        private void OnDisable()
        {
            MessageDispatcher.RemoveListener("Player", "WeaponSelect", OnSelectWeapon, true);
            Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
            MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
        }

        protected override void Awake()
        {
            base.Awake();
            bool isAR = Store.Get<bool>("IsAR");
            if( isAR )
            {
                GetComponent<ARHandler>().enabled = true;
            }
            m_KillCam           = GetComponent<KillCam>();
            m_KillCam.OnComplete = this.OnKillCamComplete;
            m_Health            = GetComponent<Health>();
            m_AudioSource       = GetComponent<AudioSource>();
            m_FpsController     = GetComponent<ARFPSController>();
            m_PlayerInventory   = GetComponent<PlayerInventory>();
            m_WeaponManager     = GetComponent<WeaponManager>();
        }

        private void Start()
        {
            // consumer는 start 에서 
            levelManager = Binder<ILevelManager>.Bind();

            // inventory update sync?
            // 0가 아니라 primary weapon index로 설정
            m_WeaponManager.SelectAvaiableWeapon();
        }

        // Update is called once per frame
        void Update()
        {
            if(m_FpsController.IsPaused ) {
                return;
            }

            if( !IsAlive() ) {
                HandleDead();
            }

            if (Input.GetKeyDown("space"))
            {
                print("space key was pressed");
                TakeDamage((10, true, true));
            }
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                print("Alpah1 was pressed");
                m_WeaponManager.SelectWeapon(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                print("Alpah2 was pressed");
                m_WeaponManager.SelectWeapon(1);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                print("Alpah3 was pressed");
                m_WeaponManager.SelectWeapon(2);
            }
        }

        void OnSelectWeapon(IMessage rMessage)
        {
            Debug.Log("[OnSelectWeapon] " + rMessage);
            m_WeaponManager.SelectWeapon((int)rMessage.Data);
        }

        protected void OnGameStateChanged(IMessage rMessage)
        {
            GameState state = (GameState)rMessage.Data;
            Debug.Log("OnGameStateChanged: " + state.Current);
            switch (state.Current)
            {
                case GameState.State.Paused:
                case GameState.State.GameOver:
                    //pauseButton.SetActive(false);
                    //OpenPauseMenu();
                    m_FpsController.SetPause(true);
                    break;
                case GameState.State.Normal:
                    m_FpsController.SetPause(false);
                    //pauseButton.SetActive(true);
                    //ClosePauseMenu();
                    break;
            }
        }

        private void HandleDead()
        {
            if( !isDead )
            {
                isDead = true;
                if( _meleeZoneTrigger )
                {
                    _meleeZoneTrigger.SetActive(false);
                }
                if (m_AudioSource != null && m_DeadSound != null)
                {
                    m_AudioSource.clip = m_DeadSound;
                    m_AudioSource.Play();
                }
                StartCoroutine(WaitForDeath());
                //m_KillCam.StartKillCam();
            }
        }

        IEnumerator WaitForDeath()
        {
            m_KillCam.StartDeadBody();
            yield return new WaitForSeconds(5);
            levelManager?.HandlePlayerDeath?.Invoke();
        }

        private void OnKillCamComplete()
        {
            levelManager?.HandlePlayerDeath?.Invoke();
        }

        public Transform GetTransform()
        {
            return this.transform;
        }

        public bool IsAlive()
        {
            if( m_Health )
            {
                return m_Health.IsAlive;
            }
            return false;
        }


        #region Dispatch Methods

        public void TakeDamage((float damage, bool damageSound, bool painSound) o)
        {
            float damage = o.damage;
            bool damageSound = o.damageSound;

            Debug.Log("[TakeDamage] damage: " + damage);
            if (IsAlive())
            {
                if (m_Health)
                {
                    m_Health.ApplyDeltaDamage(damage);
                }
                if (damageSound && m_AudioSource && m_HitSound)
                {
                    //m_AudioSource.clip = m_HitSound;
                    m_AudioSource.PlayOneShot(m_HitSound, 0.5f);
                }
                MessageDispatcher.SendMessage(null, "PainFader", 0, 0);
            }
        }

        public void OnPickUp((ItemType itemType, float value, string productId) o)
        {
            Debug.Log("[OnPickUp] " + o);
            if ( o.itemType == ItemType.Hp )
            {
                GetHealed(o.value);
            } else if( o.itemType == ItemType.Gold )
            {
                m_PlayerInventory.AddFunds(o.value);
            }
            else if (o.itemType == ItemType.RandomBullets)
            {
                m_Inventory.SetAmmo(o.productId, o.value);
            }
        }

        public void OnEnemyKilled((int type, int score) o)
        {
            Debug.Log("[OnEnemyKilled] " + o);
            levelManager?.HanldePlayerScore?.Invoke(o.score);
        }

        #endregion

        private void GetHealed(float value)
        {
            m_Health.ApplyHeal(value);
        }

        public string GetRandomBulletId()
        {
            List<ItemID> weapons = m_Inventory.Compartments.FindAll(t => (t.Type == ItemType.Weapon && t.Usage != -1));
            int rnd = Random.Range(0, weapons.Count);
            ItemID weapon = weapons[rnd];
            if (weapon) {
                return weapon.Id;
            }
            return string.Empty;
        }

        public void IncreaseCurrentAmmo()
        {
            m_WeaponManager.UpdateCurrentWeaponAmmo(100);
        }
    }

}
