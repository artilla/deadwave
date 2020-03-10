using System.Collections;
using System.Collections.Generic;
using ARFPS;
using com.ootii.Messages;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TimeViewModel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI timeText;

    private LevelManager        _levelManager;
    private DayAndNightControl  _timeController;
    private int                 _currentDay;

    //private void OnEnable()
    //{
    //    MessageDispatcher.AddListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
    //}

    //private void OnDisable()
    //{
    //    MessageDispatcher.AddListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
    //}

    private void Start()
    {
        _levelManager = Store.Get<LevelManager>(Store.LevelManager);
        _timeController = _levelManager.TimeController;

        //if( _timeController )
        //{
        //    dayText.text = "Day " + _timeController.currentDay.ToString();
        //    _currentDay = _timeController.currentDay;
        //}
    }


    // Update is called once per frame
    void Update()
    {
        if(_timeController && timeText)
        {
            if (_currentDay != _timeController.currentDay && dayText)
            {
                dayText.text = "Day " + _timeController.currentDay.ToString();
                _currentDay = _timeController.currentDay;
            }
            timeText.text = _timeController.TimeOfDay(); //.ToString();
        }
    }

    //void OnLevelChanged(IMessage rMessage)
    //{
    //    Debug.Log("[OnLevelChanged] " + rMessage.Data);
    //    LevelMessage cmd = (LevelMessage)rMessage.Data;
    //    if (cmd == LevelMessage.Start)
    //    {
    //        if (_timeController)
    //        {
    //            dayText.text = "Day " + _timeController.currentDay.ToString();
    //            _currentDay = _timeController.currentDay;
    //        }
    //    }
    //}
}
