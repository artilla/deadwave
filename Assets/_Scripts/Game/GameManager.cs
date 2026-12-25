using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using ARFPS;
using System;
using Core;

namespace ARZombieShooter
{
    [System.Serializable]
    public class Level
    {
		public string   SceneName;
		public string   LevelName;
        private string  LevelText;
        public int      UnLocked;
        public int      score;
        public float    time;
        public int      killed;
    }

    [System.Serializable]
    public class PlayerData
    {
        public int      score           = 0;
        public int      storyDay        = 0;
        public int      storyKilled     = 0;
        public float    survivalDay     = 0; // last day for survival
        public int      survivalKilled  = 0;
        public string   primaryWeapon   = "";
        public int      runCount        = 0;
        public Dictionary<string, int> headshotKills = new Dictionary<string, int>();

        public int Headshots(string weapon) =>
            !string.IsNullOrEmpty(weapon) && headshotKills != null && headshotKills.TryGetValue(weapon, out int n) ? n : 0;

        internal int RecordHeadshot(string weapon)
        {
            if (string.IsNullOrEmpty(weapon)) return 0;
            headshotKills ??= new Dictionary<string, int>();
            return headshotKills[weapon] = Headshots(weapon) + 1;
        }
    }

    public enum GamePlayMode
    {
        Story,
        Survival,
        // Campain, Ranking
    }

    public class GameManager : ARGameManager<GameManager>
    {
        [SerializeField] private bool   m_IsAR;
        [SerializeField] private bool   m_UseMouseInput = false;
        public GamePlayMode             _playMode;
        public AudioMixer               gameMixer; // Reference to audio mixer for volume changing
        public string                   masterVolumeParameter;  // Master volume parameter on the mixer
        public string                   sfxVolumeParameter;     // SFX volume parameter on the mixer
        public string                   musicVolumeParameter;   // Music volume parameter on the mixer
        protected GameDataStore         m_DataStore;
        // 
        // Private
        //
        public GameConfig               _gameConfig;
        public List<Level>              _levelList;
        private int                     _currentLevel; // completedLevel과 혼동하지 않도록한다.
        private int                     _completedLevel;

        private LevelManager            _levelManager;
        private bool                    isPaused;

        private GameObject              _player;
        private PlayerHandler           _playerHandler;
        private PlayerData              _playerData;

        #region Getter/Setter

        public static GameConfig GameConfig
        {
            get { return instance._gameConfig; }
        }

        public static bool IsAR
        {
            get { return instance ? instance.m_IsAR : false; }
        }

        public static bool UseMouseInput
        {
            get { return instance.m_UseMouseInput; }
        }

        public static bool IsPaused
        {
            get
            {
                return instance.isPaused;
            }
        }

        public int CurrentLevel
        {
            get { return _currentLevel; }
#if UNITY_EDITOR
            set { _currentLevel = value; }
#endif
        }

        public int CompletedLevel
        {
            get { return _completedLevel; }
        }

        public static GamePlayMode PlayMode
        {
            get
            {
                return instance._playMode;
            }
        }

        public static GameObject Player
        {
            get
            {
                return instance._player;
            }

            set
            {
                instance.SetPlayer(value);
            }
        }

        public static PlayerHandler PlayerHandler
        {
            get
            {
                return instance._playerHandler;
            }
        }

        public static PlayerData PlayerData
        {
            get
            {
                return instance._playerData;
            }
        }

        public static void SavePlayerData()
        {
            instance.CommitPlayerData();
        }

        private void SetPlayer(GameObject value)
        {
            _player = value;
            if( _player )
            {
                _playerHandler = _player.GetComponent<PlayerHandler>();
            }
        }

        public PlayerHandler player
        {
            get
            {
                return _playerHandler;
            }
        }

        #endregion

        #region Monobehaviour

