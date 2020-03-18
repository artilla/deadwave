using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using ARZombieShooter;
using UnityEngine.XR.ARFoundation;
using MoreMountains.NiceVibrations;
using UnityEngine.Events;
using SIS;

namespace ARFPS
{
    public enum LevelState
    {
        None = 0,
        Intro,
        Start,
        SpawningEnemies,
        AllEnemiesSpawned,
        Stop,
        Lose,
        Win
    }

    public enum LevelMessage {
        Start = 1,
        Pause,
        StopSpawn, // Pause 후에 Main Menu로 이동 시 spawner 멈춤
        End,
        Continue,
        Complete,
        Failed
    }

    public class LevelManager : Singleton<LevelManager>
    {
        // publish (outbound)
        public static event UnityAction<LevelMessage>   LevelMessageListener;
        public static event UnityAction<float, int>     OnScoreChanged; //(float score, int killed)

        public string                   LevelName = "Level";
        public LevelState               _levelState;

        public string                   spawnerName;
        public SpawnManager             spawnManager;

        private bool                    _isAR;
        private DayAndNightControl      _timeController;
        private LevelState              oldState;
        private int                     _currentLevel;
        private int                     _levelScore;
        private float                   _levelTime;
        private int                     _levelCoins;
        private int                     _levelKilled;
        private float                   startTime;
        private float                   endTime;
        private bool                    _debug_quickStart = false;

        private IAgentManager           agentManager;
        private GameManager             _gameManager;
        private PlayerHandler           _playerHandler;
        private ARAnchorManager         _anchorManager;
        private List<Agent>             _agents = new List<Agent>();

        public int                      _NumberOfEnemies;

        public static DayAndNightControl TimeController
        {
            get { return instance._timeController; }
        }

        public int NumberOfEnemies { 
            get { return _NumberOfEnemies; }
            set { _NumberOfEnemies = value; }
        }

        public int CurrentLevel
        {
            get { return _currentLevel; }
        }

        internal string GetLevelDate()
        {
            return "Day " + _timeController.currentDay + " " +  _timeController.timeOfDay;
        }

        public int LevelScore
        {
            get { return _levelScore; }
        }

        public float LevelTime
        {
            get { return _levelTime; }
        }

        public int LevelCoins
        {
            get { return _levelCoins; }
        }

        public int LevelKilled
        {
            get { return _levelKilled; }
        }

        public int ContinueFunds
        {
            get { return _gameManager._gameConfig.ContinueFunds;  }
        }

        #region Monobehavior
        protected override void Awake()
        {
            base.Awake();

            Store.Set<LevelManager>(Store.LevelManager, this);
            agentManager = Binder<IAgentManager>.Bind();

            _timeController = GetComponent<DayAndNightControl>();
            MMVibrationManager.iOSInitializeHaptics();
        }

        private void OnEnable()
        {
            // 불특정 Component에게 보낼 때는 Message가 좋다
            MessageDispatcher.AddListener(spawnerName, "OnSpawnStarted", OnSpawnStart, true);
            MessageDispatcher.AddListener(spawnerName, "OnSpawnCompleted", OnSpawnComplete, true);
        }

        private void OnDisable()
        {
            MessageDispatcher.RemoveListener(spawnerName, "OnSpawnStarted", OnSpawnStart, true);
            MessageDispatcher.RemoveListener(spawnerName, "OnSpawnCompleted", OnSpawnComplete, true);
        }

        void Start()
        {
            //Debug.Log("[Level] [GameManger]Start PlayMode: " + GameManager.PlayMode + ",  ID: " + GameManager.instance.GetInstanceID());
            // consumer
            _gameManager = Store.Get<GameManager>(Store.GameManager);
            _playerHandler = _gameManager.player?.GetComponent<PlayerHandler>();
            _anchorManager = _gameManager.ARSessionOrigin.GetComponent<ARAnchorManager>();
            _isAR = GameManager.IsAR;
           
            agentManager.OnCreated += IncrementNumberOfEnemies;
            agentManager.OnDestroyed += DecrementNumberOfEnemies;

            // set dynamic spawn data
            if (spawnManager)
            {
                if( GameManager.PlayMode == GamePlayMode.Story )
                {
                    spawnManager.IsDynamic = true;
                    spawnManager.GenerateSpawnData(_gameManager.CurrentLevel, GameManager.GameConfig.ZombieCollection);
                    spawnManager.InstantiateSpawnSystem();
                } else
                {
                    spawnManager.InstantiateInfiniteSpawn();
                }
            }

            StartLevel();
        }

        protected override void OnDestroy()
        {
            //Debug.Log("[Level] OnDestroy agentManager: " + agentManager);
            if (agentManager != null)
            {
                agentManager.OnCreated -= IncrementNumberOfEnemies;
                agentManager.OnDestroyed -= DecrementNumberOfEnemies;
                Binder<IAgentManager>.Unbind();
            }

            MMVibrationManager.iOSReleaseHaptics();
            base.OnDestroy();
        }
        #endregion

        #region MessageDispatcher

        void OnSpawnStart(IMessage rMessage)
        {
            ChangeLevelState(LevelState.SpawningEnemies);
        }

