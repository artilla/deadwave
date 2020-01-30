using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;

namespace ARFPS
{
    public class PlayerHandler : Dispatcher
    {

        public PlayerInventory m_Inventory;         
        // Weapons under FPSCamera
        public GameObject[] FPSWeapons;

        private ARFPSController m_FpsController;
        private WeaponHandler m_WeaponHandler;

        [SerializeField] private AudioClip m_HitSound;
        [SerializeField] private AudioClip m_DeadSound;

        private AudioSource m_AudioSource;
        //private PainFader m_PainFader;s
        private Health m_Health;
        // Use this for initialization

        private KillCam m_KillCam;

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

        private void Start()
        {
            levelManager = Binder<ILevelManager>.Bind();
            m_KillCam = GetComponent<KillCam>();
            m_KillCam.OnComplete = this.OnKillCamComplete;
            m_Health = GetComponent<Health>();
            m_AudioSource = GetComponent<AudioSource>();
            m_FpsController = GetComponent<ARFPSController>();
            
            SelectWeapon(0);
        }

        // Update is called once per frame
        void Update()
        {
            if(m_FpsController.IsPaused )
            {
                return;
            }

            if( !IsAlive() )
            {
                HandleDead();
            }

            if (Input.GetKeyDown("space"))
            {
                print("space key was pressed");
                TakeDamage(10);
            }
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                print("Alpah1 was pressed");
                SelectWeapon(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                print("Alpah2 was pressed");
                SelectWeapon(1);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                print("Alpah3 was pressed");
                SelectWeapon(2);
            }
        }

        void OnSelectWeapon(IMessage rMessage)
        {
            Debug.Log("[OnSelectWeapon] " + rMessage);
            SelectWeapon((int)rMessage.Data);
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
                    m_FpsController.setPause(true);
                    break;
                case GameState.State.Normal:
                    //pauseButton.SetActive(true);
                    //ClosePauseMenu();
                    break;
            }
        }

        void SelectWeapon(int index)
        {
            if (m_Inventory.GetActiveIndex() != index)
            {
                WeaponID weapon = m_Inventory.SelectWeapon(index);
                print("index: " + index + ", weapon: " + weapon);
                if (weapon)
                {
                    if (m_WeaponHandler)
                    {
                        m_WeaponHandler.Deactivate();
                    }

                    WeaponHandler handler = GetWeaponHandler(weapon);
                    Debug.Log("handler: " + handler.gameObject);
                    if (handler)
                    {
                        m_WeaponHandler = handler;
                        m_WeaponHandler.ActivateTakeOut();
                        m_WeaponHandler.Owner = this;
                    }
                    MessageDispatcher.SendMessage(null, "Weapon", m_Inventory.Compartments, 0);
                }
            } else
            {
                //m_WeaponHandler.ActivateTakeOut();
            }
        }

        private WeaponHandler GetWeaponHandler(WeaponID weapon)
        {
            for (int i = 0; i < FPSWeapons.Length; i++)
            {
                WeaponHandler handler = FPSWeapons[i].GetComponent<WeaponHandler>();
                if (handler && handler.m_WeaponID.Id == weapon.Id)
                {
                    return handler;
                }
            }
            return null;
        }

        private void HandleDead()
        {
            if( !isDead )
            {
                isDead = true;
                if (m_AudioSource != null && m_DeadSound != null)
                {
                    m_AudioSource.clip = m_DeadSound;
                    m_AudioSource.Play();
                }
                m_KillCam.StartKillCam();
            }
        }

        private void OnKillCamComplete()
        {
            levelManager?.OnPlayerDied?.Invoke();
        }

        public void TakeDamage(float damage)
        {
            Debug.Log("[TakeDamage] damage: " + damage);
            if ( IsAlive() )
            {
                if (m_Health)
                {
                    m_Health.ApplyDamage(damage);
                }
                if (m_AudioSource && m_HitSound )
                {
                    //m_AudioSource.clip = m_HitSound;
                    m_AudioSource.PlayOneShot(m_HitSound, 0.5f);
                }
                //Debug.Log("m_PainFader: " + m_PainFader);
                //if (m_PainFader != null)
                //{
                //    m_PainFader.StartFade();
                //}
                MessageDispatcher.SendMessage(null, "PainFader", 0, 0);
            }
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

        public void OnPickUp((ItemType itemType, float value) o)
        {
            if( o.itemType == ItemType.Hp )
            {
                GetHealed(o.value);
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
    }

}
