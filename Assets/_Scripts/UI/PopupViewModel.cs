using System;
using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PopupViewModel : ViewModel
{
    public Image        _bg;

    public GameObject   _popup; // 배경이 있는 것
    public Text         _content;
    public Button       _ok;
    public Button       _cancel;

    public GameObject   _dialog; // 게임 화면 위에 잠시 나타는 것
    public Text         _title;
    public Text         _desc;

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
            if (view) view.SetActive(true);
            animator.Play("CanvasFadeIn");
        }
    }

    protected override void FadeOut()
    {
        if (this.canvasGroup && this.canvasGroup.alpha > 0)
        {
            if (view) view.SetActive(false);
            animator.Play("CanvasFadeOut");
        }
    }

    public void Show(string str, UnityAction p = null)
    {
        if(_dialog) {
            _dialog.SetActive(false);
        }
        if (_bg) {
            _bg.enabled = true;
        }
        if (_popup)
        {
            _popup.SetActive(true);
            _content.text = str;
            if (_ok)
            {
                if (p != null)
                {
                    _ok.onClick.AddListener(p);
                }
                else
                {
                    _ok.onClick.AddListener(() =>
                    {
                        FadeOut();
                    });
                }
            }
            FadeIn();
        }
    }

    public void Hide()
    {
        FadeOut();
    }

    public void ShowDialog(string title, string desc, UnityAction action, float showTime)
    {
        Debug.Log("[popup] PopupViewModel [ShowDialog]");
        if (_popup)
        {
            _popup.SetActive(false);
        }
        if (_bg)
        {
            _bg.enabled = false;
        }
        if (_dialog)
        {
            _dialog.SetActive(true);
            DeadWave.GameText.Set(_title, title);
            DeadWave.GameText.Set(_desc, desc);
            FadeIn();
            StartCoroutine(_RoutineClose(action, showTime));
        }
    }

    IEnumerator _RoutineClose(UnityAction action, float showTime)
    {
        //Debug.Log("[popup] _RoutineClose showTime: " + showTime);
        yield return new WaitForSeconds(showTime);
        action?.Invoke();
        FadeOut();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
    }
}
