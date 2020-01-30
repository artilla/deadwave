using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using com.ootii.Messages;

namespace ARFPS
{

    public class WaveUI : MonoBehaviour
    {
        [SerializeField] private string eventName;
        [SerializeField] private Text waveCount;
        [SerializeField] private Scrollbar waveSlider;

        //Private
        protected int m_TotalWaves;


        WaveSpawner waveSpawner;

        private void Awake()
        {
            // waves
            waveSpawner = WaveSpawner.instance;
            if (waveSpawner != null)
            {
                m_TotalWaves = waveSpawner.totalWaves;
                //waveSpawner.waveChanged += WaveChanged;
            }
        }

        private void OnEnable()
        {
            MessageDispatcher.AddListener(eventName, "OnWaveChanged", OnWaveChanged, true);
        }

        private void OnDisable()
        {
            MessageDispatcher.RemoveListener(eventName, "OnWaveChanged", OnWaveChanged, true);
        }

        // Start is called before the first frame update
        void Start()
        {
        }

        // Update is called once per frame
        void Update()
        {
            if (waveSpawner != null)
            {
                int currentWave = waveSpawner.waveNumber;
                string output = string.Format("{0}/{1}", currentWave, m_TotalWaves);
                //Debug.Log("waveCount: " + waveCount);
                waveCount.text = output;
                waveSlider.size = waveSpawner.waveProgress;
                //Debug.Log("waveProgress: " + waveSpawner.waveProgress);
            }

        }

        void OnWaveChanged(IMessage rMessage)
        {
            Debug.Log("WaveChanged");
        }
    }
}
