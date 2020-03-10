using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARFPS {
    public class InfiniteSpawner : Spawner
    {
        public int delayToStart         = 3;
        public int delayToSpawn         = 1;
        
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

        IEnumerator StartSwarm()
        {
            // Time.timeScale = 0.1f;
            Debug.Log("[StartSwarm]");
            yield return new WaitForSeconds(delayToStart);
            do
            {
                if(LevelManager.instance.NumberOfEnemies < 50 )
                {
                    int day = LevelManager.instance.TimeController.currentDay;
                    //Debug.Log("[spawn] day: " + day);
                    for (int i = 0; i < day; i++)
                    {
                        GameObject prefab = GameManager.GameConfig.ZombieCollection.GetRandom();
                        GameObject go = Instantiate(prefab, GetSpawnPosition(), GetRandomRotation()) as GameObject;
                        //go.transform.localPosition = GetSpawnPosition();
                        //Debug.Log("[ZombieHandler] localPosition: " + go.transform.localPosition);
                        var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                        agent.Initialize();
                    }
                }
                if (delayToSpawn > 0)
                {
                    yield return new WaitForSeconds(delayToSpawn);
                }
            } while (!_stopSpawn);
        }
    }    
}

