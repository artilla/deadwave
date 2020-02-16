using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using UnityEngine.UI;

public class ScoreEventHandler : MonoBehaviour
{
    #region GUI Components
    [SerializeField] private string eventName;
    [SerializeField] private Text scoreText;
    #endregion

    #region MonoBehaviour
    private void OnEnable()
    {
        MessageDispatcher.AddListener(eventName, OnScoreUpdated, true);
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener(eventName, OnScoreUpdated, true);
    }
    #endregion

    void OnScoreUpdated(IMessage rMessage)
    {
        Debug.Log("OnScoreUpdated: " + rMessage.Data);
        scoreText.text = rMessage.Data.ToString();
    }
}
