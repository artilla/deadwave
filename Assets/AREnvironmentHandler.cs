using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class AREnvironmentHandler : MonoBehaviour
{
    public GameObject       plane;
    public GameObject       refrenceAxis;

    private ARAnchorManager _anchorManager;
    private ARAnchor        _anchor;
    private bool            _isAR;
    List<ARAnchor>          m_Anchors;

    // Start is called before the first frame update
    void Start()
    {
        m_Anchors = new List<ARAnchor>();
        ARSession.stateChanged += OnARSessionStateChanged;
    }

    private void OnDestroy()
    {
        if (_anchorManager && _anchor)
        {
            _anchorManager.RemoveAnchor(_anchor);
        }
        ARSession.stateChanged -= OnARSessionStateChanged;
    }

    void OnARSessionStateChanged(ARSessionStateChangedEventArgs arg)
    {
        Debug.Log(this.name + " [OnARSessionStateChanged] state: " + arg.state);
        if (arg.state == ARSessionState.SessionTracking)
        {
            GameManager gameManager = Store.Get<GameManager>(Store.GameManager);
            if (gameManager)
            {
                _anchorManager = gameManager.ARSessionOrigin.GetComponent<ARAnchorManager>();
                _isAR = gameManager.isAR;
                if (_anchorManager && _isAR)
                {
                    ARAnchor anchor = _anchorManager.AddAnchor(new Pose(Vector3.zero, Quaternion.identity));
                    refrenceAxis.transform.localPosition = Vector3.zero;
                    refrenceAxis.transform.localRotation = Quaternion.identity;
                    refrenceAxis.transform.SetParent(anchor.transform);
                    Debug.Log(this.name + " [OnARSessionStateChanged] anchor: " + anchor.trackableId);

                    //_anchor = _anchorManager.AddAnchor(new Pose(Vector3.zero, Quaternion.identity));
                    //plane.transform.localPosition = Vector3.zero;
                    //plane.transform.localRotation = Quaternion.identity;
                    //plane.transform.SetParent(_anchor.transform);

                    //Debug.Log(this.name + " [OnARSessionStateChanged] anchor: " + _anchor.trackableId + ", position: " + _anchor.transform.position + ", local: " + _anchor.transform.localPosition);
                    //Debug.Log(this.name + " [OnARSessionStateChanged] plane position: " + plane.transform.position + ", local: " + plane.transform.localPosition);
                }
            }
        }
    }
}
