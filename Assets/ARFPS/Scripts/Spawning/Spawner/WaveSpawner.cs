using System;
using System.Collections.Generic;
using Core.Extensions;
using UnityEngine;
using Random = UnityEngine.Random;
using com.ootii.Messages;

namespace ARFPS
{
    // WaveManagerEditor.cs
    public class WaveSpawner : Spawner
    {
        public bool startWavesOnStart;
        /// <summary>
        /// The waves to run in order
        /// </summary>
        [Tooltip("Specify this list in order")]
        public List<Wave> waves = new List<Wave>();
        public AudioClip StartSignal;

        static WaveSpawner _instance;

        public static WaveSpawner instance
        {
            get { return _instance; }
        }

        private AudioSource audioSource;

        /// <summary>
        /// Current wave being used
        /// </summary>
        protected int m_CurrentIndex;

        /// <summary>
        /// The current wave number
        /// </summary>
        public int waveNumber
        {
            get { return m_CurrentIndex + 1; }
        }

        /// <summary>
        /// The total number of waves
        /// </summary>
        public int totalWaves
        {
            get { return waves.Count; }
        }

        public float waveProgress
        {
            get
            {
                if (waves == null || waves.Count <= m_CurrentIndex)
                {
                    return 0;
                }
                return waves[m_CurrentIndex].progress;
            }
        }


        /// <summary>
        /// Called when a wave begins
        /// </summary>
        //public event Action waveChanged;

        public WaveSpawner()
        {
            _instance = this;
        }

        /// <summary>
        /// Starts the waves
        /// </summary>
        public override void StartSpawn()
        {
            Debug.Log("[StartSpawn]");
            base.StartSpawn();

            if (waves.Count > 0)
            {
                InitCurrentWave();
            }
            else
            {
                Debug.LogWarning("[LEVEL] No Waves on wave manager. Calling spawningCompleted");
                EndSpawn();
            }

        }

        public override void StopSpawn()
        {
            Wave wave = waves[m_CurrentIndex];
            wave.Stop();
        }

        /// <summary>
        /// Inits the first wave
        /// </summary>
        protected virtual void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        protected void Start()
        {
            if (startWavesOnStart)
            {
                StartSpawn();
            }
        }

        /// <summary>
        /// Initialize the current wave
        /// </summary>
        protected virtual void InitCurrentWave()
        {
            //Debug.Log("[InitCurrentWave] waves: " + m_CurrentIndex + "/" + totalWaves);
            Wave wave = waves[m_CurrentIndex];
            wave.waveCompleted += NextWave;
            wave.Init(this);
            //Debug.Log("waveChanged: " + waveChanged);
            //waveChanged?.Invoke();
            MessageDispatcher.SendMessage("WaveSpawner", "OnWaveChanged");
        }

        /// <summary>
        /// Sets up the next wave
        /// </summary>
        protected virtual void NextWave()
        {
            //DebugInfoScreen.SetInfo("totalWaves", totalWaves);
            Debug.Log("[NextWave] m_CurrentIndex: " + m_CurrentIndex);
            waves[m_CurrentIndex].waveCompleted -= NextWave;
            if (waves.Next(ref m_CurrentIndex))
            {
                InitCurrentWave();
            }
            else
            {
                EndSpawn();
            }
        }
    }
}