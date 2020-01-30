using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

public abstract class ViewModel : MonoBehaviour
{
    // active 인 경우에만 등록되기 때문에 주의!!!
    protected virtual void Awake()
    {
        Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
        MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
    }

    // SetActive(false)를 할 경우 OnDisable()이 호출되기 때문에 OnDestroy()에서 remove 해주어야 한다.
    protected virtual void OnDestroy()
    {
        Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
        MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
    }

    // active 인 경우에만 등록되기 때문에 주의!!!
    //private void OnEnable()
    //{
    //    Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
    //    MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
    //}

    //private void OnDisable()
    //{
    //    Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
    //    MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
    //}

    protected abstract void OnGameStateChanged(IMessage rMessage);
}
