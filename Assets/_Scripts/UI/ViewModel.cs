using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

public abstract class ViewModel : MonoBehaviour
{
    protected CanvasGroup canvasGroup;
    protected Animation anim;
    protected GameObject view;

    // active 인 경우에만 등록되기 때문에 주의!!!
    protected virtual void Awake()
    {
        view = transform.Find("View")?.gameObject;
        canvasGroup = GetComponent<CanvasGroup>();
        anim = GetComponent<Animation>();

        //Debug.Log(this.name + " [Awake] " + "AddListener(GameState)");
        MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
    }

    // SetActive(false)를 할 경우 OnDisable()이 호출되기 때문에 OnDestroy()에서 remove 해주어야 한다.
    protected virtual void OnDestroy()
    {
        //Debug.Log(this.name + " [OnDestroy] " + "RemoveListener(GameState)");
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

    protected void FadeIn()
    {
        //Debug.Log(this.name + "[PauseViewModel] [FadeIn]");
        if (this.canvasGroup && this.canvasGroup.alpha == 0)
        {
            if (anim)
            {
                anim.Play("CanvasGroupFadeIn");
                //Debug.Log(this.name + "[PauseViewModel] [FadeIn] " + "CanvasGroupFadeIn");
            }
            else
            {
                if( view ) view.SetActive(true);
                this.canvasGroup.alpha = 1;
                this.canvasGroup.interactable = true;
                this.canvasGroup.blocksRaycasts = true;

            }
        }
    }

    protected void FadeIn(string animName)
    {
        if (this.canvasGroup && this.canvasGroup.alpha < 1)
        {
            if (anim)
            {
                this.anim.Play(animName);
                //Debug.Log(this.name + "[PauseViewModel] [FadeIn] " + animName);
            }
            else
            {
                if (view) view.SetActive(true);
                this.canvasGroup.alpha = 1;
                this.canvasGroup.interactable = true;
                this.canvasGroup.blocksRaycasts = true;

            }
        }
    }

    protected void FadeOut()
    {
        if (this.canvasGroup && this.canvasGroup.alpha > 0)
        {
            if (anim)
            {
                this.anim.Play("CanvasGroupFadeOut");
            }
            else 
            {
                if (view) view.SetActive(false);
                this.canvasGroup.alpha = 0;
                this.canvasGroup.interactable = false;
                this.canvasGroup.blocksRaycasts = false;
            }
        }
    }
}
