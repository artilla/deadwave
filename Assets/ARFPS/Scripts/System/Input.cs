using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public class Input
    {
        internal static Vector3 acceleration {
            get {
                return UnityEngine.Input.acceleration;
            }

        }

        internal static float GetAxisRaw(string v)
        {
            //Debug.Log("[GetAxisRaw] " + v + ", " + MobileInput.InputImpl.UseMobileInput);
            if (MobileInput.InputImpl.UseMobileInput)
            {
                return MobileInput.InputImpl.GetAxisRaw(v);

            }
            return UnityEngine.Input.GetAxisRaw(v);
        }

        internal static bool GetButtonDown(string v)
        {
            return UnityEngine.Input.GetButtonDown(v);
        }

        internal static bool GetButton(string v)
        {
            // Debug.Log("[GetButton] " + v + ", " + MobileInput.InputImpl.UseMobileInput);
            if (MobileInput.InputImpl.UseMobileInput)
            {
                return MobileInput.InputImpl.GetButton(v);
            }
            return UnityEngine.Input.GetButton(v);
        }

        internal static float GetAxis(string v)
        {
            //Debug.Log("[GetAxis] " + v + ", " + MobileInput.InputImpl.UseMobileInput);
            if (MobileInput.InputImpl.UseMobileInput )
            {
                return MobileInput.InputImpl.GetAxis(v);
            }
            return UnityEngine.Input.GetAxis(v);
        }

        internal static bool GetKey(KeyCode v)
        {
            return UnityEngine.Input.GetKey(v);
        }

        internal static bool GetKeyDown(KeyCode v)
        {
            return UnityEngine.Input.GetKeyDown(v);
        }

        internal static bool GetKeyDown(String name)
        {
            return UnityEngine.Input.GetKeyDown(name);
        }

        internal static bool GetKeyUp(KeyCode v)
        {
            return UnityEngine.Input.GetKeyUp(v);
        }

        internal static bool GetMouseButtonUp(int v)
        {
            return UnityEngine.Input.GetMouseButtonUp(v);
        }

    }
}
