using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public class IAgentManager
    {
        public delegate void d_OnCreated(Agent agent);
        public delegate void d_OnDestroyed(Agent agent);
        public d_OnCreated OnCreated;
        public d_OnDestroyed OnDestroyed;
    }
}