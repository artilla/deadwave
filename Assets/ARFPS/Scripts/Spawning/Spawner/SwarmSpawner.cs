using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS {
    
    [System.Serializable]
    public class SwarmInstruction
    {
        public int count = 5;
        public GameObject prefab;
    }

    public class SwarmSpawner : Spawner
    {
        public int delayToStart = 3;
        public int delayToSpawn = 1;

        public List<SwarmInstruction> swarmInstructions;

        public GameObject target;

        public bool startSpawnOnStart;

        private bool stopSpawn = false;

        void Start()
        {
            if (startSpawnOnStart)
            {
                StartSpawn();
            }
        }

        public override void StartSpawn()
        {
            Debug.Log("[SpawnManager/StartSpawn]");
            StartCoroutine(StartSwarm());
        }

        public override void StopSpawn()
        {
            StopAllCoroutines();
        }

        IEnumerator StartSwarm()
        {
            // Time.timeScale = 0.1f;
            Debug.Log("[StartSwarm]");
            yield return new WaitForSeconds(delayToStart);
            for (int i = 0; i < swarmInstructions.Count && !stopSpawn; i++)
            {
                for (int j = 0; j < swarmInstructions[i].count && !stopSpawn; j++)
                {
                    GameObject go = Instantiate(swarmInstructions[i].prefab, GetSpawnPosition(),  Quaternion.identity) as GameObject;
                    // go.transform.localPosition = GetSpawnPosition();
                    // go.transform.eulerAngles = new Vector3(0f, 0f, 7f);
                    Debug.Log("[ZombieHandler] localPosition: " + go.transform.localPosition);
                    //go.SetActive(false);
                    if ( target )
                    {
                        // zombie.transform.LookAt(target.transform);
                    }
                    //ZombieHandler handler = zombie.GetComponent<ZombieHandler>();
                    //if( handler != null ) {
                    //    handler.m_Target = target;
                    //}
                    if( delayToSpawn > 0)
                    {
                        yield return new WaitForSeconds(delayToSpawn);
                    }
                }
                if (delayToSpawn > 0)
                {
                    yield return new WaitForSeconds(delayToSpawn);
                }
            }
        }
    }    
}

