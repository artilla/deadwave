using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using ARZombieShooter;

namespace ARFPS
{
    public enum LevelState
    {
        None = 0,
        Intro,
        Building,
        SpawningEnemies,
        AllEnemiesSpawned,  
        Lose,
        Win
    }

    public enum LevelMode
    {
        Story,
        TimeAttack,
    }

    public class LevelManager : Singleton<LevelManager>
    {
        public delegate void d_OnScoreChanged(float score, int killed);
        public delegate void d_OnLevelFailed();
        public delegate void d_OnLevelCompleted();
        public delegate void d_OnPlayerDied();       

        // publish (outbound)
        public d_OnScoreChanged     OnScoreChanged;
        public d_OnLevelFailed      OnLevelFailed;
        public d_OnLevelCompleted   OnLevelCompleted;

        public string           LevelName = "Level";
        public LevelMode        _levelMode = LevelMode.Story;
        public LevelState       LevelState { get; protected set; }

        public string           spawnerName;
        public SpawnManager     spawnManager;
        
        public int              NumberOfEnemies { get; protected set; }

        public DayAndNightControl TimeController {
            get { return _timeController; }
        }

        public float    LevelTime {
            get { return _levelTime; }
        }
        public int      LevelScore
        {
            get { return _levelScore; }
        }
        public int      LevelKilled
        {
            get { return _levelKilled; }
        }

        private DayAndNightControl _timeController;
        private float   _levelTime;
        private int     _levelScore;
        private int     _levelKilled;
        private float   startTime;
        private float   endTime;
        private bool    _quickStart = true;
        
        IAgentManager agentManager;

        private GameManager     _gameManager;
        private List<Agent>     _agents = new List<Agent>();


        #region Monobehavior
        protected override void Awake()
        {
            Debug.Log("[Level] Awake");
            base.Awake();

            Store.Set<LevelManager>(Store.LevelManager, this);
            agentManager = Binder<IAgentManager>.Bind();

            _timeController = GetComponent<DayAndNightControl>();
        }

        private void OnEnable()
        {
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
            // consumer
            _gameManager = Store.Get<GameManager>(Store.GameManager);
 
            Debug.Log("m_AgentManager Bind:" + agentManager);

            agentManager.OnCreated += IncrementNumberOfEnemies;
            agentManager.OnDestroyed += DecrementNumberOfEnemies;

            // set dynamic spawn data
            if(spawnManager)
            {
                spawnManager.GenerateSpawnData(_gameManager.currentLevel, _gameManager.GameConfig.enemies);
                spawnManager.InstantiateSpawnSystem();
            }


            StartLevel();
        }

        protected override void OnDestroy()
        {
            Debug.Log("[Level] OnDestroy agentManager: " + agentManager);
            if(agentManager != null)
            {
                agentManager.OnCreated -= IncrementNumberOfEnemies;
                agentManager.OnDestroyed -= DecrementNumberOfEnemies;
                Binder<IAgentManager>.Unbind();
            }

            base.OnDestroy();
        }
        #endregion

        #region MessageDispatcher

        void OnSpawnUpdated(IMessage rMessage)
        { 
        }

        void OnSpawnStart(IMessage rMessage)
        {
            Debug.Log("[Level] OnSpawnStart");
            string output = string.Format("{0} Start!!!", LevelName);
            CommonUI.DisplayMessage(output);
        }


        void OnSpawnComplete(IMessage rMessage)
        {
            Debug.Log("[Level] OnSpawnComplete");
            CommonUI.DisplayMessage("OnSpawnComplete");
            ChangeLevelState(LevelState.AllEnemiesSpawned);
        }

        #endregion

        /// <summary>
        /// 
        /// Entry Point
        /// 
        /// </summary>
        public void StartLevel()
        {
            if(_timeController) {
                _timeController.currentDay = _gameManager.currentLevel;
            }
            //KillAllEnemy()
            foreach (Agent agent in _agents) {
                agent.KillSelf();
            }
            _agents.Clear();
            _levelScore = 0;
            _levelKilled = 0;
            _levelTime = 0;
            ChangeLevelState(LevelState.Intro);
        }

        void HandleLevelStart()
        {
            Debug.Log("[Level] [HandleLevelStart]");
            if( !_quickStart)
            {
                string title = "Day " + _gameManager.currentLevel;
                string desc = "Zombie is comming";
                GameUIManager.ShowDialog(title, desc, RoutineLevelStart);
            } else
            {
                RoutineLevelStart();
            }
        }

