using System;
using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PopupViewModel : ViewModel
{
    public Text _content;
    public Button _ok;
    public Button _cancel;

    public void Show(string str, UnityAction p = null)
    {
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

    public void Hide()
    {
        FadeOut();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
    }

}
