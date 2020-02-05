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

    private Animator animator;

    //private ILevelManager levelManager;

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponent<Animator>();
        //levelManager = Binder<ILevelManager>.Bind();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        //Binder<ILevelManager>.Unbind();
    }


    // Start is called before the first frame update
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        Debug.Log("[PauseViewModel] OnGameStateChanged: " + state.Current + ", sub: " + state.Sub);
        switch (state.Current)
        {
            case GameState.State.Paused:
                pauseButton.SetActive(false);
                if (state.Sub == GameState.SubState.Pause)
                {
                    if (this.canvasGroup && this.canvasGroup.alpha == 0) { 
                        animator.Play("CanvasFadeIn");
                    }
                    //FadeIn("PauseFadeIn");
                }
                break;
            case GameState.State.GameOver:
                pauseButton.SetActive(false);
                if (this.canvasGroup && this.canvasGroup.alpha == 1)
                {
                    animator.Play("CanvasFadeOut");
                }
                //FadeOut();
                break;
            case GameState.State.Normal:
                pauseButton.SetActive(true);
                if (this.canvasGroup && this.canvasGroup.alpha == 1)
                {
                    animator.Play("CanvasFadeOut");
                }
                //FadeOut();
                break;
        }
    }
}
