using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "ZombieCollection.asset", menuName = "ARFPS/ZombieCollection", order = 3)]
    [Serializable]
    public class ZombieCollection : ScriptableObject
    {
        
        [SerializeField] private GameObject[] collection;

        public GameObject[] Collection
        {
            get
            {
                return collection;
            }
        }

        public GameObject GetRandom()
        {
            return collection[UnityEngine.Random.Range(0, collection.Length)];
        }
    }

}