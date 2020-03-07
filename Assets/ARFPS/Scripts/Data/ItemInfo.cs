using System;
using UnityEngine;

namespace ARFPS
{
    public class ItemInfo
    {

        [SerializeField] private string         id;
        [SerializeField] private string         refId;
        [SerializeField] private int            usage; // if -1 no Ammo

        public ItemInfo()
        {
        }

        public ItemInfo(ItemID item)
        {
            this.id     = item.Id;
            this.refId  = item.RefId;
            this.usage  = item.Usage;
        }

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


    }

}