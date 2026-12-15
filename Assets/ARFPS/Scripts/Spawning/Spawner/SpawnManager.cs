using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ARFPS
{
    public class SpawnManager : MonoBehaviour
    {
        public enum SeriesType
        {
            None = 0,
            Sequential,
            Random,
        }

        public enum SpawnerType
        {
            Swarm = 1,
            Wave = 2,
        }

        class SpawnData
        {
            public SpawnManager.SpawnerType type;
            public List<SpawnField>         spawnFields;
            public SwarmInstruction         instruction;
            public int                      delayToSpawn;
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

        public bool IsDynamic = false;
        public bool startSpawnOnStart;

        [Header("[Config]")]
        public SeriesType           seriesType;
        public SpawnField.Mode      FieldMode = SpawnField.Mode.Point;
        public GameObject           spawnerContainer;
        public List<SpawnField>     spawnFields;
        [SerializeField] protected AnimationCurve _ratio = new AnimationCurve();
        [Header("[Spawner]")]
        public List<Spawner>        spawners;
        public event UnityAction    OnSpawnStart;

        private SpawnData           _spawnData;

        /// <summary>
        ///
        /// Generate Dynamic Spawn Data
        /// 
        /// </summary>
        //

        public void GenerateSpawnData(int level, ZombieCollection zombieCollection)
        {
            //Debug.Log("[level] [GenerateSpawnData] level: " + level);
            //var Dummy = new
            //{
            //    type = 2,
            //    spawnFields = new[] { 0, 1, 2 },
            //    // instructions = new[] { new[] {0, 5},  new[] {0, 5} }
            //    instructions = new[]
            //    {
            //        new [] {0, 10, 99999},
            //    }
            //};
            _spawnData              = new SpawnData();
            _spawnData.type         = SpawnerType.Swarm;
            _spawnData.spawnFields  = PickRandomSpawnFields(level, spawnFields);
            _spawnData.instruction  = PickRandomInstruction(level, zombieCollection);
            _spawnData.delayToSpawn = GetDelayToSpawn(level);
        }

        private int GetDelayToSpawn(int level)
        {
            if( level < 10 )
            {
                return 5;
            } else if( level < 20 )
            {
                return 4;
            } else if (level < 30)
            {
                return 3;
            } else if (level < 50)
            {
                return 2;
            }
            return 1;
        }

        public List<SpawnField> PickRandomSpawnFields(int level, List<SpawnField> source)
        {
            int count = level * 2;
            System.Random rnd = new System.Random();
            List<SpawnField> list = new List<SpawnField>();
            if (level < 4)
            {
                list = source.GetRange(0,Mathf.Min(source.Count, 3));
            }
            else if (level < 10)
            {
                list = source.GetRange(0, Mathf.Min(source.Count, 6));
            }
            else
            {
                if(count < source.Count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        list.Add(source[rnd.Next(source.Count)]);
                    }
                } else
                {
                    list = source;
                }

            }
            return list;
        }

        public SwarmInstruction PickRandomInstruction(int level, ZombieCollection zombieCollection)
        {
            float val = ((float)level) / 100.0f;
            System.Random rnd = new System.Random();
            SwarmInstruction instruction = new SwarmInstruction();
            instruction.zombieCollection = zombieCollection;
            instruction.count = 0;
            return instruction;
        }

        public List<SwarmInstruction> PickRandomInstructions(int level, ZombieCollection zombieCollection)
        {
            float val = ((float)level)/100.0f;
            System.Random rnd               = new System.Random();
            List<SwarmInstruction> list     = new List<SwarmInstruction>();
            SwarmInstruction instruction    = new SwarmInstruction();
            //instruction.prefab = enemies[rnd.Next(enemies.Length)];
            instruction.zombieCollection    = zombieCollection;
            //Debug.Log("[spawn] val: " + val + ", ratio: " +  _ratio.Evaluate(val) + ", " + ((int)(100 * _ratio.Evaluate(val))));
            instruction.count = 0; // (int)(100 * _ratio.Evaluate(val));
            list.Add(instruction);
            //if (level < 4)
            //{
            //    SwarmInstruction instruction = new SwarmInstruction();
            //    instruction.prefab = enemies[rnd.Next(enemies.Length)];
            //    instruction.count = (int)(100 * _ratio.Evaluate(val));
            //}
            //else if (level < 10)
            //{

            //}
            //else
            //{
            //}
            return list;
        }


        public void InstantiateSpawnSystem()
        {
            if( IsDynamic )
            {
                foreach (Transform child in spawnerContainer.transform)
                {
                    Destroy(child.gameObject);
                }
                spawners = new List<Spawner>();
                if (_spawnData.type == SpawnManager.SpawnerType.Swarm)
                {
                    GameObject spawnSystem          = new GameObject();
                    spawnSystem.transform.parent    = spawnerContainer.transform;
                    SwarmSpawner spawner            = spawnSystem.AddComponent<SwarmSpawner>();
                    spawner.FieldMode               = SpawnField.Mode.Area;
                    spawner.spawnFields             = _spawnData.spawnFields;
                    spawner.swarmInstruction        = _spawnData.instruction;
                    spawner.delayToSpawn            = _spawnData.delayToSpawn;
                    spawners.Add(spawner);
                }
                //else if (spawnData.type == SpawnManager.SpawnerType.Wave)
                //{
                //    WaveSpawner spawner = spawnSystem.AddComponent<WaveSpawner>();
                //    spawner.FieldMode = SpawnField.Mode.Area;
                //    spawner.spawnFields = new List<SpawnField>();
                //    foreach (var idx in spawnData.spawnFields)
                //    {
                //        GameObject go = Instantiate(_gameManager.GameConfig.spawnAreas[idx], spawnSystem.transform);
                //        spawner.spawnFields.Add(go.GetComponent<SpawnField>());
                //    }
                //    spawner.waves = new List<Wave>();
                //    foreach (var temp in spawnData.instructions)
                //    {
                //        Wave wave = spawnSystem.AddComponent<Wave>();
                //        wave.spawnInstructions = new List<SpawnInstruction>();
                //        SpawnInstruction instruction = new SpawnInstruction();
                //        instruction.agentConfiguration = _gameManager.GameConfig.agentConfigurations[temp[0]];
                //        instruction.delayToSpawn = temp[1];
                //        instruction.count = temp[2];
                //        wave.spawnInstructions.Add(instruction);
                //        spawner.waves.Add(wave);
                //    }

                //    spawners.Add(spawner);
                //}
            }
        }

        public void InstantiateInfiniteSpawn()
        {
            GameObject spawnSystem          = new GameObject();
            spawnSystem.transform.parent    = spawnerContainer.transform;
            InfiniteSpawner spawner         = spawnSystem.AddComponent<InfiniteSpawner>();
            spawner.FieldMode               = SpawnField.Mode.Area;
            spawner.spawnFields             = spawnFields;
            spawners.Add(spawner);
        }

        private void OnEnable()
        {
            if (!startSpawnOnStart) {
                LevelManager.LevelMessageListener += OnLevelStateChanged;
            }
        }

        private void OnDisable()
        {
            if (!startSpawnOnStart) {
                LevelManager.LevelMessageListener -= OnLevelStateChanged;
            }
        }

        // Start is called before the first frame update
        void Start()
        {
            //Debug.Log("[SpawnManager/Start]");
            //OnSpawnStart?.Invoke();
            if (startSpawnOnStart)
            {
                StartSpawn();
            } 
        }

        public void OnLevelStateChanged(LevelMessage message)
        {
            //Debug.Log("[level] message: " + message);
            switch(message)
            {
                case LevelMessage.Start:
                    StartSpawn();
                    break;
                case LevelMessage.Pause:
                    for (int i = 0; i < spawners.Count; i++)
                    {
                        spawners[i].SetPaused(true);
                    }
                    break;
                case LevelMessage.Continue:
                    for (int i = 0; i < spawners.Count; i++)
                    {
                        spawners[i].SetPaused(false);
                    }
                    break;
                case LevelMessage.StopSpawn:
                    for (int i = 0; i < spawners.Count; i++)
                    {
                        spawners[i].StopSpawn();
                    }
                    break;
                case LevelMessage.End:
                    for (int i = 0; i < spawners.Count; i++)
                    {
                        spawners[i].StopSpawn();
                        spawners[i].EndSpawn();
                    }
                    break;
            }
            //if (message == LevelMessage.Start )
            //{
            //    StartSpawn();
            //} else if(message == LevelMessage.Pause )
            //{
            //    for (int i = 0; i < spawners.Count; i++)
            //    {
            //        spawners[i].SetPaused(true);
            //    }
            //} else if (message == LevelMessage.Continue)
            //{
            //    for (int i = 0; i < spawners.Count; i++)
            //    {
            //        spawners[i].SetPaused(false);
            //    }
            //}
            //else if (message == LevelMessage.StopSpawn)
            //{
            //    for (int i = 0; i < spawners.Count; i++)
            //    {
            //        spawners[i].StopSpawn();
            //    }
            //}
            //else if (message == LevelMessage.End)
            //{
            //    Debug.Log("[SpawnManager/StopSpawn]");
            //    for (int i = 0; i < spawners.Count; i++)
            //    {
            //        spawners[i].StopSpawn();
            //        spawners[i].EndSpawn();
            //    }
            //}
        }

        public void SetSpawnCount(int level)
        {
            int spawnCount = 5 * level + (int)(Math.Floor(Math.Log10(level)) * 10);
            //Debug.Log("[Spawn] SetSpawnCount level: " + level + ", spawnCount: " + spawnCount);
            for (int i = 0; i < spawners.Count; i++) {
                if (IsDynamic && spawners[i] is SwarmSpawner swarm)
                    swarm.spawnFields = PickRandomSpawnFields(level, spawnFields);
                spawners[i].SetSpawnCount(spawnCount, GetDelayToSpawn(level));
            }
        }

        public void StartSpawn()
        {
            //Debug.Log("[SpawnManager/StartSpawn]");

            if ( seriesType == SeriesType.None )
            {
                for(int i = 0; i < spawners.Count; i++)
                {
                    spawners[i].StartSpawn();
                }
            }
        }

        public WaveSpawner GetWaveSpawner()
        {
            return null;
        }
    }

}