        protected override void Awake()
        {
            //Debug.Log("[level] [GameManger] [Awake] ID: " +this.GetInstanceID());
            
            base.Awake();

            if (instance == this)
            {
                Store.Set<GameManager>(Store.GameManager, this);
                _player = GameObject.FindGameObjectWithTag("Player");
#if !UNITY_EDITOR
                m_UseMouseInput = false;
#endif
            }
            else
            {
                //Debug.Log("[level] [GameManger] instance._player: " + instance._player + ", ID: " + +this.GetInstanceID());
                if (!instance._player) {
                    instance._player = GameObject.FindGameObjectWithTag("Player");
                }

                //Debug.Log("[ar] instance.ARSession: " + instance.ARSession + ", this: " + this.ARSession);
                if (!instance.ARSession && this.ARSession)
                {
                    instance.ARSession = this.ARSession;
                    instance.ARSessionOrigin = this.ARSessionOrigin;
                }
            }
            if ( m_IsAR )
            {
            } else
            {
                if(ARSession && ARSessionOrigin )
                {
                    ARSession.SetActive(false);
                    ARSessionOrigin.SetActive(false);
                }
            }
		}

        //protected override void OnDestroy()
        //{
        //    Debug.Log("[GameManger] [OnDestroy] " + this.GetHashCode());
        //    base.OnDestroy();
        //}

        //private void OnEnable()
        //{
        //    Debug.Log("[GameManger] [OnEnable] " + this.GetHashCode());
        //}

        //private void OnDisable()
        //{
        //    Debug.Log("[GameManger] [OnDisable] " + +this.GetHashCode());
        //}

