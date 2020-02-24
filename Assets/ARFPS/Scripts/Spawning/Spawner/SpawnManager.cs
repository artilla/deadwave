using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using com.ootii.Messages;

namespace ARFPS
{
    public class SpawnManager : MonoBehaviour
    {
        public enum SeriesType
        {
            None = 0,
            Sequential,
            Random,
        }

        public enum SpawnerType
        {
            Swarm = 1,
            Wave = 2,
        }

        /// <summary>
        /// Whether the WaveManager starts waves on Awake - defaulted to null since the LevelManager should call this function
        /// </summary>
        public bool startSpawnOnStart;

        public SeriesType seriesType;
        public List<Spawner> spawners;

        public event UnityAction OnSpawnStart;

        private void OnEnable()
        {
            if (!startSpawnOnStart)
            {
                MessageDispatcher.AddListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
            }
        }

        private void OnDisable()
        {
            MessageDispatcher.RemoveListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
        }

        // Start is called before the first frame update
        void Start()
        {
            Debug.Log("[SpawnManager/Start]");
            //OnSpawnStart?.Invoke();
            if (startSpawnOnStart)
            {
                StartSpawn();
            } 
        }

        // Update is called once per frame
        void Update()
        {


        }

        public void OnLevelChanged(IMessage rMessage)
        {
            string cmd = (string)rMessage.Data;
            if( cmd == "Start" )
            {
                StartSpawn();
            } else if( cmd == "End" )
            {
                for (int i = 0; i < spawners.Count; i++)
                {
                    spawners[i].StopSpawn();
                }
            }
           
        }

        public void StartSpawn()
        {
            Debug.Log("[SpawnManager/StartSpawn]");

            if ( seriesType == SeriesType.None )
            {
                for(int i = 0; i < spawners.Count; i++)
                {
                    spawners[i].StartSpawn();
                }
            }
        }

        public WaveSpawner GetWaveSpawner()
        {
            return null;
        }
    }

}