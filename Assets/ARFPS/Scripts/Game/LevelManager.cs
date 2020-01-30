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
        public GameObject Player;

        //public Spawner spawnManager;
        //public string spawnManagerName;
        public string spawnerName;
        //public event Action LevelCompleted;
        //public event Action LevelFailed;

        public string LevelName = "Level";

        public LevelState LevelState { get; protected set; }

        public int NumberOfEnemies { get; protected set; }
        
        private float startTime;
        private float endTime;

        ILevelManager levelBinder;
        IAgentManager agentManager;
        IGameManager gameManager;
        
        private SpawnManager spawnManager;
        private SpawnData spawnData;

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
                        GameObject go = Instantiate(gameManager.GameConfig.spawnAreas[idx], spawnSystem.transform);   
                        spawner.spawnFields.Add(go.GetComponent<SpawnField>());
                    }
                    spawner.swarmInstructions = new List<SwarmInstruction>();
                    foreach (var temp in spawnData.instructions)
                    {
                        SwarmInstruction instruction = new SwarmInstruction();
                        instruction.prefab = gameManager.GameConfig.enemies[temp[0]];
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
                        GameObject go = Instantiate(gameManager.GameConfig.spawnAreas[idx], spawnSystem.transform);   
                        spawner.spawnFields.Add(go.GetComponent<SpawnField>());
                    }
                    spawner.waves = new List<Wave>();
                    foreach (var temp in spawnData.instructions)
                    {
                        Wave wave = spawnSystem.AddComponent<Wave>();
                        wave.spawnInstructions = new List<SpawnInstruction>();
                        SpawnInstruction instruction = new SpawnInstruction();
                        instruction.agentConfiguration = gameManager.GameConfig.agentConfigurations[temp[0]];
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
            base.Awake();
            if(Player == null)
            {
                Player = GameObject.FindGameObjectWithTag("Player");
            }

            // provider
            levelBinder = Binder<ILevelManager>.Bind();
            levelBinder.Player = this.Player;
            levelBinder.OnPlayerDied = this.OnPlayerDied;
            levelBinder.HanldePlayerScore = this.HandlePlayerScore;

            // consumer
            gameManager = Binder<IGameManager>.Bind();
            agentManager = Binder<IAgentManager>.Bind();
            Debug.Log("m_AgentManager Bind:" + agentManager);
            agentManager.OnCreated += IncrementNumberOfEnemies;
            agentManager.OnDestroyed += DecrementNumberOfEnemies;

            spawnManager = GetComponent<SpawnManager>();
            
            // Level Data
            GenerateSpawnData(gameManager.currentLevel);
            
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
            //if (spawnManager != null)
            //{
            //    spawnManager.StartSpawn();

            //}
            InstantiateSpawnSystem();
            ChangeLevelState(LevelState.SpawningEnemies);
        }

        // Update is called once per frame
        void Update()
        {

        }

        protected override void OnDestroy()
        {
            levelBinder.OnPlayerDied = null;
            levelBinder.HanldePlayerScore = null;

            agentManager.OnCreated -= IncrementNumberOfEnemies;
            agentManager.OnDestroyed -= DecrementNumberOfEnemies;
            Binder<IAgentManager>.Unbind();
            Binder<ILevelManager>.Unbind();
            Binder<IGameManager>.Unbind();

            base.OnDestroy();
        }
        #endregion

        #region MessageDispatcher

        void OnSpawnUpdated(IMessage rMessage)
        { 
        }

        void OnSpawnStart(IMessage rMessage)
        {
            Debug.Log("OnSpawnStart");
            string output = string.Format("{0} Start!!!", LevelName);
            CommonUI.DisplayMessage(output);
        }

        void OnSpawnComplete(IMessage rMessage)
        {
            Debug.Log("OnSpawnComplete");
            CommonUI.DisplayMessage("OnSpawnComplete");
            ChangeLevelState(LevelState.AllEnemiesSpawned);
        }

        #endregion

        void HandleLevelStart()
        {
            MessageDispatcher.SendMessage("SpawnManager", "StartSpawn");
            this.startTime = Time.time;
            levelBinder.LevelScore = 0;
            levelBinder.LevelKilled = 0;
            levelBinder.LevelTime = 0;

        }

        void HandlePlayerScore(int score)
        {
            levelBinder.LevelScore += score;
            levelBinder.LevelKilled++;
            levelBinder.OnScoreChanged?.Invoke(levelBinder.LevelScore, levelBinder.LevelKilled); // if need to update ui
            //MessageDispatcher.SendMessage("LevelManager", "OnScoreChanged", levelBinder.LevelScore, 0);
        }

        void HandleGameOver()
        {
            Debug.Log("[HandleGameOver] gameManager.currentLevel: " + gameManager.currentLevel);
            this.endTime = Time.time;
            levelBinder.LevelTime = this.endTime - this.startTime;
            StartCoroutine(_RoutineGameOver());
        }

        IEnumerator _RoutineGameOver()
        {
            yield return new WaitForSeconds(3);
            Debug.Log("[_RoutineGameOver] levelBinder.LevelTime: " + levelBinder.LevelTime);
            if (LevelState == LevelState.Win)
            {
                gameManager.SaveLevelData(gameManager.currentLevel, levelBinder.LevelScore, levelBinder.LevelTime, levelBinder.LevelKilled);
                levelBinder.OnLevelCompleted?.Invoke();
                //gameManager.SetNextLevel?.Invoke();
            }
            else
            {
                levelBinder.OnLevelFailed?.Invoke();
            }

        }
        /// <summary>
        /// Increments the number of enemies. Called on Agent spawn
        /// </summary>
        public virtual void IncrementNumberOfEnemies(Agent agent)
        {
            NumberOfEnemies++;
            Debug.Log("IncrementNumberOfEnemies: " + NumberOfEnemies);
        }

        /// <summary>
        /// Decrements the number of enemies. Called on Agent death
        /// </summary>
        public virtual void DecrementNumberOfEnemies(Agent agent)
        {
            //HandleScore(agent.score);
            NumberOfEnemies--;
            if (NumberOfEnemies < 0)
            {
                Debug.LogError("[LEVEL] There should never be a negative number of enemies. Something broke!");
                NumberOfEnemies = 0;
            }
            Debug.Log("DecrementNumberOfEnemies: " + NumberOfEnemies);
            if (NumberOfEnemies == 0 && LevelState == LevelState.AllEnemiesSpawned)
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
            //if (levelStateChanged != null)
            //{
            //    levelStateChanged(oldState, newState);
            //}
            Debug.Log("ChangeLevelState: " + newState);
            switch (newState)
            {
                case LevelState.SpawningEnemies:
                    HandleLevelStart();
                    break;
                case LevelState.AllEnemiesSpawned:
                    // Win immediately if all enemies are already dead
                    Debug.Log("[ChangeLevelState] NumberOfEnemies: " + NumberOfEnemies);
                    if (NumberOfEnemies == 0)
                    {
                        ChangeLevelState(LevelState.Win);
                    }
                    break;
                case LevelState.Lose:
                    //LevelFailed?.Invoke();
                    HandleGameOver();
                    //MessageDispatcher.SendMessage("LevelManager", "LevelFailed");
                    break;
                case LevelState.Win:
                    //LevelCompleted?.Invoke();
                    HandleGameOver();
                    //MessageDispatcher.SendMessage("LevelManager", "LevelCompleted");
                    //CommonUI.DisplayMessage("Win!!!");
                    break;
            }
            Debug.Log("levelState: " + LevelState);
        }

        public void OnPlayerDied()
        {
            Debug.Log("[OnPlayerDied]");
            ChangeLevelState(LevelState.Lose);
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
