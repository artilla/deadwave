using System.Collections;
using System.Collections.Generic;
using Core.Utilities;
using Core.Data;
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
        public int Score;
        public string primaryWeapon;
    }

  //  public class IGameManager
  //  {
		//public delegate void d_SetNextLevel();
		//public delegate void d_LoadLevel(int level);
		//public delegate void d_SaveLevelData(int level, int score, float time, int killed);
  //      public delegate void d_SavePlayerData();

  //      public delegate void d_LoadHome();
  //      public delegate void d_RestartLevel();
  //      public delegate void d_LoadNextLevel();

  //      public delegate void d_GetVolumes(out float master, out float sfx, out float music);
  //      public delegate void d_SetVolumes(float master, float sfx, float music, bool save);

		//public d_LoadLevel      LoadLevel;
		//public d_SaveLevelData  SaveLevelData;

  //      public d_SavePlayerData SavePlayerData;

  //      public d_LoadHome       LoadHome;
  //      public d_RestartLevel   RestartLevel;
  //      public d_LoadNextLevel  LoadNextLevel;

  //      public d_GetVolumes     GetVolumes;
  //      public d_SetVolumes     SetVolumes;

  //      public List<Level>      LevelList; 
  //      public int              currentLevel; // completedLevel과 혼동하지 않도록한다.
		//public int              completedLevel;

  //      //
  //      public GameConfig GameConfig;
  //      public GameObject Player;
  //      public PlayerData playerData;
  //      public AudioMixer gameMixer;
  //  }

    public class GameManager : ARGameManager<GameManager>
    {
        [SerializeField] private bool m_IsAR;
        [SerializeField] private bool m_UseMobileInput = false;
        [SerializeField] private bool _resetDatabase = false;

        public GameConfig GameConfig
        {
            get { return _gameConfig; }
        }

        public bool isAR
        {
            get { return m_IsAR;  }
        }

        public int currentLevel
        {
            get { return _currentLevel;  }
        }

        public int completedLevel
        {
            get { return _completedLevel; }
        }

        public GameConfig   _gameConfig;
        public List<Level>  _levelList;
        private int         _currentLevel; // completedLevel과 혼동하지 않도록한다.
        private int         _completedLevel;

        /// <summary>
        /// File name of saved game
        /// </summary>
        const string        k_SavedGameFile = "save";

        /// <summary>
        /// Reference to audio mixer for volume changing
        /// </summary>
        public AudioMixer   gameMixer;

        /// <summary>
        /// Master volume parameter on the mixer
        /// </summary>
        public string       masterVolumeParameter;

        /// <summary>
        /// SFX volume parameter on the mixer
        /// </summary>
        public string       sfxVolumeParameter;

        /// <summary>
        /// Music volume parameter on the mixer
        /// </summary>
        public string       musicVolumeParameter;


        protected JsonSaver<GameDataStore> m_DataSaver;

        /// <summary>
        /// The object used for persistence
        /// </summary>
        protected GameDataStore m_DataStore;

        // 
        // Private
        //
        private LevelManager    _levelManager;
        private Camera          fpsCamera;
        private bool            isPaused;
        private GameUIManager   gameUIManager;

        private GameObject      _player;
        private PlayerHandler   _playerHandler;
        private PlayerData      _playerData;

        #region Getter/Setter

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

        public PlayerData PlayerData
        {
            get
            {
                return _playerData;
            }
        }

        public Camera FPSCamera
        {
            get
            {
                return fpsCamera;
            }
        }

        public GameUIManager GameUIManager
        {
            get
            {
                return gameUIManager;
            }
        }

        public bool IsPaused
        {
            get
            {
                return isPaused;
            }
        }

        #endregion

        #region Monobehaviour

        protected override void Awake()
        {
            Debug.Log("GameManager [Awake] " + +this.GetHashCode());
            
            Store.Set<bool>("IsAR",                     m_IsAR);
            Store.Set<bool>("UseMobileInput",           m_UseMobileInput);

            base.Awake();

            if( _resetDatabase )
            {
                ES3.DeleteKey("PlayerInventory");
            }

            if (instance == this)
            {
                Store.Set<GameManager>(Store.GameManager, this);
                _player = GameObject.FindGameObjectWithTag("Player");
                if( _player ) {
                    _playerHandler = _player.GetComponent<PlayerHandler>();
                }
                _playerData = new PlayerData();
                //_binder = Binder<IGameManager>.Bind();
                //_binder.GameConfig = _gameConfig;
                //_binder.LoadLevel += LoadLevel;
                //_binder.SaveLevelData += SaveLevelData;
                //_binder.LoadHome += LoadHome;
                //_binder.RestartLevel += RestartLevel;
                //_binder.LoadNextLevel += LoadNextLevel;
                //_binder.Player = _player;
                //_binder.SavePlayerData += SavePlayerData;
                //_binder.playerData = _playerData;

                //_binder.GetVolumes = GetVolumes;
                //_binder.SetVolumes = SetVolumes;
                //_binder.gameMixer = gameMixer;
            }
            else
            {
                Debug.Log("[ar] instance: " + instance.ARSession + ", this: " + this.ARSession);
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

        protected override void OnDestroy()
        {
            //Debug.Log("GameManager [OnDestroy] " + this.GetHashCode());
            if (instance == this)
            {
                //Binder<IGameManager>.Unbind();
                //_binder.LoadLevel -= LoadLevel;
                //_binder.SaveLevelData -= SaveLevelData;
                //_binder.LoadHome -= LoadHome;
                //_binder.RestartLevel -= RestartLevel;
                //_binder.LoadNextLevel -= LoadNextLevel;

                //_binder.GetVolumes -= GetVolumes;
                //_binder.SetVolumes -= SetVolumes;
                base.OnDestroy();
            }
		}

        private void OnEnable()
        {
            Debug.Log("GameManager [OnEnable] " + this.GetHashCode());
        }

        private void OnDisable()
        {
            Debug.Log("GameManager [OnDisable] " + +this.GetHashCode());
        }

        private void Start()
        {
            Debug.Log("GameManager [Start]");
            _levelManager = Store.Get<LevelManager>(Store.LevelManager);
            LoadData();
			SetData();
			SceneManager.sceneLoaded += OnSceneLoaded;
        }

        #endregion

        #region Binder Methods

        public void SetPrimaryWeapon(string id)
        {
            _playerData.primaryWeapon = id;
            //_binder.playerData.primaryWeapon = id;
        }

        public void NextLevel()
        {
            _completedLevel++;
            _currentLevel++;
            //_binder.currentLevel++;
            Debug.Log("NextLevel level: " + _currentLevel);
            _levelManager.StartLevel();
        }

		public void LoadLevel(int level)
        {
            LoadingScreenPro.LoadScene("LevelAR");
            //         Debug.Log("[LoadLevel] level: " + level);
            //         Binder.currentLevel = level;
            //         Level levelItem = LevelList[Binder.currentLevel - 1];
            //         Debug.Log("[LoadLevel] LevelList[Binder.currentLevel].SceneName: " + levelItem.SceneName);
            //         LoadingSceneLoader.instance?.LoadLevel(levelItem.SceneName, levelItem.LevelName);
            //Debug.Log("[LoadLevel] Binder.currentLevel: " + Binder.currentLevel);
        }

		public void SaveLevelData(int level, int score, float time, int killed)
		{
			Debug.Log("[SaveLevelData] level: " + level);
            _completedLevel = level;
            _levelList[level - 1].score = score;
            _levelList[level - 1].time = time;
            _levelList[level - 1].killed = killed;
			Debug.Log("m_DataStore.completedLevels: " + m_DataStore.completedLevels);
			if (m_DataStore.completedLevels.Count > level)
			{
				m_DataStore.completedLevels[level - 1].index = level;
				m_DataStore.completedLevels[level - 1].score = _levelList[level - 1].score;
				m_DataStore.completedLevels[level - 1].time = _levelList[level - 1].time;
				m_DataStore.completedLevels[level - 1].killed = _levelList[level - 1].killed;
			} else
			{
				m_DataStore.completedLevels.Add(new LevelSaveData(level, _levelList[level - 1].score, _levelList[level - 1].time, _levelList[level - 1].killed));
                //_binder.completedLevel = level;
                _completedLevel = level;
            }
			m_DataStore.level = _completedLevel;

            _playerData.Score += score;
            //_binder.playerData.Score += score;
            m_DataStore.playerData.Score = _playerData.Score;

            SaveData();
		}

        public void SavePlayerData()
        {
            m_DataStore.playerData.Score = _playerData.Score;
            m_DataStore.playerData.primaryWeapon = _playerData.primaryWeapon;
            SaveData();
        }

		#endregion

		#region Public Methods

		//public void GoToNextLevel() {

		//    LevelItem item = GetLevelForCurrentScene();
		//    LevelList list = levelList;
		//    int levelCount = list.Count;
		//    int index = -1;
		//    for (int i = 0; i < levelCount; i++)
		//    {
		//        if (item == list[i])
		//        {
		//            index = i + 1;
		//            break;
		//        }
		//    }
		//    if (index < 0 || index >= levelCount)
		//    {
		//        return;
		//    }
		//    LevelItem nextLevel = levelList[index];
		//    SceneManager.LoadScene(nextLevel.sceneName);          
		//}


		/// <summary>
		/// Paused player
		/// </summary>
		public void PlayerControllPause(bool pause)
        {
            Debug.Log("PlayerControllPause: " + pause);
            isPaused = pause;
        }

        internal void LoadHome()
        {
            SceneLoader.Load("MainMenu");
            _levelManager.OnMainMenu();
        }

        internal void RestartLevel()
        {
            //SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            _levelManager.OnRestartLevel();
        }

        internal void ContinueLevel()
        {
            _playerHandler.Inventory.SubFunds(_gameConfig.ContinueFunds);
            _levelManager.OnContinueLevel();
        }

        internal void LoadNextLevel()
        {
            LoadLevel(_currentLevel + 1);
        }

        //**************************************************
        // Level Management
        //

        /// <summary>
        /// Gets the id for the current level for UI display
        /// </summary>
        //public LevelItem GetLevelForCurrentScene()
        //{
        //    string sceneName = SceneManager.GetActiveScene().name;

        //    return levelList.GetLevelByScene(sceneName);
        //}

        /// <summary>
        /// Method used for completing the level
        /// </summary>
        /// <param name="">The levelId to mark as complete</param>
        /// <param name=""></param>
        //public void CompleteLevel(string levelId, int starsEarned)
        //{
        //    if (!levelList.ContainsKey(levelId))
        //    {
        //        Debug.LogWarningFormat("[GAME] Cannot complete level with id = {0}. Not in level list", levelId);
        //        return;
        //    }

        //    m_DataStore.CompleteLevel(levelId, starsEarned);
        //    SaveData();
        //}

        //**************************************************
        // Music & FX
        //
        /// <summary>
        /// Retrieve volumes from data store
        /// </summary>
        public virtual void GetVolumes(out float master, out float sfx, out float music)
        {
            master = m_DataStore.masterVolume;
            sfx = m_DataStore.sfxVolume;
            music = m_DataStore.musicVolume;
        }

        /// <summary>
        /// Set and persist game volumes
        /// </summary>
        public virtual void SetVolumes(float master, float sfx, float music, bool save)
        {
            Debug.Log("SetVolumes: " + master + ", " + sfx + ", " + save);
            // Early out if no mixer set
            if (gameMixer == null)
            {
                return;
            }

            // Transform 0-1 into logarithmic -80-0
            if (masterVolumeParameter != null)
            {
                gameMixer.SetFloat(masterVolumeParameter, LogarithmicDbTransform(Mathf.Clamp01(master)));
            }
            if (sfxVolumeParameter != null)
            {
                gameMixer.SetFloat(sfxVolumeParameter, LogarithmicDbTransform(Mathf.Clamp01(sfx)));
            }
            if (musicVolumeParameter != null)
            {
                gameMixer.SetFloat(musicVolumeParameter, LogarithmicDbTransform(Mathf.Clamp01(music)));
            }

            if (save)
            {
                // Apply to save data too
                m_DataStore.masterVolume = master;
                m_DataStore.sfxVolume = sfx;
                m_DataStore.musicVolume = music;
                SaveData();
            }
        }


        #endregion


        #region Private Methods

        private void SetGlobalVariables()
        {
            //if (GameObject.FindGameObjectWithTag("Player") != null)
            //    player = GameObject.FindGameObjectWithTag("Player");
            if (GameObject.FindGameObjectWithTag("WeaponCamera") != null)
                fpsCamera = GameObject.FindGameObjectWithTag("WeaponCamera").GetComponent<Camera>();
            if (GameObject.FindGameObjectWithTag("GameUIManager") != null)
                gameUIManager = GameObject.FindGameObjectWithTag("GameUIManager").GetComponent<GameUIManager>();
        }

        //**************************************************
        // called second
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log("OnSceneLoaded: " + scene.name + ", " + mode);
            _player = GameObject.FindGameObjectWithTag("Player");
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


        //**************************************************
        // Load & Save
        //

        /// <summary>
        /// Set up persistence
        /// </summary>
        protected void LoadData()
        {
            // If it is in Unity Editor use the standard JSON (human readable for debugging) otherwise encrypt it for deployed version
#if UNITY_EDITOR
            m_DataSaver = new JsonSaver<GameDataStore>(k_SavedGameFile);
#else
            m_DataSaver = new EncryptedJsonSaver<GameDataStore>(k_SavedGameFile);
#endif

            try
            {
                if (!m_DataSaver.Load(out m_DataStore))
                {
                    m_DataStore = new GameDataStore();
                    SaveData();
                }
            }
            catch (Exception)
            {
                Debug.Log("Failed to load data, resetting");
                m_DataStore = new GameDataStore();
                SaveData();
            }
        }

        /// <summary>
        /// Saves the gamme
        /// </summary>
        protected virtual void SaveData()
        {
			m_DataSaver.Save(m_DataStore);
        }

        void SetData()
        {
			Debug.Log("[SetData] m_DataStore.completedLevels.Count: " + m_DataStore.completedLevels.Count);
            _completedLevel = m_DataStore.level;
            _currentLevel = m_DataStore.level + 1;

            //_binder.completedLevel = m_DataStore.level;
            //_binder.currentLevel = m_DataStore.level + 1;
			Debug.Log("[SetData] Binder.completedLevel: " + m_DataStore.level);
			for (int i = 0; i < m_DataStore.completedLevels.Count; i++)
            {
				Debug.Log("m_DataStore.completedLevels[i] score:" + m_DataStore.completedLevels[i].score);
                _levelList[i].score = m_DataStore.completedLevels[i].score;
                _levelList[i].time = m_DataStore.completedLevels[i].time;
                _levelList[i].killed = m_DataStore.completedLevels[i].killed;
                _levelList[i].UnLocked = 1;
			}
            _levelList[_currentLevel-1].UnLocked = 1;
            //_binder.LevelList = _levelList;

            _playerData.Score = m_DataStore.playerData.Score;
            //_binder.playerData.Score = m_DataStore.playerData.Score;
            if (m_DataStore.playerData.primaryWeapon != null && !m_DataStore.playerData.primaryWeapon.Equals("") )
            {
                _playerData.primaryWeapon = m_DataStore.playerData.primaryWeapon;
                //_binder.playerData.primaryWeapon = m_DataStore.playerData.primaryWeapon;
            } else
            {
                _playerData.primaryWeapon = "pistol";
                //_binder.playerData.primaryWeapon = "pistol";
            }

            Debug.Log("[SetData] Binder.currentLevel: " + _currentLevel);
            Debug.Log("[SetData] _playerData: " + _playerData.Score + ", " + _playerData.primaryWeapon);
            Debug.Log("[SetData] Binder.playerData: " + _playerData.Score + ", " +_playerData.primaryWeapon);
        }
        #endregion


        #region Utilities

        /// <summary>
        /// Transform volume from linear to logarithmic
        /// </summary>
        protected static float LogarithmicDbTransform(float volume)
        {
            volume = (Mathf.Log(89 * volume + 1) / Mathf.Log(90)) * 80;
            return volume - 80;
        }

        #endregion

    }    

}
