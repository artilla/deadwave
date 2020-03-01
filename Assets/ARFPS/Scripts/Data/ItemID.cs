using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "Item.asset", menuName = "ARFPS/Item ID", order = 1)]
    [Serializable]
    public class ItemID : ItemInfo
    {
        [SerializeField] private Sprite         image;
        [SerializeField] private GameObject     model;

        /// <summary>
        /// Weapon texture
        /// </summary>
        public Sprite Image
        {
            get
            {
                return image;
            }

            set
            {
                image = value;
            }
        }

        /// <summary>
        /// Weapon drop prefab 
        /// </summary>
        public GameObject Model
        {
            get
            {
                return model;
            }
        }
    }

}