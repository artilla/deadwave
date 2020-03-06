using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public class MobileInputImpl
    {
        private int runState;
        public bool airControl = true;
        public bool canCrouch = true;
        public bool canJump = true;
        public bool canRun = true;

        public bool UseMobileInput = false;

        private bool playerControl = false;
        private bool isCrouching = false;
        private bool grounded = false;
        private bool sliding = false;
        private bool crouch = false;
        private bool jump = false;
        private bool run = false;

        private float inputX, inputY, inputZ;

        public Inputs mobileInputs;

        internal void SetMobileInput(Inputs mobileInput)
        {
            Debug.Log("[setMobileInput] mobileInput: " + mobileInput);
            mobileInputs = mobileInput;
            if(UseMobileInput)
            {
                mobileInput.lookPad.gameObject.SetActive(true);
                //mobileInput.moveJoystick.gameObject.SetActive(true);
            } else
            {

            }
            //UseMobileInput = useMobileInput;
        }

        public float GetAxisRaw(string v)
        {
            if (v == "Horizontal")
            {
                return MoveInput().x;
            } else if (v == "Vertical")
            {
                runState = Run() && canRun && !isCrouching ? 1 : 0;
                inputZ = MoveInput().z + runState;
                return inputZ;
            }
            return 0;
        }

        public float GetAxis(string v)
        {
            if (v == "Horizontal")
            {
                return MoveInput().x;
            }
            else if (v == "Vertical")
            {
                runState = Run() && canRun && !isCrouching ? 1 : 0;
                inputZ = MoveInput().z + runState;
                return inputZ;
            } else if (v == "Mouse X")
            {

                //return MoveInput().x;

                inputX = LookInput().x + ShotInput().x;
                //Debug.Log("[GetAxis] inputX: " + inputX);
                return inputX;

            } else if (v == "Mouse Y")
            {
                //return MoveInput().z;

                inputY = LookInput().y + ShotInput().y;
                //Debug.Log("[GetAxis] inputY: " + inputY);
                return inputY;
            }

            return 0;
        }

        public bool GetButton(string v)
        {
            if( v == "Jump")
            {
                return Jump();
            } else if( v == "Fire1")
            {
                //Debug.Log("[GetButton] Fire1, " + mobileInputs.shotButton.IsPressed());
                return Shoot();
            } else if (v == "Reload")
            {
                //Debug.Log("[GetButton] Reload, " + mobileInputs.reloadButton.OnRelease());
                return Reload();
            }
            else if (v == "Change")
            {
                //Debug.Log("[GetButton] Change, " + mobileInputs.changeButton.OnRelease());
                return Change();
            }
            else if (v == "Grenade")
            {
                //Debug.Log("[GetButton] Grenade, " + mobileInputs.grenadeButton.OnRelease());
                return Grenade();
            }
            return false;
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

        public bool Change()
        {
            return mobileInputs.changeButton != null ? mobileInputs.changeButton.OnRelease() : false;
        }

        public bool Grenade()
        {
            return mobileInputs.grenadeButton != null ? mobileInputs.grenadeButton.OnRelease() : false;
        }
    }

}

