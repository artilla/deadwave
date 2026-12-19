using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;
using System;
using Random = UnityEngine.Random;
using DeadWave;
using UnityEngine.XR.ARFoundation;
using ARZombieShooter;

namespace ARFPS
{
    public class PlayerHandler : Dispatcher
    {
        // Weapons under FPSCamera
        //public GameObject[] FPSWeapons;
        [SerializeField] private AudioClip          m_DeadSound;
        [SerializeField] private AudioCollection    _damageSounds = null;
        [SerializeField] private AudioCollection    _painSounds         = null;
        [SerializeField] private float              _nextPainSoundTime  = 0.0f;
        [SerializeField] private float              _painSoundOffset    = 0.35f;
        [SerializeField] private float              _tauntRadius        = 10.0f;
        [SerializeField] private GameObject         _meleeZoneTrigger;
        [SerializeField] private AISoundEmitter     _soundEmitter = null;
        [SerializeField] private float              _walkRadius = 0.0f;
        [SerializeField] private float              _bloodRadiusScale = 6.0f;
        [SerializeField] private CameraBloodEffect  _cameraBloodEffect = null;
        [SerializeField] private GameObject         _bloodEffect;
        [SerializeField] int                        _bloodParticlesBurstAmount = 10;

        private ARFPSController                     m_FpsController;
        private PlayerInventory                     m_Inventory;
        private WeaponManager                       m_WeaponManager;
        private AudioSource                         m_AudioSource;
        private Health                              m_Health;
        // Use this for initialization
        private KillCam                             m_KillCam;
        private Collider                            _collider;

        private ParticleSystem                      _bloodParticles;
        private LevelManager                        _levelManager;

        private bool                                isDead = false;
        private float                               _changeWeaponTime = 0;
        private bool                                _isAR;

        public PlayerInventory Inventory { get { return m_Inventory; } }

        protected override void Awake()
        {
            base.Awake();
            bool isAR = GameManager.IsAR;
            if( isAR ) {
                GetComponent<ARHandler>().enabled = true;
            }
            m_Health                = GetComponent<Health>();
            m_AudioSource           = GetComponent<AudioSource>();
            m_FpsController         = GetComponent<ARFPSController>();
            m_Inventory             = GetComponent<PlayerInventory>();
            m_WeaponManager         = GetComponent<WeaponManager>();
            m_KillCam               = GetComponent<KillCam>();
            m_KillCam.OnComplete    = this.OnKillCamComplete;

            _collider   = GetComponent<Collider>();
            GameManager.Player = this.gameObject;
        }

        private void Start()
        {
            // consumer는 start 에서 
            _levelManager = Store.Get<LevelManager>(Store.LevelManager);
            // 나머지 초기화는 level 시작 시에(OnLevelChanged) 
        }

        void OnARSessionStateChanged(ARSessionStateChangedEventArgs arg)
        {
            Debug.Log(this.name + " [OnARSessionStateChanged] state: " + arg.state);
        }

        private void OnEnable()
        {
            LevelManager.LevelMessageListener += OnLevelStateChanged;
            ARSession.stateChanged += OnARSessionStateChanged;
            //Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
            MessageDispatcher.AddListener("Player", "WeaponSelect", OnSelectWeapon, true);
            MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
        }

        private void OnDisable()
        {
            LevelManager.LevelMessageListener -= OnLevelStateChanged;
            ARSession.stateChanged -= OnARSessionStateChanged;
            //Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
            MessageDispatcher.RemoveListener("Player", "WeaponSelect", OnSelectWeapon, true);
            MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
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

            // Calculate sound emitter radius
            if (_soundEmitter != null && Time.frameCount > 50)
            {
                float newRadius = Mathf.Max(_walkRadius, (100.0f - m_Health.Value) / _bloodRadiusScale);
                _soundEmitter.SetRadius(newRadius);
            }

            if (Input.GetButton("Change") && (Time.time - _changeWeaponTime > 0.5f) )
            {
                m_WeaponManager.SelectNextWeapon();
                _changeWeaponTime = Time.time;
            }

#if UNITY_EDITOR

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
#endif
        }

        // Only an explicit choice in the results armory overrides an in-run weapon switch.
        internal bool EquipPrimaryOnResume { private get; set; }

        void OnLevelStateChanged(LevelMessage message)
        {
            if (message != LevelMessage.Start && message != LevelMessage.Continue) return;
            if (m_WeaponManager.TrialWeapon) return;
            if (m_Inventory.GetActiveIndex() == -1)
            {
                m_WeaponManager.SelectAvailableWeapon();
                EquipPrimaryOnResume = false;
            }
            else if (EquipPrimaryOnResume)
            {
                int slot = m_Inventory.Weapons.FindIndex(w => w.Id == GameManager.PlayerData.primaryWeapon);
                if (slot < 0) return;
                m_WeaponManager.SelectWeapon(slot, true);
                EquipPrimaryOnResume = false;
            }
        }

