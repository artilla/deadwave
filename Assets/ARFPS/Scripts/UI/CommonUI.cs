using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace ARFPS
{

    public class CommonUI : MonoBehaviour
    {
        [SerializeField] private Text Title;

        public static CommonUI instance;

        private void Awake()
        {
            instance = this;
        }

        void Start()
        {
        }
        
        void Update()
        {

        }

        public static void DisplayMessage(string message, int duration = 2)
        {
            //Debug.Log("message: " + message);
            if ( instance != null)
            {
                instance.StartCoroutine(instance.DisplayWaveTitle(message, duration));

            }
        }

        IEnumerator DisplayWaveTitle(string message, int duration)
        {
            Title.text = message;
            Title.gameObject.SetActive(true);
            yield return new WaitForSeconds(duration);
            Title.gameObject.SetActive(false);
        }
    }
}
