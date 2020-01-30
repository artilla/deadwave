using System.Collections;
using Core.Extensions;
using UnityEngine;

namespace ARFPS
{
    public class RandomPositionWave : Wave
    {

        public float timeToNextWave = 3f;

        private int spawnedCount = 0;

        /// <summary>
        /// Initializes the Wave
        /// </summary>
        public override void Init(WaveSpawner waveSpawner)
        {
            // If the wave is empty then warn the level designer and fire complete event
            if (spawnInstructions.Count == 0)
            {
                Debug.LogWarning("[LEVEL] Empty Wave");
                SafelyBroadcastWaveCompletedEvent();
                return;
            }

            m_SpawnTimer = new RepeatingTimer(timeToNextWave, Spawn, true);
            StartTimer(m_SpawnTimer);
        }

        ///// <summary>
        ///// Handles spawning the current agent and sets up the next agent for spawning
        ///// </summary>
        //protected override void SpawnCurrent()
        //{
        //    //DebugInfoScreen.SetInfo("m_CurrentIndex", m_CurrentIndex + "/" + spawnInstructions[m_CurrentIndex].count);
        //    Spawn();
        //    if (spawnedCount < spawnInstructions[m_CurrentIndex].count)
        //    {
        //        m_SpawnTimer.SetTime(spawnInstructions[m_CurrentIndex].delayToSpawn);
        //    }
        //    else
        //    {
        //        if (!TrySetupNextSpawn())
        //        {
        //            SafelyBroadcastWaveCompletedEvent();
        //            // this is required so wave progress is still accurate
        //            m_CurrentIndex = spawnInstructions.Count;
        //            //Debug.Log("StopTimer");
        //            StopTimer(m_SpawnTimer);
        //        }
        //    }
        //}

        /// <summary>
        /// Spawns the current agent
        /// </summary>
        protected override IEnumerator SpawnCurrent()
        {
            Debug.Log("m_CurrentIndex: " + m_CurrentIndex);
            SpawnInstruction spawnInstruction = spawnInstructions[m_CurrentIndex];
            for (int i = 0; i < spawnInstruction.count; i++)
            {
                SpawnAgent(spawnInstruction.agentConfiguration);
                yield return new WaitForSeconds(spawnInstruction.delayToSpawn);
            }

            if (!TrySetupNextSpawn())
            {
                SafelyBroadcastWaveCompletedEvent();
                // this is required so wave progress is still accurate
                m_CurrentIndex = spawnInstructions.Count;
                //Debug.Log("StopTimer");
                StopTimer(m_SpawnTimer);
            }
        }

        /// <summary>
        /// Tries to setup the next spawn
        /// </summary>
        /// <returns>true if there is another spawn instruction, false if not</returns>
        protected override bool TrySetupNextSpawn()
        {
            bool hasNext = spawnInstructions.Next(ref m_CurrentIndex);
            if (hasNext)
            {
                spawnedCount = 0;
                SpawnInstruction nextSpawnInstruction = spawnInstructions[m_CurrentIndex];
                if (nextSpawnInstruction.delayToSpawn <= 0f)
                {
                    SpawnCurrent();
                }
                else
                {
                    m_SpawnTimer.SetTime(nextSpawnInstruction.delayToSpawn);
                }
            }

            return hasNext;
        }

        /// <summary>
        /// Spawns the agent
        /// </summary>
        /// <param name="agentConfig">The agent to spawn</param>
        protected override void SpawnAgent(AgentConfiguration agentConfig)
        {
            Vector3 spawnPosition = new Vector3(Random.Range(-5.0f, 6.0f), 0, Random.Range(5.0f, 6.0f)); // node.GetRandomPointInNodeArea();

            //var poolable = Poolable.TryGetPoolable<Poolable>(agentConfig.agentPrefab.gameObject);
            //if (poolable == null)
            //{
            //return;
            //}
            GameObject go = Instantiate(agentConfig.agentPrefab.gameObject, spawnPosition, Quaternion.identity);
            var agentInstance = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                                                          //agentInstance.Initialize();
                                                          //agentInstance.SetNode(node);
                                                          //agentInstance.transform.rotation = node.transform.rotation;
            spawnedCount++;
        }

    }

}