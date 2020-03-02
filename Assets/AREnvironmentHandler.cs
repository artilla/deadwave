using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class AREnvironmentHandler : MonoBehaviour
{
    public GameObject       plane;

    private ARAnchorManager _anchorManager;
    private ARAnchor        _anchor;
    private bool            _isAR;

    // Start is called before the first frame update
    void Start()
    {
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
        if (arg.state == ARSessionState.Ready)
        {
            GameManager gameManager = Store.Get<GameManager>(Store.GameManager);
            if (gameManager)
            {
                _anchorManager = gameManager.ARSessionOrigin.GetComponent<ARAnchorManager>();
                _isAR = gameManager.isAR;
                if (_anchorManager && _isAR)
                {
                    _anchor = _anchorManager.AddAnchor(new Pose(plane.transform.position, plane.transform.rotation));
                }
            }
        }
    }
}
