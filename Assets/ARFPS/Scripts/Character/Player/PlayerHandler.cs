using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;
using System;
using Random = UnityEngine.Random;
using DeadWave;

namespace ARFPS
{
    public class PlayerHandler : Dispatcher
    {
        // Weapons under FPSCamera
        //public GameObject[] FPSWeapons;
        [SerializeField] private AudioClip          m_DeadSound;
        [SerializeField] private AudioCollection    _painSounds         = null;
        [SerializeField] private float              _nextPainSoundTime  = 0.0f;
        [SerializeField] private float              _painSoundOffset    = 0.35f;
        [SerializeField] private float              _tauntRadius        = 10.0f;
        [SerializeField] private GameObject         _meleeZoneTrigger;

        private ARFPSController     m_FpsController;
        private PlayerInventory     m_Inventory;
        private WeaponManager       m_WeaponManager;
        private AudioSource         m_AudioSource;
        private Health              m_Health;
        // Use this for initialization
        private KillCam             m_KillCam;
        private Collider            _collider;

        private LevelManager        _levelManager;

        private bool                isDead = false;
        private float               _changeWeaponTime = 0;
        private void OnEnable()
        {
            MessageDispatcher.AddListener("Player", "WeaponSelect", OnSelectWeapon, true);
            MessageDispatcher.AddListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
            Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
            MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
        }

        private void OnDisable()
        {
            MessageDispatcher.RemoveListener("Player", "WeaponSelect", OnSelectWeapon, true);
            MessageDispatcher.RemoveListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
            Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
            MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
        }

        protected override void Awake()
        {
            base.Awake();
            bool isAR = Store.Get<bool>("IsAR");
            if( isAR ) {
                GetComponent<ARHandler>().enabled = true;
            }
            m_Health            = GetComponent<Health>();
            m_AudioSource       = GetComponent<AudioSource>();
            m_FpsController     = GetComponent<ARFPSController>();
            m_Inventory         = GetComponent<PlayerInventory>();
            m_WeaponManager     = GetComponent<WeaponManager>();
            m_KillCam           = GetComponent<KillCam>();
            m_KillCam.OnComplete = this.OnKillCamComplete;

            _collider   = GetComponent<Collider>();
        }

        private void Start()
        {
            // consumer는 start 에서 
            _levelManager = Store.Get<LevelManager>(Store.LevelManager);

            //StartCoroutine(SelectWeapon());
        }

        //IEnumerator SelectWeapon()
        //{
        //    yield return new WaitForSeconds(1f);
        //    // inventory update sync?
        //    // 0가 아니라 primary weapon index로 설정
        //    m_WeaponManager.SelectAvaiableWeapon();
        //}

        // Update is called once per frame
        void Update()
        {
            if(m_FpsController.IsPaused ) {
                return;
            }

            if( !IsAlive() ) {
                HandleDead();
            }

            if (Input.GetButton("Change") && (Time.time - _changeWeaponTime > 0.5f) )
            {
                m_WeaponManager.SelectNextWeapon();
                _changeWeaponTime = Time.time;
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

        void OnLevelChanged(IMessage rMessage)
        {
            Debug.Log("[OnLevelChanged] " + rMessage);
            string cmd = (string)rMessage.Data;
            if( cmd == "Start" )
            {
                m_WeaponManager.SelectAvaiableWeapon();
            }
        }

        // UI ScrollSnap.OnWeaponPageChanged calls it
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
                if( _collider ) _collider.enabled = false;
                _meleeZoneTrigger?.SetActive(false);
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
            _levelManager?.HandlePlayerDeath();
        }

        private void OnKillCamComplete()
        {
            _levelManager?.HandlePlayerDeath();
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
            float damage        = o.damage;
            bool damageSound    = o.damageSound;
            bool painSound      = o.painSound;
            Debug.Log("[TakeDamage] damage: " + damage);
            if (IsAlive())
            {
                m_Health?.ApplyDeltaDamage(damage);
                // Do Pain / Damage Sounds
                if (AudioManager.instance)
                {
                    //if (doDamage && _damageSounds != null)
                    //    AudioManager.instance.PlayOneShotSound(_damageSounds.audioGroup,
                    //                                            _damageSounds.audioClip, transform.position,
                    //                                            _damageSounds.volume,
                    //                                            _damageSounds.spatialBlend,
                    //                                            _damageSounds.priority);

                    if (painSound && _painSounds != null && _nextPainSoundTime < Time.time)
                    {
                        AudioClip painClip = _painSounds.audioClip;
                        if (painClip)
                        {
                            _nextPainSoundTime = Time.time + painClip.length;
                            StartCoroutine(AudioManager.instance.PlayOneShotSoundDelayed(_painSounds.audioGroup,
                                                                                              painClip,
                                                                                              transform.position,
                                                                                              _painSounds.volume,
                                                                                              _painSounds.spatialBlend,
                                                                                              _painSoundOffset,
                                                                                              _painSounds.priority));
                        }
                    }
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
                m_Inventory.AddFunds(o.value);
            }
            else if (o.itemType == ItemType.RandomBullets)
            {
                m_Inventory.SetAmmo(o.productId, o.value);
            }
        }

        // ZombileHandler/Dispatch("OnEnemyKilled")
        public void OnEnemyKilled((int type, int score) o)
        {
            Debug.Log("[OnEnemyKilled] " + o + ", levelManager: " + _levelManager);
            _levelManager?.HandlePlayerScore(o.score);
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
                return weapon.RefId;
            }
            return string.Empty;
        }

        public void IncreaseCurrentAmmo()
        {
            m_Inventory.UpdateCurrentWeaponAmmo(100, true);
            //m_WeaponManager.UpdateCurrentWeaponAmmo(100);
        }
    }

}
