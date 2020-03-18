using System.Collections;
using ARZombieShooter;
using DarkTonic.PoolBoss;
using UnityEngine;

namespace ARFPS
{
    public class InfiniteSpawner : Spawner
    {
        public int delayToStart         = 3;
        public int delayToSpawn         = 3;
        public int delayToCooling       = 5;
        public int maxSpawn             = 10;
        public int minSpawn             = 5;

        private bool                    _stopSpawn = true;
        
        public override void StartSpawn()
        {
            //Debug.Log("[InfiniteSpawner/StartSpawn]");
            base.StartSpawn();
            _stopSpawn  = false;
            isPaused    = false;
            StartCoroutine(StartSwarm());
        }

        public override void StopSpawn()
        {
            //Debug.Log("[InfiniteSpawner/StopSpawn]");
            _stopSpawn = true;
            StopAllCoroutines();
        }

        IEnumerator StartSwarm()
        {
            //Debug.Log("[StartSwarm]");
            yield return new WaitForSeconds(delayToStart);
            do
            {
                int day = LevelManager.TimeController.currentDay;
                //Debug.Log("[spawn] day: " + day + ", " + this.GetInstanceID());
                if (!isPaused && LevelManager.instance.NumberOfEnemies < maxSpawn)
                {
                    GameObject prefab = GameManager.GameConfig.ZombieCollection.GetRandom();
                    Vector3 position = GetSpawnPosition();
                    //GameObject go = Instantiate(prefab, position, GetRandomRotation(position)) as GameObject;
                    Transform go = PoolBoss.SpawnOutsidePool(prefab.transform, position, GetRandomRotation(position));
                    if (go)
                    {
                        var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                        agent.Initialize();
                    }

                    if (LevelManager.instance.NumberOfEnemies < minSpawn) {
                        delayToSpawn = 2;
                    } else
                    {
                        if (day < 5)
                        {
                            delayToSpawn = 4;
                        }
                        else if (day < 10)
                        {
                            delayToSpawn = 3;
                        }
                        else
                        {
                            delayToSpawn = 2;
                        }
                    }
                    //Debug.Log("[ai] delayToSpawn: " + delayToSpawn + ", enemy: " + LevelManager.instance.NumberOfEnemies + ", day: " + day);
                    yield return new WaitForSecondsRealtime(delayToSpawn);
                }  else
                {
                    if (day < 10)
                    {
                        delayToCooling = 5;
                    }
                    if (day < 50)
                    {
                        delayToCooling = 4;
                    }
                    else
                    {
                        delayToCooling = 3;
                    }
                    //Debug.Log("[ai] delayToCooling isPaused : " + isPaused + ", enemy: " + LevelManager.instance.NumberOfEnemies + ", day: " + day);
                    yield return new WaitForSecondsRealtime(delayToCooling);
                }
            } while (!_stopSpawn);
            //Debug.Log("[InfiniteSpawner/Ending]");
        }
    }    
}