        protected void OnGameStateChanged(IMessage rMessage)
        {
            GameState state = (GameState)rMessage.Data;
            //Debug.Log("OnGameStateChanged: " + state.Current);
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

        // UI ScrollSnap.OnWeaponPageChanged calls it
        void OnSelectWeapon(IMessage rMessage)
        {
            //Debug.Log("[OnSelectWeapon] " + rMessage);
            if (!isDead)
            { // WaitForKilCam 동안 change 버튼 click할 경우 버그 발생
                m_WeaponManager.SelectWeapon((int)rMessage.Data);
            }
        }

        // Restart level or Continue level
        public void Restart()
        {
            isDead = false;
            if (_collider) _collider.enabled = true;
            _meleeZoneTrigger?.SetActive(true);
            _soundEmitter.gameObject.SetActive(true);
            m_Health.Fill();
            m_WeaponManager.TakeOutWeapon();
            m_KillCam.ResetDeadBody();
            if (_cameraBloodEffect) _cameraBloodEffect.Reset();
        }

        private void HandleDead()
        {
            if( !isDead )
            {
                isDead = true;
                if( _collider ) _collider.enabled = false;
                _meleeZoneTrigger?.SetActive(false);
                _soundEmitter.gameObject.SetActive(false);
                m_WeaponManager.TakeInWeapon();
                if (m_DeadSound != null)
                {
                    AudioManager.instance.PlayOneShotSound(_damageSounds.audioGroup,
                                                            m_DeadSound, transform.position,
                                                            _damageSounds.volume,
                                                            _damageSounds.spatialBlend,
                                                            _damageSounds.priority);

                }
                StartCoroutine(WaitForDeath());
                //m_KillCam.StartKillCam();
            }
        }

        IEnumerator WaitForDeath()
        {
            var ui = GameUIManager.instance;
            if (ui)
            {
                ui.GetComponentInChildren<PlayerUIHandler>(true)?.HideForDeath();
                ui.GetComponentInChildren<InputUIHandler>(true)?.HideForDeath();
            }
            m_KillCam.StartDeadBody();
            if (_levelManager && GameManager.PlayMode == GamePlayMode.Story)
            {
                var guidance = _levelManager.Guidance;
                guidance.OfferSkip();
                float until = Time.time + 3f;
                while (isDead && Time.time < until && !guidance.SkipRequested) yield return null;
                if (!isDead) yield break;
                guidance.HideSkip();
            }
            else yield return new WaitForSeconds(3);
            _levelManager?.OnPlayerDeath();
        }

        private void OnKillCamComplete()
        {
            _levelManager?.OnPlayerDeath();
        }

        public Transform GetTransform()
        {
            return this.transform;
        }

        public bool IsAlive()
        {
            if( m_Health ) {
                return m_Health.IsAlive;
            }
            return false;
        }

        #region Dispatch Methods

        public void Test()
        {
            //m_Health.Value = 0;
            m_WeaponManager.SelectNextWeapon();
        }

        public void OnFire(int soundRadius)
        {
            //Debug.Log("[OnFire] soundRadius: " + soundRadius);
            // Emit a sound according the weapon propeties
            _soundEmitter.SetRadius(soundRadius);
        }

        //public void TakeDamage((Transform trigger, float damage, bool damageSound, bool painSound) o)
        //{
        //    Debug.Log("[TakeDamage] o: " + o);
        //}

        public void TakeDamage(Transform trigger, float damage, bool damageSound, bool painSound)
        {
            //Debug.Log("[TakeDamage] damage: " + damage);
            if (IsAlive())
            {
                // todo: test
                m_Health?.ApplyDeltaDamage(damage);
                if (_cameraBloodEffect != null)
                {
                    _cameraBloodEffect.minBloodAmount = (1.0f - m_Health.Value / 100.0f) * 0.5f;
                    _cameraBloodEffect.bloodAmount = Mathf.Min(_cameraBloodEffect.minBloodAmount + 0.3f, 0.8f);
                }
                if(!_bloodParticles)
                {
                    GameObject go = Instantiate(_bloodEffect, trigger.position, Camera.main.transform.rotation) as GameObject;
                    _bloodParticles = go.GetComponent<ParticleSystem>();
                } else
                {
                    _bloodParticles.transform.position = trigger.position;
                    _bloodParticles.transform.rotation = Camera.main.transform.rotation;
                }
                //_bloodParticles.Emit(_bloodParticlesBurstAmount);
                _bloodParticles.Play();
                // Do Pain / Damage Sounds
                if (AudioManager.instance)
                {
                    if (damageSound && _damageSounds != null)
                        AudioManager.instance.PlayOneShotSound(_damageSounds.audioGroup,
                                                                _damageSounds.audioClip, transform.position,
                                                                _damageSounds.volume,
                                                                _damageSounds.spatialBlend,
                                                                _damageSounds.priority);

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
            }
        }

        public void OnPickUp(ItemType itemType, float value, string productId)
        {
            if (_levelManager) _levelManager.Guidance?.Collected();
            //Debug.Log("[OnPickUp] " + itemType + ", " + value + ", " + productId);
            if ( itemType == ItemType.Hp )
            {
                GetHealed(value);
            } else if( itemType == ItemType.Gold )
            {
                m_Inventory.AddFunds(value);
            }
            else if (itemType == ItemType.RandomBullets)
            {
                m_Inventory.UpdateAmmo(productId, value);
            }
        }

        internal void CreditKill(ZombieHandler enemy, int points, bool head)
        {
            string weapon = head && m_WeaponManager ? m_WeaponManager.ActiveId : null;
            _levelManager?.HandlePlayerScore(points, enemy, head, weapon);
            if (weapon != null && DeadWave.WeaponMastery.IsUnlock(GameManager.PlayerData.Headshots(weapon)))
                m_WeaponManager.RefreshMastery();
        }

        public void OnEnemyKilled(int type, int score)
        {
            //Debug.Log("[OnEnemyKilled] " + type + " " +  score + ", levelManager: " + _levelManager);
            _levelManager?.HandlePlayerScore(score);
        }

        #endregion

        private void GetHealed(float value)
        {
            m_Health.ApplyHeal(value);
        }

        public string GetRandomBulletId()
        {
            List<ItemID> weapons = m_Inventory.Weapons.FindAll(t => (t.Usage != -1));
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
