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
        MessageDispatcher.AddListener(eventName, OnHealthUpdated, true);
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener(eventName, OnHealthUpdated, true);
    }
    #endregion

    void OnHealthUpdated(IMessage rMessage)
    {
        Debug.Log("OnHealthUpdated" + rMessage.Data);
        int score = (int)rMessage.Data;
        scoreText.text = score.ToString();
    }
}