        private void Start()
        {
#if UNITY_EDITOR
            _levelManager = Store.Get<LevelManager>(Store.LevelManager);
#endif
            LoadData();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        #endregion

#if UNITY_ANDROID && !UNITY_EDITOR
        // AR Foundation handles onPause/onResume. The camera can be preempted earlier,
        // while the activity is still visible but no longer has window focus.
        UnityEngine.XR.ARFoundation.ARSession suspendedSession;
        bool activityPaused;
        bool windowFocused;
        int resumeAfterFrame;

        void OnApplicationFocus(bool focused)
        {
            if (instance != this) return;
            windowFocused = focused;
            if (!focused && !activityPaused) ReleaseCamera();
            if (focused) resumeAfterFrame = Time.frameCount + 1;
        }

        void OnApplicationPause(bool paused)
        {
            if (instance != this) return;
            activityPaused = paused;
            if (!paused) resumeAfterFrame = Time.frameCount + 1;
        }

        void ReleaseCamera()
        {
            if (suspendedSession) return;
            var session = UnityEngine.Object.FindFirstObjectByType<UnityEngine.XR.ARFoundation.ARSession>();
            // Do not take ownership of disabled sessions or cancel initial setup/permissions.
            if (!session || !session.isActiveAndEnabled || session.subsystem == null || !session.subsystem.running) return;
            suspendedSession = session;
            session.enabled = false;
            Debug.Log("[DW-AR] Session stopped on focus loss");
        }

        void Update()
        {
            // Pausing or switching scenes can invalidate the previous session. Only restart
            // the instance we stopped, after the activity and its window are both back.
            if (!suspendedSession || activityPaused || !windowFocused ||
                !Application.isFocused || Time.frameCount <= resumeAfterFrame) return;
            var session = suspendedSession;
            suspendedSession = null;
            if (session.enabled || !session.gameObject.activeInHierarchy) return;
            session.enabled = true;
            Debug.Log("[DW-AR] Session resumed after focus returned");
        }
#endif

        #region Binder Methods

        internal bool CanPlay => canSave && !SaveRecovery.Blocked && SIS.DBManager.Ready && !enteringLevel;
        internal int NextCampaignDay => Mathf.Min(_completedLevel + 1, _levelList.Count);
        private bool enteringLevel;

        public void PlayGame(int playMode)
        {
            if (!CanPlay) return;
            enteringLevel = true;
            _playMode = (GamePlayMode)playMode;
            _currentLevel = _playMode == GamePlayMode.Story ? NextCampaignDay : 1;
            DeadWave.PlayMetrics.SelectMode(_playMode, _currentLevel);
            LoadingScreenPro.LoadScene("LevelAR");
        }

        public void LoadHome()
        {
            SceneLoader.Load("ARMainMenu");
            _levelManager.OnMainMenu();
        }

        internal void RestartLevel()
        {
            _levelManager.OnRestartLevel();
        }

        internal void ContinueLevel()
        {
            //Debug.Log("[GameManger] [ContinueLevel]" + _levelManager);
            if (_levelManager._levelState != LevelState.Lose || SIS.DBManager.GetFunds("coins") < _gameConfig.ContinueFunds) return;
            _playerHandler.Inventory.SubFunds(_gameConfig.ContinueFunds);
            _levelManager.OnContinueLevel();
        }

        public bool HasNextLevel => _playMode == GamePlayMode.Story && _currentLevel < _levelList.Count;

        public void NextLevel()
        {
            if (!HasNextLevel) return;
            _currentLevel++;
            _levelManager.OnNextLevel();
        }

        public void SetPrimaryWeapon(string id)
        {
            _playerData.primaryWeapon = id;
            //_binder.playerData.primaryWeapon = id;
        }

		public void SaveLevelData(int level, int score, float time, int killed)
        {
            if (level < 1 || level > _levelList.Count) return;
            _completedLevel = Mathf.Max(_completedLevel, level);
            m_DataStore.level = _completedLevel;
            var record = new LevelSaveData(level, score, time, killed);
            m_DataStore.completedLevels.RemoveAll(entry => entry != null && entry.index == level);
            m_DataStore.completedLevels.Add(record);
            ApplyRecord(record);
        }

        private void ApplyRecord(LevelSaveData record)
        {
            if (record == null || record.index < 1 || record.index > _levelList.Count) return;
            var level = _levelList[record.index - 1];
            level.score = record.score;
            level.time = record.time;
            level.killed = record.killed;
            level.UnLocked = 1;
        }

        private void CommitPlayerData()
        {
            m_DataStore.playerData.score = _playerData.score;
            m_DataStore.playerData.primaryWeapon = _playerData.primaryWeapon;
            SaveData();
        }

#endregion

#region Public Methods

        internal void LoadNextLevel()
        {
            if (HasNextLevel) LoadLevel(_currentLevel + 1);
        }

        internal void LoadLevel(int level)
        {
            Debug.Log("[LoadLevel] level: " + level);
            _currentLevel = level;
            LoadingScreenPro.LoadScene("LevelAR");
        }

        internal void PlayerControllPause(bool pause)
        {
            isPaused = pause;
        }

        public virtual void GetVolumes(out float master, out float sfx, out float music)
        {
            //Debug.Log("[Volumes] GetVolumes: " + m_DataStore.masterVolume + ", " + m_DataStore.sfxVolume + ", " + m_DataStore.musicVolume);
            master  = m_DataStore.masterVolume;
            sfx     = m_DataStore.sfxVolume;
            music   = m_DataStore.musicVolume;
        }

        /// <summary>
        /// Set and persist game volumes
        /// </summary>
        public virtual void SetVolumes(float master, float sfx, float music, bool save)
        {
            //Debug.Log("[Volumes] SetVolumes: " + master + ", " + sfx + ", " + save);
            
            if (gameMixer == null) {
                return;
            }

            // Transform 0-1 into logarithmic -80-0
            if (masterVolumeParameter != null)
            {
                gameMixer.SetFloat(masterVolumeParameter,   LogarithmicDbTransform(Mathf.Clamp01(master)));
            }
            if (sfxVolumeParameter != null)
            {
                gameMixer.SetFloat(sfxVolumeParameter,      LogarithmicDbTransform(Mathf.Clamp01(sfx)));
            }
            if (musicVolumeParameter != null)
            {
                gameMixer.SetFloat(musicVolumeParameter,    LogarithmicDbTransform(Mathf.Clamp01(music)));
            }

            if (save)
            {
                // Apply to save data too
                m_DataStore.masterVolume    = master;
                m_DataStore.sfxVolume       = sfx;
                m_DataStore.musicVolume     = music;
                SaveData();
            }
        }
#endregion


#region Private Methods

        //**************************************************
        // called second
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "ARMainMenu" || scene.name == "LevelAR") enteringLevel = false;
            //Debug.Log("[GameManger] OnSceneLoaded: " + scene.name + ", " + mode);
            //Debug.Log("[GameManger] _levelManager: " + _levelManager);
            _levelManager = Store.Get<LevelManager>(Store.LevelManager);
            _player = GameObject.FindGameObjectWithTag("Player");
            if (_player) {
                _playerHandler = _player.GetComponent<PlayerHandler>();
            }
            //Debug.Log("[GameManger] _levelManager: " + _levelManager + ", this: " + this.GetHashCode());
            //_binder.Player = GameObject.FindGameObjectWithTag("Player");
            //if (scene.name != "MainMenu" ) {
            //    PlayerControllPause(false);
            //    SetGlobalVariables();
            //    Debug.Log("GameUIManager.instanceExists: " + GameUIManager.instanceExists);
            //if (GameUIManager.instanceExists)
            //{
            //    GameUIManager.instance.Unpause();
            //}           
            //} 
        }