        void OnSpawnComplete(IMessage rMessage)
        {
            ChangeLevelState(LevelState.AllEnemiesSpawned);
        }

        void OnSpawnUpdated(IMessage rMessage)
        {
        }

        #endregion

        /// <summary>
        /// 
        /// Entry Point
        /// GameManager.PlayGame() / NextLevel() 에서 level +1 해서 시작함
        /// 
        /// </summary>
        public void StartLevel()
        {
#if UNITY_EDITOR
            //if ( _gameManager.CurrentLevel == 0 )
            //{
            //    _gameManager.CurrentLevel = 1;
            //}
            _gameManager.CurrentLevel = 8;
#endif
            _currentLevel = _gameManager.CurrentLevel;
            _levelScore = 0;
            _levelCoins = 10 + (int)(Math.Floor(Math.Log10(_currentLevel) + 1) * 10);
            _levelKilled = 0;
            _levelTime = 0;

            //Debug.Log("[Level] [StartLevel] _currentLevel: " + _currentLevel + ", PlayMode: " + GameManager.PlayMode);

            if (_timeController)
            {
                if(GameManager.PlayMode == GamePlayMode.Story ) {
                    _timeController.currentDay = _currentLevel;
                } else {
                    _timeController.currentDay = 1;
                }
            }
            //KillAllEnemy()
            foreach (Agent agent in _agents) {
                agent.KillSelf();
            }
            _agents.Clear();
            NumberOfEnemies = 0;
            ChangeLevelState(LevelState.Intro);
        }

        // 하루가 지나면 spawning을 멈춘다.
        public void OnDayPassed(int currentDay)
        {
            //Debug.Log("[Level] [OnDayPassed] currentDay: " + currentDay + ", PlayMode: " + GameManager.PlayMode);
            // survival 모드에서 GameManager의 level를 변경하지 않도록 주의한다.
            if (GameManager.PlayMode == GamePlayMode.Survival)
            {
                if (_timeController)
                {
                    _timeController.currentDay++;
                    _timeController.StartDay();
                }
            }
        }

        public void OnPlayerDeath()
        {
            //Debug.Log("[OnPlayerDeath]");
            ChangeLevelState(LevelState.Lose);
        }

        public void HandlePlayerScore(int score)
        {
            _levelScore += score;
            _levelKilled++;
            OnScoreChanged?.Invoke(_levelScore, _levelKilled); // if need to update ui
            //MessageDispatcher.SendMessage("LevelManager", "OnScoreChanged", levelBinder.LevelScore, 0);
        }

        /**********************************************************************/
        #region Game UI Event Handler
        /*********************************************************************/

        public void OnMainMenu()
        {
            //Debug.Log("[Level] [OnMainMenu]");
            LevelMessageListener?.Invoke(LevelMessage.StopSpawn);
        }

        public void OnRestartLevel()
        {
            //Debug.Log("[Level] [OnRestartLevel]");
            LevelMessageListener?.Invoke(LevelMessage.StopSpawn);
            _playerHandler.Restart();
            StartLevel();
        }

        public void OnContinueLevel()
        {
            //Debug.Log("[Level] [OnContinueLevel] oldState: " + oldState);
            //Debug.Log("[Level] [OnContinueLevel] _agents.Count: " + _agents.Count);
            Vector3 position = _playerHandler.transform.position;

            int reaminCount = 5;
            if (_agents.Count > reaminCount)
            {
                var temp = _agents.GetRange(reaminCount, _agents.Count - reaminCount);
                foreach (var agent in temp)
                {
                    agent.KillSelf();
                    _agents.Remove(agent);
                }
                _NumberOfEnemies = _agents.Count;
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                Agent agent = _agents[i];
                float distance = Vector3.Distance(agent.gameObject.transform.position, position);
                if (distance < 5)
                {
                    agent.Reset();
                }
            }
            //Debug.Log("[Level] [OnContinueLevel] _agents.Count: " + _agents.Count + ", _NumberOfEnemies: " + _NumberOfEnemies);
            _playerHandler.Restart();
            ChangeLevelState(oldState);
            LevelMessageListener?.Invoke(LevelMessage.Continue);
        }

        public void OnNextLevel()
        {
            _levelState = LevelState.None;
            StartLevel();
        }

        #endregion

        #region State Handler

        void HandleIntroState()
        {
            //Debug.Log("[Level] [HandleIntroState]");
            if (!_debug_quickStart)
            {
                string title = "Day " + _gameManager.CurrentLevel;
                string desc = "Zombie is comming";
                if (GameManager.PlayMode == GamePlayMode.Survival) {
                    title = "Survival!";
                }
                GameUIManager.ShowDialog(title, desc, RoutineLevelStart);
            } else {
                RoutineLevelStart();
            }
        }

        // state call this
        void HandleWinState()
        {
            //Debug.Log("[HandleWinState] gameManager.currentLevel: " + _gameManager.currentLevel);
            this.endTime = Time.time;
            _levelTime = this.endTime - this.startTime;
            if (_timeController) {
                _timeController.StopDay();
            }
            RoutineGameOver();
        }

