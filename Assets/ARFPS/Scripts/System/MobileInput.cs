using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;

namespace ARFPS
{
    public class MobileInput : MonoBehaviour
    {
        public Inputs mobileInputs;

        public static MobileInputImpl InputImpl = new MobileInputImpl();

        public MobileInput()
        {
            Debug.Log("[MobileInput]");
        }
        
        private void Awake()
        {
            Debug.Log("[MobileInput/Awake]");
            InputImpl.UseMobileInput = !GameManager.UseMouseInput;
            InputImpl.SetMobileInput(mobileInputs);
        }

        public Vector3 MoveInput()
        {
            return mobileInputs.moveJoystick.MoveInput();
        }

        public Vector2 LookInput()
        {
            return mobileInputs.lookPad != null ? mobileInputs.lookPad.LookInput() : Vector2.zero;
        }

        public Vector2 ShotInput()
        {
            return mobileInputs.shotButton != null ? mobileInputs.shotButton.MoveInput() : Vector2.zero;
        }

        public bool Shoot()
        {
            return mobileInputs.shotButton != null ? mobileInputs.shotButton.IsPressed() : false;
        }

        public bool Reload()
        {
            return mobileInputs.reloadButton != null ? mobileInputs.reloadButton.OnRelease() : false;
        }

        public bool Run()
        {
            return mobileInputs.runButton != null ? mobileInputs.runButton.IsPressed() : false;
        }

        public bool Jump()
        {
            return mobileInputs.jumpButton != null ? mobileInputs.jumpButton.IsPressed() : false;
        }

        public bool Crouch()
        {
            return mobileInputs.crouchButton != null ? mobileInputs.crouchButton.Toggle() : false;
        }
    }


    [System.Serializable]
    public class Inputs
    {
        public FP_Joystick moveJoystick;
        public FP_Lookpad lookPad;
        public FP_Button runButton, jumpButton, crouchButton, shotButton, reloadButton, changeButton, grenadeButton; 
    }
}

