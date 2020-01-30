using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;
using Core;

public class PauseViewModel : ViewModel
{
    public GameObject pauseButton;
    public GameObject pauseMenu;

    private ILevelManager levelManager;

    protected override void Awake()
    {
        base.Awake();
        levelManager = Binder<ILevelManager>.Bind();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Binder<ILevelManager>.Unbind();
    }


    // Start is called before the first frame update
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnPauseButton()
    {
     
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        Debug.Log("OnGameStateChanged: " + state.Current);
        switch (state.Current)
        {
            case GameState.State.Paused:
                pauseButton.SetActive(false);
                OpenPauseMenu();
                break;
            case GameState.State.GameOver:
                pauseButton.SetActive(false);
                ClosePauseMenu();
                break;
            case GameState.State.Normal:
                pauseButton.SetActive(true);
                ClosePauseMenu();
                break;
        }
    }

    public void ClosePauseMenu()
    {
        Debug.Log("ClosePauseMenu");
        pauseMenu.SetActive(false);
    }

    public void OpenPauseMenu()
    {
        Debug.Log("OpenPauseMenu");
        pauseMenu.SetActive(true);
    }
}