        private bool canSave;

        protected void LoadData()
        {
            try
            {
                #if UNITY_EDITOR || DEVELOPMENT_BUILD || DEADWAVE_WEEKLY_TEST
                var data = LocalSave.LoadProgress(() => new GameDataStore());
#else
                var data = LocalSave.LoadProgress(() => ES3.KeyExists("GameData")
                    ? ES3.Load<GameDataStore>("GameData") : new GameDataStore());
#endif
                if (data == null || data.completedLevels == null || data.playerData == null)
                    throw new InvalidOperationException("Incomplete GameData");
                ApplyData(data);
            }
            catch (Exception error)
            {
                ApplyData(new GameDataStore());
                canSave = false;
                SaveRecovery.Report(error, "Progress could not be loaded. Playing is paused to protect your save.",
                    LoadData, () => {
                        LocalSave.ArchiveProgress();
                        ApplyData(new GameDataStore());
                        SaveData();
                    });
            }
        }

        void ApplyData(GameDataStore data)
        {
            m_DataStore = data;
            SetData();
            SetVolumes(data.masterVolume, data.sfxVolume, data.musicVolume, false);
            canSave = true;
        }

        protected virtual void SaveData()
        {
            if (!canSave) return;
            try { LocalSave.SaveProgress(m_DataStore); }
            catch (Exception error)
            {
                SaveRecovery.Report(error, "Progress was not saved. Check free space and retry before closing the game.", SaveData);
            }
        }

        void SetData()
        {
            _completedLevel = Mathf.Clamp(m_DataStore.level, 0, _levelList.Count);
            _currentLevel = _completedLevel;
            foreach (var record in m_DataStore.completedLevels) ApplyRecord(record);
            _playerData = m_DataStore.playerData;
            if (m_DataStore.playerData.primaryWeapon != null && !m_DataStore.playerData.primaryWeapon.Equals("") )
            {
                _playerData.primaryWeapon = m_DataStore.playerData.primaryWeapon;
            } else
            {
                _playerData.primaryWeapon = "pistol";
            }

            //Debug.Log("[SetData] _currentLevel: " + _currentLevel);
            //Debug.Log("[SetData] _playerData: " + _playerData.score + ", " + _playerData.primaryWeapon);
            //Debug.Log("[SetData] _playerData: " + _playerData.storyDay + ", " +_playerData.storyKilled);
            //Debug.Log("[SetData] _playerData: " + _playerData.survivalDay + ", " + _playerData.survivalKilled);
        }
#endregion


#region Utilities

        protected static float LogarithmicDbTransform(float volume)
        {
            volume = (Mathf.Log(89 * volume + 1) / Mathf.Log(90)) * 80;
            return volume - 80;
        }

#endregion

    }    

}
