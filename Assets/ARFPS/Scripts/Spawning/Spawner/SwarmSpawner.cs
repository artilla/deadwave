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
        public int delayToSpawn         = 1;
        public List<SwarmInstruction>   swarmInstructions;
        public GameObject               target;

        public bool                     _infinite;

        private bool                    _stopSpawn = true;
        
        public override void StartSpawn()
        {
            Debug.Log("[SpawnManager/StartSpawn]");
            _stopSpawn  = false;
            isPaused    = false;
            StartCoroutine(StartSwarm());
        }

        public override void StopSpawn()
        {
            _stopSpawn = true;
            StopAllCoroutines();
        }

        public override void SetSpawnCount(int count)
        {
            for (int i = 0; i < swarmInstructions.Count; i++)
            {
                swarmInstructions[i].count = count;
            }
        }

        IEnumerator StartSwarm()
        {
            // Time.timeScale = 0.1f;
            Debug.Log("[StartSwarm]");
            yield return new WaitForSeconds(delayToStart);
            do
            {
                for (int i = 0; i < swarmInstructions.Count && !_stopSpawn; i++)
                {
                    Debug.Log("[spawn] cout: " + swarmInstructions[i].count);
                    for (int j = 0; j < swarmInstructions[i].count && !_stopSpawn; j++)
                    {
                        GameObject prefab = swarmInstructions[i].prefab ? swarmInstructions[i].prefab : swarmInstructions[i].zombieCollection.GetRandom();
                        Vector3 position = GetSpawnPosition();
                        //GameObject go = Instantiate(prefab, position, GetRandomRotation(position)) as GameObject;
                        Transform go = PoolBoss.SpawnOutsidePool(prefab.transform, position, GetRandomRotation(position));
                        if (go)
                        {
                            //go.transform.localPosition = GetSpawnPosition();
                            //Debug.Log("[ZombieHandler] localPosition: " + go.transform.localPosition);
                            var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                            agent.Initialize();
                        }
                        if (delayToSpawn > 0)
                        {
                            yield return new WaitForSeconds(delayToSpawn);
                        }
                    }
                    if (delayToSpawn > 0)
                    {
                        yield return new WaitForSeconds(delayToSpawn);
                    }

                    while( isPaused && !_stopSpawn)
                    {
                        yield return new WaitForSeconds(2);
                    }
                }
            } while (_infinite && !_stopSpawn);
            if( !_infinite && !_stopSpawn )
            {
                EndSpawn();
            }
        }
    }    
}

