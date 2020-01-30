using System.Collections;
using UnityEngine;

namespace ARFPS
{
    /// <summary>
    /// A wave implementation that triggers the waveCompleted event after an elapsed amount of time
    /// 정해진 시간이 지나면 무조건 next wave가 시작한다
    /// </summary>
    public class TimedWave : Wave
    {
        /// <summary>
        /// The time until the next wave is started
        /// </summary>
        [Tooltip("The time until the next wave is started")]
        public float timeToNextWave = 10f;

        /// <summary>
        /// The timer used to start the next wave
        /// </summary>
        protected Timer m_WaveTimer;

        public override float progress
        {
            get { return m_WaveTimer == null ? 0 : m_WaveTimer.normalizedProgress; }
        }

        /// <summary>
        /// Initializes the Wave
        /// </summary>
        public override void Init(WaveSpawner waveSpawner)
        {
            base.Init(waveSpawner);

            if (spawnInstructions.Count > 0)
            {
                // 정해진 시간이 지나면 무조건 next wave가 시작한다 
                m_WaveTimer = new Timer(timeToNextWave, SafelyBroadcastWaveCompletedEvent);
                StartTimer(m_WaveTimer);
            }
        }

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
                StopTimer(m_SpawnTimer);
            }
        }
    }
}