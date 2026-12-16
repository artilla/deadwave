using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using DarkTonic.PoolBoss;

namespace ARFPS {
    
    [System.Serializable]
    public class SwarmInstruction
    {
        public int count = 5;
        public GameObject prefab;
        public ZombieCollection zombieCollection;
    }

    public class SwarmSpawner : Spawner
    {
        public int delayToStart         = 3;
        public int delayToSpawn         = 3;
        public int maxSpawn             = 10;
        public int minSpawn             = 3;
        public SwarmInstruction         swarmInstruction;
        public GameObject               target;

        private bool                    _stopSpawn = true;
        
        public override void StartSpawn()
        {
            base.StartSpawn();
            _stopSpawn  = false;
            isPaused    = false;
            StartCoroutine(StartSwarm());
        }

        public override void StopSpawn()
        {
            isPaused = false;
            _stopSpawn = true;
            StopAllCoroutines();
        }

        public override void SetSpawnCount(int count, int delay)
        {
            swarmInstruction.count = count;
            if( delay > 0 )
            {
                delayToSpawn = delay;
            }
        }

        IEnumerator StartSwarm()
        {
            yield return new WaitForSeconds(delayToStart);
            int day = LevelManager.TimeController.currentDay;
            bool hold = DayRules.Objective(day) == Mission.Hold;
            int pack = DayRules.Pack(day);
            for (int i = 0; (hold || i < swarmInstruction.count) && !_stopSpawn;)
            {
                if( !isPaused && LevelManager.instance.NumberOfEnemies < maxSpawn)
                {
                    GameObject prefab = swarmInstruction.prefab ? swarmInstruction.prefab : swarmInstruction.zombieCollection.GetRandom();
                    Vector3 position = GetSpawnPosition();
                    //GameObject go = Instantiate(prefab, position, GetRandomRotation(position)) as GameObject;
                    Transform go = PoolBoss.SpawnOutsidePool(prefab.transform, position, GetRandomRotation(position));
                    if (go)
                    {
                        var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                        agent.Initialize();
                        i++;
                    }
                    if (!hold && i == swarmInstruction.count) break;
                    float interval = day > 3 && LevelManager.instance.NumberOfEnemies < minSpawn
                        ? Mathf.Min(2, delayToSpawn) : delayToSpawn;
                    if (pack > 1) interval = i % pack == 0 ? interval * 1.5f : 0.55f;
                    yield return new WaitForSeconds(interval);
                }
                else yield return new WaitForSeconds(0.5f);
            }
            if ( !_stopSpawn ) {
                EndSpawn();
            }
        }
    }    
}

