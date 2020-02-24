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

    class SpawnData
    {
        public SpawnManager.SpawnerType type;
        // public GameObject[] spawnFields;

        public int[] spawnFields;

        public int[][] instructions;
        
        // Spawner
        // FieldMode : None, Area, Point
        // spawnFields
        // DelayToStart
        // DelayToSpawn
        // 
        // Swarm Spawner
        // Instructions
        //    Count
        //    Prefab

        // Wave Spawner 
        // Waves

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

        //public Spawner spawnManager;
        //public string spawnManagerName;
        public string spawnerName;
        //public event Action LevelCompleted;
        //public event Action LevelFailed;

        public string LevelName = "Level";

        public LevelState LevelState { get; protected set; }

        public int NumberOfEnemies { get; protected set; }

        private DayAndNightControl _timeController;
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

        private float   _levelTime;
        private int     _levelScore;
        private int     _levelKilled;
        private float   startTime;
        private float   endTime;

        IAgentManager agentManager;

        private GameManager     _gameManager;
        private SpawnManager    spawnManager;
        private SpawnData       spawnData;
        private List<Agent>     _agents = new List<Agent>();

        #region Initialization

        void GenerateSpawnData(int level)
        {
            Debug.Log("[GenerateSpawnData] level: " + level);
            var Dummy = new
            {
                type = 2,
                spawnFields = new[] {0, 1, 2},
                // instructions = new[] { new[] {0, 5},  new[] {0, 5} }
                instructions = new[]
                {
                    new [] {0, 3, 99999}, 
                    new [] {0, 3, 99999}, 
                    new [] {0, 3, 99999}, 
                    new [] {0, 3, 9999}
                }
            };
            spawnData = new SpawnData();
            spawnData.type =  (SpawnManager.SpawnerType)Dummy.type;
            spawnData.spawnFields = Dummy.spawnFields;
            spawnData.instructions = Dummy.instructions;
        }

        void InstantiateSpawnSystem()
        {
            if( spawnManager )
            {
                GameObject spawnSystem = new GameObject("SpawnSystem");
                spawnManager.spawners = new List<Spawner>();
                if( spawnData.type == SpawnManager.SpawnerType.Swarm )
                {
                    SwarmSpawner spawner = spawnSystem.AddComponent<SwarmSpawner>();
                    spawner.FieldMode = SpawnField.Mode.Area;
                    spawner.spawnFields = new List<SpawnField>();
                    foreach (var idx in spawnData.spawnFields)
                    {
                        GameObject go = Instantiate(_gameManager.GameConfig.spawnAreas[idx], spawnSystem.transform);   
                        spawner.spawnFields.Add(go.GetComponent<SpawnField>());
                    }
                    spawner.swarmInstructions = new List<SwarmInstruction>();
                    foreach (var temp in spawnData.instructions)
                    {
                        SwarmInstruction instruction = new SwarmInstruction();
                        instruction.prefab = _gameManager.GameConfig.enemies[temp[0]];
                        instruction.count = temp[1];
                        spawner.swarmInstructions.Add(instruction);   
                    }

                    spawnManager.spawners.Add(spawner);
                } else if( spawnData.type == SpawnManager.SpawnerType.Wave )
                {
                    WaveSpawner spawner = spawnSystem.AddComponent<WaveSpawner>();
                    spawner.FieldMode = SpawnField.Mode.Area;
                    spawner.spawnFields = new List<SpawnField>();
                    foreach (var idx in spawnData.spawnFields)
                    {
                        GameObject go = Instantiate(_gameManager.GameConfig.spawnAreas[idx], spawnSystem.transform);   
                        spawner.spawnFields.Add(go.GetComponent<SpawnField>());
                    }
                    spawner.waves = new List<Wave>();
                    foreach (var temp in spawnData.instructions)
                    {
                        Wave wave = spawnSystem.AddComponent<Wave>();
                        wave.spawnInstructions = new List<SpawnInstruction>();
                        SpawnInstruction instruction = new SpawnInstruction();
                        instruction.agentConfiguration = _gameManager.GameConfig.agentConfigurations[temp[0]];
                        instruction.delayToSpawn = temp[1];
                        instruction.count = temp[2];
                        wave.spawnInstructions.Add(instruction); 
                        spawner.waves.Add(wave);
                    }

                    spawnManager.spawners.Add(spawner);
                }
            }
        }
        
        #endregion

        #region Monobehavior
        protected override void Awake()
        {
            Debug.Log("[Level] Awake");
            base.Awake();

            Store.Set<LevelManager>(Store.LevelManager, this);
            agentManager = Binder<IAgentManager>.Bind();

            _timeController = GetComponent<DayAndNightControl>();
            spawnManager    = GetComponent<SpawnManager>();     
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

            ChangeLevelState(LevelState.Intro);

            // Level Data
            //GenerateSpawnData(_gameManager.currentLevel);
            //InstantiateSpawnSystem();
            //if (spawnManager != null)
            //{
            //    spawnManager.StartSpawn();

            //}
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
        void HandleLevelStart()
        {
            Debug.Log("[Level] [HandleLevelStart]");
            string title = "Day " + _timeController.currentDay;
            string desc = "Zombie is comming";
            GameUIManager.ShowDialog(title, desc, StartLevel);
            //MessageDispatcher.SendMessage("SpawnManager", "StartSpawn");
            //_timeController.start = true;
            //this.startTime = Time.time;
            //_levelScore = 0;
            //_levelKilled = 0;
            //_levelTime = 0;
        }

        void StartLevel()
        {
            Debug.Log("[Level] [StartLevel]");
            //KillAllEnemy()
            foreach (Agent agent in _agents) {
                agent.KillSelf();
            }
            _agents.Clear();
            _timeController.start = true;
            this.startTime = Time.time;
            _levelScore = 0;
            _levelKilled = 0;
            _levelTime = 0;
            MessageDispatcher.SendMessage(null, "OnLevelChanged", "LevelManager", "Start", 0);
        }

        void EndLevel()
        {
            Debug.Log("[Level] [EndLevel]");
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

        public void OnDayPassed(int currentDay)
        {
            Debug.Log("[Level] [OnDayPassed] currentDay: " + currentDay);
            EndLevel();
            ChangeLevelState(LevelState.Win);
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