        void HandleLoseState()
        {
            //Debug.Log("[HandleLoseState] gameManager.currentLevel: " + _gameManager.currentLevel);
            this.endTime = Time.time;
            _levelTime = this.endTime - this.startTime;
            if (_timeController) {
                _timeController.StopDay();
            }
            // continue 선택의 경우를 위해서 일단 pause 상태로
            LevelMessageListener?.Invoke(LevelMessage.Pause);
            RoutineGameOver();
        }

        #endregion

        void RoutineLevelStart()
        {
            //Debug.Log("[Level] [RoutineLevelStart]");
            if (_timeController) {
                _timeController.StartDay();
            }
            this.startTime = Time.time;
            if (GameManager.PlayMode == GamePlayMode.Story)
            {
                // 5, 15, ..., 
                spawnManager.SetSpawnCount(_currentLevel);
            }
            LevelMessageListener?.Invoke(LevelMessage.Start);
        }

        void RoutineGameOver()
        {
            if (GameManager.PlayMode == GamePlayMode.Survival)
            {
                if(_timeController.currentDay >= GameManager.PlayerData.survivalDay && _levelKilled > GameManager.PlayerData.survivalKilled )
                {
                    GameManager.PlayerData.survivalDay      = _timeController.currentDay + _timeController.currentTime;
                    GameManager.PlayerData.survivalKilled   = _levelKilled;
                }
            } else
            {
                GameManager.PlayerData.storyDay             = _timeController.currentDay;
                GameManager.PlayerData.storyKilled          += _levelKilled;
            }
            if (_levelState == LevelState.Win)
            {
                LevelMessageListener?.Invoke(LevelMessage.Complete);
                _gameManager.SaveLevelData(_gameManager.CurrentLevel, _levelScore, _levelTime, _levelKilled);
                DBManager.IncreaseFunds("coins", (int)_levelCoins);
            }
            else
            {
                GameManager.PlayerData.score += _levelScore;
                LevelMessageListener?.Invoke(LevelMessage.Failed); // GameUIManager.OnLevelStateChanged
            }
            GameManager.SavePlayerData();
        }


        //void RoutineLevelEnd()
        //{
        //    //Debug.Log("[Level] [RoutineLevelEnd]");
        //    EventLevelStateChanged?.Invoke(LevelMessage.End);
        //}

       
        public virtual void IncrementNumberOfEnemies(Agent agent)
        {
            NumberOfEnemies++;
            SetAgentByLevel(agent);
            _agents.Add(agent);
            //Debug.Log("IncrementNumberOfEnemies: " + NumberOfEnemies);
        }

        /// <summary>
        /// Decrements the number of enemies. Called on Agent death
        /// </summary>
        public virtual void DecrementNumberOfEnemies(Agent agent)
        {
            //HandleScore(agent.score);
            NumberOfEnemies--;

            _agents.Remove(agent);
            if (NumberOfEnemies < 0)
            {
                Debug.Log("[LEVEL] There should never be a negative number of enemies. Something broke!");
                NumberOfEnemies = 0;
            }
            //Debug.Log("[ai] DecrementNumberOfEnemies: " + NumberOfEnemies);
            if (_levelState == LevelState.AllEnemiesSpawned && NumberOfEnemies == 0) {
                StartCoroutine(WaitForWrapUp());
            }
        }

        IEnumerator WaitForWrapUp()
        {
            // 죽은 좀비들 에니메이션 등....
            yield return new WaitForSeconds(1.5f);
            ChangeLevelState(LevelState.Win);
        }

        private void SetAgentByLevel(Agent agent)
        {
            agent.score = 10 + (int)(Math.Floor(Math.Log10(_currentLevel)) * 10); // (int)(Math.Floor(Math.Log10(_currentLevel) + 1) * 10);
            agent.damage = 10 + (int)(Math.Floor(Math.Log10(_currentLevel)) * 10);
            //Debug.Log("[ai] score: " + agent.score + ", damage: " + agent.damage + ", _currentLevel: " + _currentLevel);
        }

        protected virtual void ChangeLevelState(LevelState newState)
        {
            // If the state hasn't changed then return
            if (_levelState == newState) {
                return;
            }

            oldState = _levelState;
            _levelState = newState;
            //Debug.Log("[Level] ChangeLevelState: " + newState + ", old: " + oldState);
            switch (newState)
            {
                case LevelState.Intro:
                    HandleIntroState();
                    break;
                case LevelState.SpawningEnemies:
                    break;
                case LevelState.AllEnemiesSpawned:
                    // Win immediately if all enemies are already dead
                    //Debug.Log("[ChangeLevelState] NumberOfEnemies: " + NumberOfEnemies);
                    if (NumberOfEnemies == 0)
                    {
                        ChangeLevelState(LevelState.Win);
                    }
                    break;
                case LevelState.Win:
                    HandleWinState();
                    break;
                case LevelState.Lose:
                    HandleLoseState();
                    break;

            }
            //Debug.Log("levelState: " + LevelState);
        }

#if UNITY_EDITOR
        public void Test()
        {
            ChangeLevelState(LevelState.Win);
        }
#endif
    }
}