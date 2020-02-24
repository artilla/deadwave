using System;
using System.Collections;
using System.Collections.Generic;
using Core.Extensions;
using UnityEngine;

namespace ARFPS
{
    public class Wave : TimedBehaviour
    {

        public int delayToStart = 3;
        /// <summary>
        /// A list of instructions on how to spawn enemies
        /// </summary>
        public List<SpawnInstruction> spawnInstructions;

        /// <summary>
        /// The event that is fired when a Wave is completed
        /// </summary>
        public event Action waveCompleted;

        public virtual float progress
        {
            get { return (float)(spawnCount) / totalCount; }
        }

        /// <summary>
        /// The index of the current enemy to spawn
        /// </summary>
        protected int m_CurrentIndex;

        protected int totalCount;

        protected int spawnCount;

        /// <summary>
        /// The RepeatingTimer used to spawn enemies
        /// </summary>
        protected Timer m_SpawnTimer;

        protected WaveSpawner waveSpawner;

        /// <summary>
        /// Initializes the Wave
        /// </summary>
        public virtual void Init(WaveSpawner waveSpawner =  null)
        {
            this.waveSpawner = waveSpawner;
            // If the wave is empty then warn the level designer and fire complete event
            if (spawnInstructions.Count == 0)
            {
                Debug.LogWarning("[LEVEL] Empty Wave");
                SafelyBroadcastWaveCompletedEvent();
                return;
            }
            //Debug.Log("spawnInstructions.Count: " + spawnInstructions.Count);
            totalCount = 0;
            spawnCount = 0;
            for(int i = 0; i < spawnInstructions.Count; i++)
            {
                totalCount += spawnInstructions[i].count;
            }

            m_SpawnTimer = new Timer(delayToStart, Spawn);
            StartTimer(m_SpawnTimer);
        }

        /// <summary>
        /// Handles spawning the current agent and sets up the next agent for spawning
        /// </summary>
        protected void Spawn()
        {
            StartCoroutine(SpawnCurrent());
        }

        /// <summary>
        /// Spawns the current agent
        /// </summary>
        protected virtual IEnumerator SpawnCurrent()
        {
            SpawnInstruction spawnInstruction = spawnInstructions[m_CurrentIndex];
            for(int i = 0;  i < spawnInstruction.count; i++)
            {
                SpawnAgent(spawnInstruction.agentConfiguration);
                spawnCount++;
                if( i <  (spawnInstruction.count - 1) )
                {
                    yield return new WaitForSeconds(spawnInstruction.delayToSpawn);
                }
            }

            TrySetupNextSpawn();
        }

        /// <summary>
        /// Tries to setup the next spawn
        /// </summary>
        /// <returns>true if there is another spawn instruction, false if not</returns>
        protected virtual bool TrySetupNextSpawn()
        {
            bool hasNext = spawnInstructions.Next(ref m_CurrentIndex);
            Debug.Log("hasNext: " + hasNext);
            if (hasNext)
            {
                SpawnInstruction nextSpawnInstruction = spawnInstructions[m_CurrentIndex];
                if (nextSpawnInstruction.delayToSpawn <= 0f)
                {
                    Spawn();
                }
                else
                {
                    m_SpawnTimer = new Timer(nextSpawnInstruction.delayToSpawn, Spawn);
                    StartTimer(m_SpawnTimer);
                }
            }
            else
            {
                //Debug.Log("StopTimer");
                StopTimer(m_SpawnTimer);
                SafelyBroadcastWaveCompletedEvent();
                // this is required so wave progress is still accurate
                m_CurrentIndex = spawnInstructions.Count;
            }

            return hasNext;
        }

        /// <summary>
        /// Spawns the agent
        /// </summary>
        /// <param name="agentConfig">The agent to spawn</param>
        protected virtual void SpawnAgent(AgentConfiguration agentConfig)
        {
            Debug.Log("[SpawnAgent] spawnCount: " + spawnCount);
            Vector3 spawnPosition = GetPosition(); // node.GetRandomPointInNodeArea();
            Debug.Log("spawnPosition: " + spawnPosition);
            //var poolable = Poolable.TryGetPoolable<Poolable>(agentConfig.agentPrefab.gameObject);
            //if (poolable == null)
            //{
            //return;
            //}
            GameObject go = Instantiate(agentConfig.agentPrefab.gameObject);
            var agentInstance = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
            agentInstance.transform.position = spawnPosition; // Util.PositionByHeight(go, spawnPosition);
            agentInstance.Initialize();

            // todo: test
            //Destroy(go, 5);
        }

        protected void SafelyBroadcastWaveCompletedEvent()
        {
            waveCompleted?.Invoke();
        }

        protected Vector3 GetPosition()
        {
            if(waveSpawner != null)
            {
                return waveSpawner.GetSpawnPosition();
            }
            return Vector3.one;
        }

        public void Stop()
        {
            StopTimer(m_SpawnTimer);
            StopAllCoroutines();
        }
    }
}
