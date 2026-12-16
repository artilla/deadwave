using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "ZombieCollection.asset", menuName = "ARFPS/ZombieCollection", order = 3)]
    [Serializable]
    public class ZombieCollection : ScriptableObject
    { 
        [SerializeField] private GameObject[] collection;

        [Serializable]
        private struct MeshPair
        {
            public Mesh original;
            public Mesh distant;
        }

        [SerializeField] private MeshPair[] meshLods = Array.Empty<MeshPair>();

        internal Mesh GetDistantMesh(Mesh original)
        {
            foreach (var pair in meshLods)
                if (pair.original == original) return pair.distant;
            return null;
        }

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
