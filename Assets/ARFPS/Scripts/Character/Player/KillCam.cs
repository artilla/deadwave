using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ARFPS
{
    public class KillCam : MonoBehaviour
    {
        [SerializeField] private Camera     fpsCamera;
        [SerializeField] private Camera     weaponCamera;
        [SerializeField] private Transform  killCamera;
        [SerializeField] private float      radius;
        [SerializeField] private float      minDistance;
        [SerializeField] private GameObject bodyModel;
        [SerializeField] private GameObject fpsModel;
        [SerializeField] private Transform  lookAt;

        public Transform Camera { get { return killCamera; } set { killCamera = value; } }

        public float Radius { get { return radius; } set { radius = value; } }

        public GameObject BodyModel { get { return bodyModel; } set { bodyModel = value; } }

        public float attackForce = 2.75f;

        public UnityAction OnComplete;

        private Vector3 _origin;

        //private void Update()
        //{
        //    //if (_health.IsAlive)
        //    //{

        //    //}
        //    //else
        //    //{
        //    //    if (!isKillStarting)
        //    //    {
        //    //        StartKillCam();
        //    //        isKillStarting = true;
        //    //        StartCoroutine(CoUpdateKillCam());
        //    //    }
        //    //}
        //    //if( Input.GetKeyDown(KeyCode.A) ) {
        //    //    if (!isKillStarting)
        //    //    {
        //    //        StartKillCam();
        //    //        isKillStarting = true;
        //    //        StartCoroutine(CoUpdateKillCam());
        //    //    }
        //    //}
        //}

        public void StartKillCam()
        {
            _StartKillCam();
            StartCoroutine(CoUpdateKillCam());
        }

        public void StartDeadBody()
        {
            fpsCamera.enabled = false;
            weaponCamera.enabled = false;
            killCamera.gameObject.SetActive(true);
            _origin = bodyModel.transform.position;
            bodyModel.SetActive(true);
            //fpsModel.SetActive(false);
            if( fpsModel )
            {
                //fpsModel.SetActive(false);
                //fpsModel.GetComponent<Rigidbody>().detectCollisions = false;
                //fpsModel.GetComponent<Collider>().enabled = false;
            }
        }

        public void ResetDeadBody()
        {
            killCamera.gameObject.SetActive(false);
            bodyModel.SetActive(false);
            bodyModel.transform.position = _origin;
            fpsCamera.enabled = true;
            weaponCamera.enabled = true;
            if (fpsModel)
            {
                //fpsModel.SetActive(true);
                //fpsModel.GetComponent<Rigidbody>().detectCollisions = false;
                //fpsModel.GetComponent<Collider>().enabled = false;
            }
            
        }

        IEnumerator CoUpdateKillCam()
        {
            // This will wait 1 second like Invoke could do, remove this if you don't need it
            //yield return new WaitForSeconds(1);
            float timePassed = 0;
            while (timePassed < 3f)
            {
                // Code to go left here
                timePassed += Time.deltaTime;
                UpdateKillCam();
                yield return null;
            }
            OnComplete?.Invoke();
        }

        /// <summary>
        /// Start handling Kill Camera
        /// </summary>
        public virtual void _StartKillCam()
        {
            Debug.Log("KillCam/StartKillCam");
            DisableComponents();
            EnableComponents();
            bodyModel.GetComponent<Animator>().enabled = true;
            //bodyModel.GetComponent<Animator>().SetTrigger("Dead");
            fpsModel.SetActive(false);
            //Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            //for (int i = 0; i < collider.Length; i++)
            //{
            //    if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
            //    {
            //        Vector3 dir = killCamera.position - collider[i].transform.position;
            //        killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 2), 5 * Time.deltaTime);
            //    }
            //}
            //Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            //killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
            //Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            //for (int i = 0; i < collider.Length; i++)
            //{
            //    if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
            //    {
            //        Vector3 dir = killCamera.position - collider[i].transform.position;
            //        killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 5), 5 * Time.deltaTime);
            //    }
            //}
            //Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            //killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
        }

        public virtual void UpdateKillCam()
        {
            //Debug.Log("UpdateKillCam");
            ARFPS.LevelManager.SyncBeforeQuery();
            Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            for (int i = 0; i < collider.Length; i++)
            {
                if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
                {
                    Vector3 dir = killCamera.position - collider[i].transform.position;
                    killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 5), 5 * Time.deltaTime);
                }
            }
            Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
        }
        /// <summary>
        /// Reset components on deflaut settigns
        /// </summary>
        public virtual void Reset()
        {
            Debug.Log("KillCam/Reset");
            killCamera.gameObject.SetActive(false);
            //SetKinematic(true);
            bodyModel.GetComponent<Animator>().enabled = true;
            bodyModel.SetActive(false);
            fpsModel.SetActive(true);
            //GameManager.instance.Player.GetComponent<CharacterController>().enabled = true;
            //GameManager.instance.FPSCamera.gameObject.SetActive(true);
            // PlayerHealth에서 StartKillCam()을 부르기 전에 호출 수미상관이 안 맞음 
            //GameManager.instance.PlayerControllPause(false);
        }

        /// <summary>
        /// Disable Interfering Components
        /// </summary>
        public virtual void DisableComponents()
        {
            //GameManager.instance.Player.GetComponent<CharacterController>().enabled = false;
            //GameManager.instance.FPSCamera.gameObject.SetActive(false);
            bodyModel.GetComponent<Animator>().enabled = false;
            //SetKinematic(false);
        }

        /// <summary>
        /// Enable Required Components
        /// </summary>
        public virtual void EnableComponents()
        {
            killCamera.gameObject.SetActive(true);
            bodyModel.SetActive(true);
        }

        /// <summary>
        /// Enable/Disable Kinematic on Player bones
        /// </summary>
        /// <param name="active"></param>
        private void SetKinematic(bool active)
        {
            Rigidbody[] rigidbody = bodyModel.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < rigidbody.Length; i++)
            {
                rigidbody[i].isKinematic = active;
            }
        }
    }
}