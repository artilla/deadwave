using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using UnityEngine.UI;
using Core;
using ARFPS;
using TMPro;
using SIS;

public class CompleteViewModel : ViewModel
{
    public TextMeshProUGUI  Title;
    public TextMeshProUGUI  score;
    public TextMeshProUGUI  time;
    public TextMeshProUGUI  killed;
    public TextMeshProUGUI  coins;
    public TextMeshProUGUI  continueFunds;
    public GameObject       ButtonContinue;
    public GameObject       ButtonNext;

    public TextMeshProUGUI fundsText;
    
    private LevelManager    _levelManager;
    private Animator        _animator;

    protected override void Awake()
    {
        base.Awake();
        _animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        DBManager.updatedDataEvent += UpdateFunds;
    }

    void OnDisable()
    {
        DBManager.updatedDataEvent -= UpdateFunds;
    }


    private void Start()
    {
        _levelManager = Store.Get<LevelManager>(Store.LevelManager);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        //Debug.Log("[CompleteViewModel] OnGameStateChanged: " + state.Current + ", Sub: " + state.Sub);
        if (state.Current == GameState.State.GameOver)
        {
            WaveBadge.Apply(Title);
            // Shop에서 왔을 경우.
            if( state.Old == GameState.State.Paused )
            {
                _animator.enabled = false;
                FadeIn();
            } else
            {
                if (this.canvasGroup && this.canvasGroup.alpha < 1)
                {
                    if (view) view.SetActive(true);
                    _animator.enabled = true;
                    _animator.Play("CanvasFadeIn");
                }
                UpdateModel();
                if (state.Sub == GameState.SubState.Complete)
                {
                    this.Title.text = "Survived!";
                    coins.text = _levelManager.LevelCoins.ToString();
                    this.ButtonNext.SetActive(ARZombieShooter.GameManager.instance.HasNextLevel);
                    this.ButtonContinue.SetActive(false);
                }
                else
                {
                    this.Title.text = "Defeat";
                    coins.text = ARZombieShooter.GameManager.PlayMode == ARZombieShooter.GamePlayMode.Survival ? _levelManager.LevelCoins.ToString() : "0";
                    this.ButtonNext.SetActive(false);
                    this.ButtonContinue.SetActive(true);
                }
            }

        } else if (state.Current == GameState.State.Paused && state.Sub == GameState.SubState.Shop)
        {
            _animator.enabled = false;
            FadeOut();
        } else
        {
            if (this.canvasGroup && this.canvasGroup.alpha > 0)
            {
                if (view) view.SetActive(false);
                _animator.enabled = true;
                _animator.Play("CanvasFadeOut");
            }
        }
        //switch (state.Current)
        //{
        //    case GameState.State.GameOver:
        //        if (this.canvasGroup && this.canvasGroup.alpha < 1)
        //        {
        //            _animator.Play("CanvasFadeIn");
        //        }
        //        UpdateModel();
        //        if ( state.Sub == GameState.SubState.Complete )
        //        {
        //            this.Title.text = "Survived!";
        //            coins.text = _levelManager.LevelCoins.ToString();
        //            this.ButtonNext.SetActive(true);
        //            this.ButtonContinue.SetActive(false);
        //        } else
        //        {
        //            this.Title.text = "Defeat";
        //            coins.text = "0";
        //            this.ButtonNext.SetActive(false);
        //            this.ButtonContinue.SetActive(true);
        //        }
        //        break;
        //    case GameState.State.Paused:
        //        if( state.Sub == GameState.SubState.Shop )
        //        {
        //            break;
        //        }
        //    default:
        //        if (this.canvasGroup && this.canvasGroup.alpha > 0)
        //        {
        //            _animator.Play("CanvasFadeOut");
        //        }
        //        break;
        //}
    }

    private void UpdateModel()
    {
        score.text = _levelManager.LevelScore.ToString();
        //string minutes = Mathf.Floor(_levelManager.LevelTime / 60).ToString("00");
        //string seconds = (_levelManager.LevelTime % 60).ToString("00");
        //time.text = string.Format("{0}:{1}", minutes, seconds);
        time.text = _levelManager.GetLevelDate();
        killed.text = _levelManager.LevelKilled.ToString();
        this.continueFunds.text = _levelManager.ContinueFunds.ToString();

        fundsText.text = DBManager.GetFunds("coins").ToString();
    }

    private void UpdateFunds(string s)
    {
        if( fundsText) fundsText.text = DBManager.GetFunds("coins").ToString();
    }
}
