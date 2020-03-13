using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "ZombieCollection.asset", menuName = "ARFPS/ZombieCollection", order = 3)]
    [Serializable]
    public class ZombieCollection : ScriptableObject
    { 
        [SerializeField] private GameObject[] collection;

        private int _lastIndex = -1;

        public GameObject[] Collection
        {
            get
            {
                return collection;
            }
        }

        public GameObject GetRandom()
        {
            int index;
            do {
                index = UnityEngine.Random.Range(0, collection.Length);
            } while (index == _lastIndex);
            _lastIndex = index;
            return collection[index];
        }
    }

}