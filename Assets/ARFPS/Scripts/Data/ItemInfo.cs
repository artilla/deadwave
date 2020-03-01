using System;
using UnityEngine;

namespace ARFPS
{
    [Serializable]
    public class ItemInfo : ScriptableObject
    {

        [SerializeField] private string         id = "";
        [SerializeField] private ItemType       type;
        [SerializeField] private int            usage; // if -1 no Ammo
        [SerializeField] private string         refId;
        [SerializeField] private string         displayName;
        [SerializeField] private string         description;
        [SerializeField] private int            space;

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

        public int Usage
        {
            get
            {
                return usage;
            }

            set
            {
                usage = value;
            }
        }

        public string RefId
        {
            get
            {
                return refId;
            }

            set
            {
                refId = value;
            }
        }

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
    }

}