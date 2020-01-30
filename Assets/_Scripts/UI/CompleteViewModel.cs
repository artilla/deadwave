using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using UnityEngine.UI;
using Core;

public class CompleteViewModel : ViewModel
{
    public Text score;
    public Text time;
    public Text killed;

    public Text Title;
    public GameObject ButtonNext;

    private ILevelManager levelManager;
    private CanvasGroup canvasGroup;
    private Animation anim;

    protected override void Awake()
    {
        base.Awake();
        levelManager = Binder<ILevelManager>.Bind();
        canvasGroup = GetComponent<CanvasGroup>();
        anim = GetComponent<Animation>();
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

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        Debug.Log("[CompleteViewModel] OnGameStateChanged: " + state.Current);
        switch (state.Current)
        {
            case GameState.State.Paused:
                break;
            case GameState.State.GameOver:
                this.anim.Play();
                UpdateModel();
                if ( state.Sub == GameState.SubState.Complete )
                {
                    this.Title.text = "complete";
                    this.ButtonNext.SetActive(true);
                } else
                {
                    this.Title.text = "defeat";
                    this.ButtonNext.SetActive(false);
                }
                break;
            case GameState.State.Normal:
                this.canvasGroup.alpha = 0;
                //this.gameObject.SetActive(false);
                break;
        }
    }

    private void UpdateModel()
    {
        score.text = levelManager.LevelScore.ToString();
        string minutes = Mathf.Floor(levelManager.LevelTime / 60).ToString("00");
        string seconds = (levelManager.LevelTime % 60).ToString("00");
        time.text = string.Format("{0}:{1}", minutes, seconds);
        killed.text = levelManager.LevelKilled.ToString();
    }
}
