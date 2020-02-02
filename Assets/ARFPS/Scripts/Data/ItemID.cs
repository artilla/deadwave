using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "Item.asset", menuName = "ARFPS/Item ID", order = 1)]
    [Serializable]
    public class ItemID : ScriptableObject
    {

        [SerializeField] private string id = "";
        [SerializeField] private ItemType type;
        [SerializeField] private string displayName;
        [SerializeField] private string description;
        [SerializeField] private int space;
        [SerializeField] private Sprite image;
        [SerializeField] private GameObject drop;

        /// <summary>
        /// Weapon id
        /// </summary>
        public string Id
        {
            get
            {
                return id;
            }

            set
            {
                id = value;
            }
        }

        public ItemType Type
        {
            get
            {
                return type;
            }

            set
            {
                type = value;
            }
        }

        /// <summary>
        /// Weapon name
        /// </summary>
        public string DisplayName
        {
            get
            {
                return displayName;
            }

            set
            {
                displayName = value;
            }
        }

        /// <summary>
        /// Weapon description
        /// </summary>
        public string Description
        {
            get
            {
                return description;
            }

            set
            {
                description = value;
            }
        }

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
        /// Weapon space in inventory
        /// </summary>
        public int Space
        {
            get
            {
                return space;
            }

            set
            {
                space = value;
            }
        }

        /// <summary>
        /// Weapon drop prefab 
        /// </summary>
        public GameObject Drop
        {
            get
            {
                return drop;
            }

            set
            {
                drop = value;
            }
        }
    }

}