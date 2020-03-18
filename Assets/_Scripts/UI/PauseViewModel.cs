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

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponent<Animator>();
    }

    protected override void FadeIn()
    {
        if (this.canvasGroup && this.canvasGroup.alpha < 1)
        {
            animator.Play("CanvasFadeIn");
        }
    }

    protected override void FadeOut()
    {
        if (this.canvasGroup && this.canvasGroup.alpha > 0)
        {
            animator.Play("CanvasFadeOut");
        }
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        //Debug.Log("[PauseViewModel] OnGameStateChanged: " + state.Current + ", sub: " + state.Sub);
        switch (state.Current)
        {
            case GameState.State.Paused:
                pauseButton.SetActive(false);
                if (state.Sub == GameState.SubState.Pause)
                {
                    FadeIn();
                }
                break;
            case GameState.State.Normal:
                pauseButton.SetActive(true);
                FadeOut();
                break;
            default:
                pauseButton.SetActive(false);
                FadeOut();
                break;

        }
    }
}
