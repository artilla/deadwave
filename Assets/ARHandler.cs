using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SpatialTracking;
using UnityEngine.XR.ARFoundation;

public class ARHandler : TrackedPoseDriver
{
    [Tooltip("FPS Camera")]
    public Camera m_Camera;
    [Tooltip("AR Camera Manager")]
    public ARCameraManager m_CameraManager;


    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if( m_CameraManager ) m_CameraManager.frameReceived += OnCameraFrameReceived;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (m_CameraManager) m_CameraManager.frameReceived -= OnCameraFrameReceived;
    }

    protected void Start()
    {
        if (Store.Get<bool>("IsAR"))
        {
            m_Camera.clearFlags = CameraClearFlags.Depth;
        }
        else
        {
            m_Camera.clearFlags = CameraClearFlags.Skybox;
        }
    }

    protected override void SetLocalTransform(Vector3 newPosition, Quaternion newRotation, PoseDataFlags poseFlags)
    {
        if (Store.Get<bool>("IsAR"))
        {
            m_Camera.transform.localRotation = newRotation;
            transform.root.localPosition = newPosition;
        }
    }

    void OnCameraFrameReceived(ARCameraFrameEventArgs eventArgs)
    {
        if( Store.Get<bool>("IsAR") )
        {
            if (eventArgs.projectionMatrix.HasValue)
            {
                m_Camera.projectionMatrix = eventArgs.projectionMatrix.Value;
            }
        }
    }
}