        void RoutineLevelStart()
        {
            Debug.Log("[Level] [RoutineLevelStart]");
            if( _timeController ) {
                _timeController.start = true;
            }
            this.startTime = Time.time;
            MessageDispatcher.SendMessage(null, "OnLevelChanged", "LevelManager", "Start", 0);
        }

        // 하루가 지나면 spawning을 멈춘다.
        public void OnDayPassed(int currentDay)
        {
            Debug.Log("[Level] [OnDayPassed] currentDay: " + currentDay);
            RoutineLevelEnd();
            //ChangeLevelState(LevelState.Win);
        }

        void RoutineLevelEnd()
        {
            Debug.Log("[Level] [RoutineLevelEnd]");
            MessageDispatcher.SendMessage(null, "OnLevelChanged", "LevelManager", "End", 0);
        }

        public void HandlePlayerDeath()
        {
            Debug.Log("[HandlePlayerDeath]");
            ChangeLevelState(LevelState.Lose);
        }

        public void HandlePlayerScore(int score)
        {
            _levelScore += score;
            _levelKilled++;
            OnScoreChanged?.Invoke(_levelScore, _levelKilled); // if need to update ui
            //MessageDispatcher.SendMessage("LevelManager", "OnScoreChanged", levelBinder.LevelScore, 0);
        }

        void HandleGameOver()
        {
            Debug.Log("[HandleGameOver] gameManager.currentLevel: " + _gameManager.currentLevel);
            this.endTime = Time.time;
            _levelTime = this.endTime - this.startTime;
            StartCoroutine(_RoutineGameOver());
        }

        IEnumerator _RoutineGameOver()
        {
            yield return new WaitForSeconds(3);
            Debug.Log("[_RoutineGameOver] levelBinder.LevelTime: " + _levelTime);
            if (LevelState == LevelState.Win)
            {
                _gameManager.SaveLevelData(_gameManager.currentLevel, _levelScore, _levelTime, _levelKilled);
                OnLevelCompleted?.Invoke(); // GameUIManager.OnLevelCompleted
            }
            else
            {
                OnLevelFailed?.Invoke(); // GameUIManager.OnLevelFailed
            }

        }
        /// <summary>
        /// Increments the number of enemies. Called on Agent spawn
        /// </summary>
        public virtual void IncrementNumberOfEnemies(Agent agent)
        {
            NumberOfEnemies++;
            _agents.Add(agent);
            Debug.Log("IncrementNumberOfEnemies: " + NumberOfEnemies);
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
            Debug.Log("DecrementNumberOfEnemies: " + NumberOfEnemies);
            if (LevelState == LevelState.AllEnemiesSpawned && NumberOfEnemies == 0)
            {
                ChangeLevelState(LevelState.Win);
            }
        }

        protected virtual void ChangeLevelState(LevelState newState)
        {
            // If the state hasn't changed then return
            if (LevelState == newState)
            {
                return;
            }

            LevelState oldState = LevelState;
            LevelState = newState;
            Debug.Log("[Level] ChangeLevelState: " + newState);
            switch (newState)
            {
                case LevelState.Intro:
                    HandleLevelStart();
                    break;
                case LevelState.SpawningEnemies:
                    break;
                case LevelState.AllEnemiesSpawned:
                    // Win immediately if all enemies are already dead
                    Debug.Log("[ChangeLevelState] NumberOfEnemies: " + NumberOfEnemies);
                    if (NumberOfEnemies == 0)
                    {
                        ChangeLevelState(LevelState.Win);
                    }
                    break;
                case LevelState.Win:
                    //LevelCompleted?.Invoke();
                    HandleGameOver();
                    //MessageDispatcher.SendMessage("LevelManager", "LevelCompleted");
                    //CommonUI.DisplayMessage("Win!!!");
                    break;
                case LevelState.Lose:
                    //LevelFailed?.Invoke();
                    HandleGameOver();
                    //MessageDispatcher.SendMessage("LevelManager", "LevelFailed");
                    break;

            }
            Debug.Log("levelState: " + LevelState);
        }

        //#region IAgentManager Implementation
        //public GameObject GetPlayer()
        //{
        //    return Player;
        //}

        //public void OnCreated()
        //{
        //    IncrementNumberOfEnemies();
        //}

        //public void OnDestroyed()
        //{
        //    DecrementNumberOfEnemies();
        //}
        //#endregion
    }

}
