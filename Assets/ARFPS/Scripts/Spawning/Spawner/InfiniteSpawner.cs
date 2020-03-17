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
        public int maxSpawn             = 15;
        public int minSpawn             = 5;

        private bool                    _stopSpawn = true;
        
        public override void StartSpawn()
        {
            //Debug.Log("[InfiniteSpawner/StartSpawn]");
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
            //Debug.Log("[StartSwarm]");
            yield return new WaitForSeconds(delayToStart);
            do
            {
                int day = LevelManager.instance.TimeController.currentDay;
                if (!isPaused && LevelManager.instance.NumberOfEnemies < maxSpawn)
                {
                    //Debug.Log("[spawn] day: " + day);
                    //for (int i = 0; i < day; i++)
                    {
                        GameObject prefab = GameManager.GameConfig.ZombieCollection.GetRandom();
                        Vector3 position = GetSpawnPosition();
                        //GameObject go = Instantiate(prefab, position, GetRandomRotation(position)) as GameObject;
                        Transform go = PoolBoss.SpawnOutsidePool(prefab.transform, position, GetRandomRotation(position));
                        if( go )
                        {
                            //go.transform.localPosition = GetSpawnPosition();
                            //Debug.Log("[ZombieHandler] localPosition: " + go.transform.localPosition);
                            var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                            agent.Initialize();
                        }
                        //if (LevelManager.instance.NumberOfEnemies > (maxSpawn / 2))
                        //{
                        //    break;
                        //}
                    }

                    if(LevelManager.instance.NumberOfEnemies > minSpawn)
                    {
                        if (day < 5)
                        {
                            delayToSpawn = 3;
                        } else if (day < 10)
                        {
                            delayToSpawn = 2;
                        }
                        else
                        {
                            delayToSpawn = 1;
                        }
                       
                    } else
                    {
                        delayToSpawn = 1;
                    }
                    //Debug.Log("[ai] delayToSpawn: " + delayToSpawn + ", day: " + day + ", enemy: " + LevelManager.instance.NumberOfEnemies);
                    yield return new WaitForSeconds(delayToSpawn);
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
                    yield return new WaitForSeconds(delayToCooling);
                }
            } while (!_stopSpawn);
        }
    }    
}

