using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ARCameraHandler : MonoBehaviour
{
    public ARCameraManager m_CameraManager;
    Camera m_Camera;

    // Start is called before the first frame update
    void Awake()
    {
        m_Camera = GetComponent<Camera>();
    }

    void OnEnable()
    {
        if(m_CameraManager) m_CameraManager.frameReceived += OnCameraFrameReceived;
    }

    void OnDisable()
    {
        if (m_CameraManager) m_CameraManager.frameReceived -= OnCameraFrameReceived;
    }

    void OnCameraFrameReceived(ARCameraFrameEventArgs eventArgs)
    {
        if (eventArgs.projectionMatrix.HasValue)
        {
            m_Camera.projectionMatrix = eventArgs.projectionMatrix.Value;
        }
    }
}
